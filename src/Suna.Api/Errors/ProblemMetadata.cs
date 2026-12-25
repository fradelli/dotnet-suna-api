using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Suna.Application.Errors;

namespace Suna.Api.Errors;

internal static class ProblemMetadata
{
    public const string CodeKey = "code";
    public const string RequestIdKey = "requestId";

    /// <summary>Adds the fields that every error of this API has.</summary>
    public static void Apply(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        problem.Status ??= context.HttpContext.Response.StatusCode;
        problem.Title ??= ReasonPhrases.GetReasonPhrase(problem.Status.Value);

        problem.Extensions.TryAdd(CodeKey, GetDefaultCode(problem));
        problem.Extensions[RequestIdKey] = context.HttpContext.TraceIdentifier;
        problem.Extensions.Remove("traceId");
    }

    private static string GetDefaultCode(ProblemDetails problem) => problem switch
    {
        HttpValidationProblemDetails or ValidationProblemDetails => ErrorCodes.ValidationError,
        { Status: StatusCodes.Status401Unauthorized } => ErrorCodes.Unauthorized,
        { Status: StatusCodes.Status403Forbidden } => ErrorCodes.Forbidden,
        { Status: StatusCodes.Status404NotFound or StatusCodes.Status410Gone } => ErrorCodes.ResourceNotFound,
        { Status: StatusCodes.Status409Conflict } => ErrorCodes.Conflict,
        { Status: StatusCodes.Status422UnprocessableEntity } => ErrorCodes.BusinessRuleViolation,
        { Status: StatusCodes.Status429TooManyRequests } => ErrorCodes.RateLimited,
        { Status: StatusCodes.Status503ServiceUnavailable } => ErrorCodes.ServiceUnavailable,
        { Status: >= StatusCodes.Status500InternalServerError } => ErrorCodes.InternalError,
        _ => ErrorCodes.BadRequest,
    };
}
