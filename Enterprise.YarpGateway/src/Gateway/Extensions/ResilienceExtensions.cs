namespace Enterprise.YarpGateway.Extensions;

/// <summary>
/// Placeholder for per-cluster YARP proxy resilience configuration.
/// ADR-003: the actual YARP-compatible extension point (IForwarderHttpClientFactory
/// or equivalent) must be verified against YARP 2.3.0 APIs before implementation.
/// Phase 4 tasks 4.5 and 4.6 implement this.
/// </summary>
internal static class ResilienceExtensions
{
    // Phase 4 implementation: timeout and circuit-breaker policies wrapping
    // YARP's actual proxy transport, not an unrelated IHttpClientFactory registration.
    // See design.md §8 and ADR-003.
}
