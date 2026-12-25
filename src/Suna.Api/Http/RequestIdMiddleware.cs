using System.Text.RegularExpressions;

namespace Suna.Api.Http;

/// <summary>
/// Gives every request one ID, used in the response headers, the error body, and the logs.
/// A caller may send its own ID. An ID with other characters is replaced, so it cannot forge a log line.
/// </summary>
internal sealed partial class RequestIdMiddleware(RequestDelegate next, ILogger<RequestIdMiddleware> logger)
{
    public const string RequestIdHeader = "X-Request-Id";
    public const string CorrelationIdHeader = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = Accept(context.Request.Headers[RequestIdHeader])
            ?? Accept(context.Request.Headers[CorrelationIdHeader])
            ?? Guid.NewGuid().ToString();

        context.TraceIdentifier = requestId;

        // The exception handler clears the headers, so they are written when the response starts.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[RequestIdHeader] = requestId;
            context.Response.Headers[CorrelationIdHeader] = requestId;

            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object> { ["requestId"] = requestId }))
        {
            await next(context);
        }
    }

    private static string? Accept(string? candidate) =>
        candidate is not null && AllowedId().IsMatch(candidate) ? candidate : null;

    [GeneratedRegex(@"\A[A-Za-z0-9._-]{1,128}\z")]
    private static partial Regex AllowedId();
}
