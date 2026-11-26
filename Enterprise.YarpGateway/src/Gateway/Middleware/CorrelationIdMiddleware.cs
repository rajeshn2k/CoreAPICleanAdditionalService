using Enterprise.YarpGateway.Configuration;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;

namespace Enterprise.YarpGateway.Middleware;

/// <summary>
/// Establishes a correlation ID at the earliest application-controlled edge.
/// Requirement 7: runs before authentication, rate limiting and proxy forwarding.
/// </summary>
internal sealed partial class CorrelationIdMiddleware
{
    // Safe allowlist: 1–128 ASCII letters, digits, hyphens and underscores.
    [GeneratedRegex(@"^[A-Za-z0-9\-_]{1,128}$", RegexOptions.Compiled)]
    private static partial Regex SafeIdPattern();

    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;
    private readonly CorrelationOptions _options;

    public CorrelationIdMiddleware(
        RequestDelegate next,
        ILogger<CorrelationIdMiddleware> logger,
        IOptions<GatewayOptions> gatewayOptions)
    {
        _next = next;
        _logger = logger;
        _options = gatewayOptions.Value.Correlation;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context);

        // Store on Items so downstream middleware and transforms can read it.
        context.Items["CorrelationId"] = correlationId;

        // Expose in response so callers can correlate gateway-owned error responses.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[_options.HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        // Push onto logging scope so all log entries in this request carry the ID.
        using (_logger.BeginScope(
            new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            await _next(context);
        }
    }

    private string ResolveCorrelationId(HttpContext context)
    {
        // Only accept a caller-supplied ID when the request comes from a configured
        // trusted ingress source (Requirement 7, Security steering).
        if (context.Request.Headers.TryGetValue(_options.HeaderName, out var supplied)
            && !string.IsNullOrWhiteSpace(supplied))
        {
            var value = supplied.ToString();

            // Validate safe format and max length.
            if (value.Length <= _options.MaxLength && SafeIdPattern().IsMatch(value))
            {
                // Trust only from configured ingress sources.
                if (IsFromTrustedIngress(context))
                    return value;
            }
        }

        // Generate a new ID for all other cases.
        return Guid.NewGuid().ToString("N");
    }

    private bool IsFromTrustedIngress(HttpContext context)
    {
        if (_options.TrustedIngress.Count == 0)
            return false;

        // Compare against the remote IP after trusted forwarded-header processing.
        // ForwardedHeaders middleware must run before CorrelationIdMiddleware for this to be accurate.
        var remoteIp = context.Connection.RemoteIpAddress?.ToString();
        if (string.IsNullOrEmpty(remoteIp))
            return false;

        return _options.TrustedIngress.Contains(remoteIp, StringComparer.OrdinalIgnoreCase);
    }
}
