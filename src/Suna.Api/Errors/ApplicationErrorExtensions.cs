using Microsoft.AspNetCore.Mvc;
using Suna.Application.Errors;

namespace Suna.Api.Errors;

internal static class ApplicationErrorExtensions
{
    /// <summary>Turns the expected error of a use case into Problem Details.</summary>
    public static ObjectResult ToProblem(this ControllerBase controller, ApplicationError error)
    {
        var problem = controller.ProblemDetailsFactory.CreateProblemDetails(
            controller.HttpContext,
            error.Kind.GetStatus(),
            detail: error.Message);
        problem.Extensions[ProblemMetadata.CodeKey] = error.Code;

        return new ObjectResult(problem) { StatusCode = problem.Status };
    }

    public static int GetStatus(this ErrorKind kind) => kind switch
    {
        ErrorKind.Invalid => StatusCodes.Status400BadRequest,
        ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
        ErrorKind.NotFound => StatusCodes.Status404NotFound,
        ErrorKind.Conflict => StatusCodes.Status409Conflict,
        ErrorKind.Gone => StatusCodes.Status410Gone,
        ErrorKind.RuleViolation => StatusCodes.Status422UnprocessableEntity,
        ErrorKind.Unavailable => StatusCodes.Status503ServiceUnavailable,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown error kind."),
    };
}
