using Enterprise.YarpGateway.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace Enterprise.YarpGateway.Extensions;

/// <summary>
/// Configures JWT bearer authentication for the gateway.
/// Requirement 2, ADR-001.
/// </summary>
internal static class AuthenticationExtensions
{
    /// <summary>
    /// Adds JWT bearer authentication.
    /// In Development with <see cref="AuthenticationOptions.UseDevelopmentSigningKey"/> = true,
    /// uses a symmetric HS256 key so the gateway works standalone without an OIDC authority.
    /// In all other environments, delegates to the configured OIDC authority for JWKS validation.
    /// </summary>
    public static IServiceCollection AddGatewayAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var authOptions = configuration
            .GetSection(GatewayOptions.SectionName)
            .GetSection(nameof(GatewayOptions.Authentication))
            .Get<AuthenticationOptions>()
            ?? new AuthenticationOptions();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                if (authOptions.UseDevelopmentSigningKey && environment.IsDevelopment())
                {
                    // Development-only: symmetric signing key.
                    // Security: startup validator ensures this path is unreachable outside Development.
                    var keyBytes = Encoding.UTF8.GetBytes(
                        authOptions.DevelopmentSigningKey
                        ?? throw new InvalidOperationException(
                            "Authentication:DevelopmentSigningKey must be set when " +
                            "Authentication:UseDevelopmentSigningKey is true."));

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = "enterprise-gateway-dev",
                        ValidateAudience = true,
                        ValidAudience = authOptions.Audience ?? "enterprise-gateway",
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
                        ClockSkew = TimeSpan.FromSeconds(30),
                        NameClaimType = "sub",
                        RoleClaimType = "roles",
                    };
                }
                else
                {
                    // Production: OIDC authority with JWKS.
                    options.Authority = authOptions.Authority;
                    options.Audience = authOptions.Audience;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ClockSkew = TimeSpan.FromSeconds(30),
                        NameClaimType = "sub",
                        RoleClaimType = "roles",
                    };
                    // Let the JWT bearer handler retrieve JWKS from the authority.
                    options.MapInboundClaims = false;
                }
            });

        services.AddAuthorization(authz =>
        {
            // "authenticated" policy: any valid JWT is sufficient.
            // Requirement 3: finer-grained policies are configurable here per route/cluster.
            authz.AddPolicy("authenticated", policy => policy.RequireAuthenticatedUser());
        });

        return services;
    }
}
