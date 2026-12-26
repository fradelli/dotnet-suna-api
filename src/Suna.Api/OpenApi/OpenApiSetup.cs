using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.OpenApi;
using Suna.Api.Auth;
using Suna.Api.Errors;
using Suna.Application.Auth;
using Suna.Application.Errors;

namespace Suna.Api.OpenApi;

internal static class OpenApiSetup
{
    public const string DocumentName = "suna-api";

    public static IServiceCollection AddContract(this IServiceCollection services) =>
        services.AddOpenApi(DocumentName, options =>
        {
            options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1;
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo { Title = "Suna API", Version = "1.0.0" };
                document.Servers = [];
                document.AddComponent(SessionAuthenticationHandler.SchemeName, new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                });

                return Task.CompletedTask;
            });
            options.AddDocumentTransformer(RefuseNullInRequiredFieldsAsync);
            options.AddSchemaTransformer(KeepEnumWithoutNullAsync);
            options.AddOperationTransformer(AddErrorsAsync);
            options.AddOperationTransformer(AddSecurityAsync);
        });

    /// <summary>
    /// A nullable enum shares its schema with the plain one, so it would make null valid wherever the enum appears
    /// and lose the description. The property that is nullable says so itself.
    /// </summary>
    private static async Task KeepEnumWithoutNullAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) is { IsEnum: true } type)
        {
            var plain = await context.GetOrCreateSchemaAsync(type, null, cancellationToken);
            schema.Enum = plain.Enum;
            schema.Description = plain.Description;
        }
    }

    /// <summary>
    /// A required value of a request is nullable in C#, so <c>[Required]</c> can see that it is missing. The API
    /// still refuses null.
    /// </summary>
    private static Task RefuseNullInRequiredFieldsAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        var bodies =
            from path in document.Paths.Values
            where path.Operations is not null
            from operation in path.Operations!.Values
            where operation.RequestBody?.Content is not null
            from content in operation.RequestBody!.Content!.Values
            select content.Schema;

        foreach (var body in bodies.Where(body => body is { Properties: not null, Required: not null }))
        {
            foreach (var name in body!.Required!)
            {
                if (body.Properties![name].OneOf is { } options)
                {
                    body.Properties[name] = options.Single(option => option.Type != JsonSchemaType.Null);
                }
            }
        }

        return Task.CompletedTask;
    }

    private static Task AddSecurityAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (context.Description.ActionDescriptor.EndpointMetadata.OfType<IAuthorizeData>().Any())
        {
            var scheme = new OpenApiSecuritySchemeReference(SessionAuthenticationHandler.SchemeName, context.Document);
            operation.Security = [new OpenApiSecurityRequirement { [scheme] = [] }];
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Lists the codes of each error status. The default response covers the errors of the HTTP layer itself and
    /// tells the client to expect a code that it does not know.
    /// </summary>
    private static async Task AddErrorsAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var schema = await context.GetOrCreateSchemaAsync(typeof(ApiProblem), null, cancellationToken);
        context.Document!.AddComponent(nameof(ApiProblem), schema);
        var problem = new OpenApiSchemaReference(nameof(ApiProblem), context.Document);

        operation.Responses ??= [];

        foreach (var status in GetErrors(context.Description).GroupBy(error => error.Status, error => error.Code))
        {
            var codes = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { ProblemMetadata.CodeKey },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    [ProblemMetadata.CodeKey] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Enum = [.. status.Distinct().Select(code => JsonValue.Create(code))],
                    },
                },
            };
            operation.Responses[status.Key.ToString(CultureInfo.InvariantCulture)] =
                CreateError(ReasonPhrases.GetReasonPhrase(status.Key), new OpenApiSchema { AllOf = [problem, codes] });
        }

        operation.Responses["default"] = CreateError("Error", problem);
    }

    private static OpenApiResponse CreateError(string description, IOpenApiSchema schema) => new()
    {
        Description = description,
        Content = new Dictionary<string, OpenApiMediaType> { ["application/problem+json"] = new() { Schema = schema } },
    };

    private static IEnumerable<(int Status, string Code)> GetErrors(ApiDescription description)
    {
        var metadata = description.ActionDescriptor.EndpointMetadata;
        var errors = metadata.OfType<ProducesErrorAttribute>().SelectMany(attribute => attribute.Errors).ToList();

        if (metadata.OfType<IAuthorizeData>().Any())
        {
            errors.AddRange([AuthErrors.InvalidAccessToken, AuthErrors.SessionInactive]);

            if (!metadata.OfType<AllowForbiddenAccountAttribute>().Any())
            {
                errors.Add(AuthErrors.AccountForbidden);
            }
        }

        var all = errors.Select(error => (error.Kind.GetStatus(), error.Code))
            .Append((StatusCodes.Status500InternalServerError, ErrorCodes.InternalError));

        if (description.ParameterDescriptions.Any(parameter => parameter.Source == BindingSource.Body))
        {
            all = all.Append((StatusCodes.Status400BadRequest, ErrorCodes.ValidationError));
        }

        if (!metadata.OfType<DisableRateLimitingAttribute>().Any())
        {
            all = all.Append((StatusCodes.Status429TooManyRequests, ErrorCodes.RateLimited));
        }

        return all.Order();
    }
}
