namespace Enterprise.YarpGateway.Configuration;

/// <summary>
/// Root configuration options for the gateway. Bound from the "Gateway" section.
/// All production values must be supplied via environment variables or a secret store —
/// never committed to source control.
/// </summary>
public sealed class GatewayOptions
{
    public const string SectionName = "Gateway";

    /// <summary>Authentication settings (Requirement 2).</summary>
    public AuthenticationOptions Authentication { get; init; } = new();

    /// <summary>Rate-limiting settings (Requirement 5).</summary>
    public RateLimitingOptions RateLimiting { get; init; } = new();

    /// <summary>Correlation ID settings (Requirement 7).</summary>
    public CorrelationOptions Correlation { get; init; } = new();

    /// <summary>Forwarded-header trust settings (Requirement 8).</summary>
    public ForwardedHeadersOptions ForwardedHeaders { get; init; } = new();

    /// <summary>Identity propagation claim mapping (Requirement 4).</summary>
    public IdentityPropagationOptions IdentityPropagation { get; init; } = new();
}

/// <summary>JWT bearer authentication configuration (Requirement 2, ADR-001).</summary>
public sealed class AuthenticationOptions
{
    /// <summary>OIDC authority URL. Required in non-Development environments.</summary>
    public string? Authority { get; init; }

    /// <summary>Expected token audience. Required in non-Development environments.</summary>
    public string? Audience { get; init; }

    /// <summary>
    /// Development-only symmetric signing key (HS256).
    /// Must never be populated in Production or Staging environments.
    /// </summary>
    public string? DevelopmentSigningKey { get; init; }

    /// <summary>Whether the development signing key profile is active.</summary>
    public bool UseDevelopmentSigningKey { get; init; }
}

/// <summary>Rate-limiting configuration (Requirement 5, ADR-004).</summary>
public sealed class RateLimitingOptions
{
    /// <summary>Maximum requests per window per identity/IP partition.</summary>
    public int PermitLimit { get; init; } = 100;

    /// <summary>Sliding/fixed window duration in seconds.</summary>
    public int WindowSeconds { get; init; } = 60;

    /// <summary>Queue depth for requests that exceed the limit. Default 0 = reject immediately.</summary>
    public int QueueLimit { get; init; } = 0;
}

/// <summary>Correlation ID configuration (Requirement 7).</summary>
public sealed class CorrelationOptions
{
    /// <summary>Header name used to receive and propagate the correlation ID.</summary>
    public string HeaderName { get; init; } = "X-Correlation-ID";

    /// <summary>
    /// Maximum accepted correlation ID length. IDs exceeding this length are replaced.
    /// </summary>
    public int MaxLength { get; init; } = 128;

    /// <summary>
    /// CIDRs or IP addresses from which a caller-supplied correlation ID is trusted.
    /// Empty list means no caller-supplied IDs are trusted (gateway always generates).
    /// </summary>
    public IReadOnlyList<string> TrustedIngress { get; init; } = [];
}

/// <summary>Forwarded-header processing configuration (Requirement 8, ADR-005).</summary>
public sealed class ForwardedHeadersOptions
{
    /// <summary>Known proxy IP addresses whose forwarded headers should be trusted.</summary>
    public IReadOnlyList<string> KnownProxies { get; init; } = [];

    /// <summary>Known proxy network CIDRs whose forwarded headers should be trusted.</summary>
    public IReadOnlyList<string> KnownNetworks { get; init; } = [];
}

/// <summary>Identity claim propagation configuration (Requirement 4, ADR-001).</summary>
public sealed class IdentityPropagationOptions
{
    /// <summary>Claim type mapped to the X-User-Id header sent downstream.</summary>
    public string UserIdClaimType { get; init; } = "sub";

    /// <summary>Claim type mapped to the X-User-Roles header sent downstream.</summary>
    public string RolesClaimType { get; init; } = "roles";
}
