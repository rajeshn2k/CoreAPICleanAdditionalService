using Enterprise.YarpGateway.Extensions;
using Enterprise.YarpGateway.Health;
using Enterprise.YarpGateway.Middleware;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;

// ─────────────────────────────────────────────────────────────────────────────
// Builder
// ─────────────────────────────────────────────────────────────────────────────
var builder = WebApplication.CreateBuilder(args);

var configuration = builder.Configuration;
var environment = builder.Environment;

// Requirement 10: fail fast on invalid configuration.
builder.Services.AddGatewayOptions(configuration);

// Requirement 1: YARP routes and clusters from appsettings.
// YARP routing defined here; identity transform registered below.
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(configuration.GetSection("ReverseProxy"))
    .AddTransforms<IdentityHeaderTransformProvider>();   // Requirement 4

// Requirement 2+3: JWT bearer authentication and authorization policies.
builder.Services.AddGatewayAuthentication(configuration, environment);

// Requirement 5: in-process rate limiter (ADR-004).
builder.Services.AddGatewayRateLimiting(configuration);

// Requirement 9: OpenTelemetry traces, metrics and logs (ADR-006).
builder.Services.AddGatewayObservability(configuration, environment);

// Requirement 9: liveness and readiness health checks.
builder.Services.AddGatewayHealthChecks();

// ProblemDetails factory for gateway-owned error responses (Requirement 10).
builder.Services.AddProblemDetails();

// ─────────────────────────────────────────────────────────────────────────────
// Middleware pipeline
// ─────────────────────────────────────────────────────────────────────────────
var app = builder.Build();

// Step 1: gateway-owned exception handling → ProblemDetails.
// Must be first so all subsequent exceptions produce safe responses.
app.UseExceptionHandler();
app.UseStatusCodePages();

// Step 2: forwarded-header processing — only from explicitly trusted proxies (Requirement 8).
// Security: do not call UseForwardedHeaders() without KnownProxies/KnownNetworks configuration.
var forwardedHeadersOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor
                     | ForwardedHeaders.XForwardedProto
                     | ForwardedHeaders.XForwardedHost,
};
// Clear defaults; only trust configured proxies.
forwardedHeadersOptions.KnownIPNetworks.Clear();
forwardedHeadersOptions.KnownProxies.Clear();

// Load trusted proxies from configuration (Requirement 8, ADR-005).
var gatewayFwdOpts = configuration
    .GetSection("Gateway:ForwardedHeaders")
    .Get<Enterprise.YarpGateway.Configuration.ForwardedHeadersOptions>();

if (gatewayFwdOpts is not null)
{
    foreach (var ip in gatewayFwdOpts.KnownProxies)
    {
        if (System.Net.IPAddress.TryParse(ip, out var parsed))
            forwardedHeadersOptions.KnownProxies.Add(parsed);
    }
    // KnownNetworks require Microsoft.AspNetCore.HttpOverrides.IPNetwork parsing (Phase 5).
}

app.UseForwardedHeaders(forwardedHeadersOptions);

// Step 3: establish correlation ID before authentication (Requirement 7).
app.UseMiddleware<CorrelationIdMiddleware>();

// Step 4: routing must come before authentication/authorization.
app.UseRouting();

// Step 5: authentication.
app.UseAuthentication();

// Step 6: authorization.
app.UseAuthorization();

// Step 7: rate limiter — after authentication so identity partition works (Requirement 5).
app.UseRateLimiter();

// Step 8: health endpoints — mapped before YARP so they are not proxied.
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains(GatewayHealthChecks.LivenessTag),
    // Do not write response body — avoids leaking topology or configuration.
    ResponseWriter = (_, _) => Task.CompletedTask,
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains(GatewayHealthChecks.ReadinessTag),
    ResponseWriter = (_, _) => Task.CompletedTask,
});

// Step 9: YARP reverse proxy endpoint.
app.MapReverseProxy();

app.Run();

// Make Program visible to integration test projects.
public partial class Program { }
