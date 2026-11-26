using Enterprise.YarpGateway.Configuration;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace Enterprise.YarpGateway.Extensions;

/// <summary>
/// Configures ASP.NET Core rate-limiting middleware.
/// Requirement 5, ADR-004.
/// </summary>
internal static class RateLimitingExtensions
{
    /// <summary>Policy name applied to protected proxy routes.</summary>
    public const string DefaultPolicyName = "gateway-default";

    /// <summary>
    /// Adds a fixed-window rate limiter partitioned by authenticated user identity or
    /// trusted client IP (Requirement 5).
    /// ADR-004 scope note: this is an in-process per-instance limiter.
    /// Multi-replica deployments require a distributed strategy; see ADR-004.
    /// </summary>
    public static IServiceCollection AddGatewayRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var opts = configuration
            .GetSection(GatewayOptions.SectionName)
            .GetSection(nameof(GatewayOptions.RateLimiting))
            .Get<RateLimitingOptions>()
            ?? new RateLimitingOptions();

        services.AddRateLimiter(limiter =>
        {
            limiter.OnRejected = async (context, cancellationToken) =>
            {
                // Requirement 5: return 429.
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                // Optionally surface Retry-After.
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)retryAfter.TotalSeconds).ToString();
                }

                await context.HttpContext.Response.WriteAsync(
                    "Rate limit exceeded. Please retry later.",
                    cancellationToken);
            };

            limiter.AddPolicy(DefaultPolicyName, httpContext =>
            {
                // Partition by stable validated user identity if authenticated;
                // otherwise fall back to remote IP from trusted forwarded headers.
                // Security: do NOT partition by raw X-Forwarded-For from arbitrary clients.
                var userId = httpContext.User.FindFirst("sub")?.Value;

                if (!string.IsNullOrEmpty(userId))
                {
                    // Authenticated: partition by user subject claim.
                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: $"user:{userId}",
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = opts.PermitLimit,
                            Window = TimeSpan.FromSeconds(opts.WindowSeconds),
                            QueueLimit = opts.QueueLimit,
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                            AutoReplenishment = true,
                        });
                }

                // Unauthenticated: partition by trusted remote IP.
                var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: $"ip:{remoteIp}",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = opts.PermitLimit,
                        Window = TimeSpan.FromSeconds(opts.WindowSeconds),
                        QueueLimit = opts.QueueLimit,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        AutoReplenishment = true,
                    });
            });
        });

        return services;
    }
}
