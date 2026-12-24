using System.Diagnostics;

namespace Suna.Api.Http;

/// <summary>Logs one line per request. It leaves out the query, headers, body, and IP address.</summary>
internal sealed partial class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var start = Stopwatch.GetTimestamp();

        await next(context);

        var durationMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        string path = context.Request.Path;
        var statusCode = context.Response.StatusCode;
        var level = statusCode switch
        {
            >= StatusCodes.Status500InternalServerError => LogLevel.Error,
            >= StatusCodes.Status400BadRequest => LogLevel.Warning,
            _ => LogLevel.Information,
        };

        LogRequest(level, context.Request.Method, path, statusCode, durationMs);
    }

    [LoggerMessage(Message = "{Method} {Path} answered {StatusCode} in {DurationMs} ms")]
    private partial void LogRequest(LogLevel level, string method, string path, int statusCode, double durationMs);
}
