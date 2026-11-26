using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Enterprise.YarpGateway.Health;

/// <summary>
/// Configures liveness and readiness health checks.
/// Requirement 9, Requirement 10: distinct liveness and readiness endpoints.
/// Health endpoints must not disclose internal topology or secrets (design §11).
/// </summary>
internal static class GatewayHealthChecks
{
    public const string LivenessTag = "live";
    public const string ReadinessTag = "ready";

    public static IServiceCollection AddGatewayHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            // Liveness: process is alive — no backend checks needed.
            .AddCheck("liveness", () => HealthCheckResult.Healthy(), tags: [LivenessTag])
            // Readiness: gateway can serve traffic.
            // Backend health is intentionally not checked here to avoid dependency storms.
            // Per-cluster health checks via YARP passive health are configured separately.
            .AddCheck("readiness", () => HealthCheckResult.Healthy(), tags: [ReadinessTag]);

        return services;
    }
}
