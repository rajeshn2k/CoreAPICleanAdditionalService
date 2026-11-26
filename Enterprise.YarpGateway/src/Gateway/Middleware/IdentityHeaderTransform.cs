using Enterprise.YarpGateway.Configuration;
using Microsoft.Extensions.Options;
using Yarp.ReverseProxy.Transforms;
using Yarp.ReverseProxy.Transforms.Builder;

namespace Enterprise.YarpGateway.Middleware;

/// <summary>
/// YARP request transform that enforces identity propagation policy.
/// Requirement 4:
///   - Removes any caller-supplied X-User-Id and X-User-Roles headers.
///   - Writes validated values derived from the authenticated principal.
///   - If the required user ID claim is absent, the header is omitted (not invented).
/// </summary>
internal sealed class IdentityHeaderTransformProvider : ITransformProvider
{
    private readonly IdentityPropagationOptions _options;

    public IdentityHeaderTransformProvider(IOptions<GatewayOptions> gatewayOptions)
    {
        _options = gatewayOptions.Value.IdentityPropagation;
    }

    public void ValidateRoute(TransformRouteValidationContext context) { }

    public void ValidateCluster(TransformClusterValidationContext context) { }

    public void Apply(TransformBuilderContext context)
    {
        // Apply to every route.
        context.AddRequestTransform(async transformContext =>
        {
            var headers = transformContext.ProxyRequest.Headers;

            // Security: remove any caller-supplied identity headers unconditionally
            // before the gateway adds validated values.
            headers.Remove("X-User-Id");
            headers.Remove("X-User-Roles");

            // Only propagate identity from an authenticated principal.
            var user = transformContext.HttpContext.User;
            if (user.Identity?.IsAuthenticated != true)
                return;

            // Write user ID from configured claim. Missing claim = header omitted.
            var userId = user.FindFirst(_options.UserIdClaimType)?.Value;
            if (!string.IsNullOrEmpty(userId))
                headers.TryAddWithoutValidation("X-User-Id", userId);

            // Write roles as a comma-separated list from configured claim type.
            var roles = user.FindAll(_options.RolesClaimType)
                            .Select(c => c.Value)
                            .Where(v => !string.IsNullOrWhiteSpace(v))
                            .ToArray();

            if (roles.Length > 0)
                headers.TryAddWithoutValidation("X-User-Roles", string.Join(",", roles));

            await Task.CompletedTask;
        });
    }
}
