using Microsoft.AspNetCore.Diagnostics;

namespace Suna.Api.Errors;

/// <summary>
/// Logs an unexpected exception by type and stack, because its message can hold personal data.
/// The exception handler middleware then answers 500 with Problem Details.
/// </summary>
internal sealed partial class UnexpectedExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<UnexpectedExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        LogUnexpected(exception.GetType().FullName, exception.StackTrace);

        // An exception about the request itself, such as a body that is too large, carries its own status.
        httpContext.Response.StatusCode = exception is BadHttpRequestException badRequest
            ? badRequest.StatusCode
            : StatusCodes.Status500InternalServerError;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = httpContext });
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unexpected {ExceptionType} at {ExceptionStack}")]
    private partial void LogUnexpected(string? exceptionType, string? exceptionStack);
}
