using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Suna.Api.Http;

internal static class RateLimits
{
    public const int DefaultPermitLimit = 120;

    public const string RequestMagicLink = "request-magic-link";
    public const string ConsumeMagicLink = "consume-magic-link";
    public const string GoogleSignIn = "google-sign-in";
    public const string RefreshSession = "refresh-session";

    private static readonly TimeSpan _defaultWindow = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan _authWindow = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Limits each client address. An endpoint opts out with <c>[DisableRateLimiting]</c>, and one with
    /// <c>[EnableRateLimiting]</c> has its own limit and the default one.
    /// </summary>
    public static IServiceCollection AddRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            // The status code pages middleware writes the Problem Details body.
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = AddRetryAfter;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                LimitAddress(context, DefaultPermitLimit, _defaultWindow));
            options.AddPolicy(RequestMagicLink, context => LimitAddress(context, 5, _authWindow));
            options.AddPolicy(ConsumeMagicLink, context => LimitAddress(context, 10, _authWindow));
            options.AddPolicy(GoogleSignIn, context => LimitAddress(context, 20, _authWindow));
            options.AddPolicy(RefreshSession, context => LimitAddress(context, 30, _authWindow));
        });

    private static RateLimitPartition<string> LimitAddress(HttpContext context, int permitLimit, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = window });

    private static ValueTask AddRetryAfter(OnRejectedContext context, CancellationToken cancellationToken)
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        return ValueTask.CompletedTask;
    }
}
