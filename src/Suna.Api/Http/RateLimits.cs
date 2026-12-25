using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Suna.Api.Http;

internal static class RateLimits
{
    public const int DefaultPermitLimit = 120;

    private static readonly TimeSpan _defaultWindow = TimeSpan.FromMinutes(1);

    /// <summary>Limits each client address. An endpoint opts out with <c>[DisableRateLimiting]</c>.</summary>
    public static IServiceCollection AddDefaultRateLimit(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            // The status code pages middleware writes the Problem Details body.
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = AddRetryAfter;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = DefaultPermitLimit,
                        Window = _defaultWindow,
                    }));
        });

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
