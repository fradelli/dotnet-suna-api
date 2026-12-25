using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Suna.Api.Auth;
using Suna.Api.Errors;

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
            options.AddSchemaTransformer(KeepEnumWithoutNullAsync);
            options.AddOperationTransformer(AddDefaultErrorAsync);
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

    /// <summary>Every operation can fail with the same error body, such as a 429 or a 500.</summary>
    private static async Task AddDefaultErrorAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var schema = await context.GetOrCreateSchemaAsync(typeof(ApiProblem), null, cancellationToken);
        context.Document!.AddComponent(nameof(ApiProblem), schema);

        operation.Responses ??= [];
        operation.Responses.TryAdd("default", new OpenApiResponse
        {
            Description = "Error",
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/problem+json"] = new()
                {
                    Schema = new OpenApiSchemaReference(nameof(ApiProblem), context.Document),
                },
            },
        });
    }
}
