using Microsoft.Extensions.Options;

namespace Enterprise.YarpGateway.Configuration;

/// <summary>
/// Validates <see cref="GatewayOptions"/> at application startup.
/// Requirement 10: fail fast on invalid production configuration.
/// Security: reject any configuration that would allow the development signing key
/// outside the Development environment.
/// </summary>
internal sealed class GatewayOptionsValidator : IValidateOptions<GatewayOptions>
{
    private readonly IHostEnvironment _environment;

    public GatewayOptionsValidator(IHostEnvironment environment)
    {
        _environment = environment;
    }

    public ValidateOptionsResult Validate(string? name, GatewayOptions options)
    {
        var errors = new List<string>();

        // Security: development signing key must never be active in non-Development environments.
        if (options.Authentication.UseDevelopmentSigningKey
            && !_environment.IsDevelopment())
        {
            errors.Add(
                "Authentication:UseDevelopmentSigningKey is true outside the Development " +
                "environment. This configuration is not permitted in production.");
        }

        // Production requires a real OIDC authority and audience.
        if (!options.Authentication.UseDevelopmentSigningKey)
        {
            if (string.IsNullOrWhiteSpace(options.Authentication.Authority))
            {
                errors.Add(
                    "Authentication:Authority is required when not using the development " +
                    "signing key profile. Supply the OIDC authority URL via configuration.");
            }

            if (string.IsNullOrWhiteSpace(options.Authentication.Audience))
            {
                errors.Add(
                    "Authentication:Audience is required when not using the development " +
                    "signing key profile.");
            }
        }

        // Rate-limit bounds.
        if (options.RateLimiting.PermitLimit <= 0)
            errors.Add("RateLimiting:PermitLimit must be greater than zero.");

        if (options.RateLimiting.WindowSeconds <= 0)
            errors.Add("RateLimiting:WindowSeconds must be greater than zero.");

        if (options.RateLimiting.QueueLimit < 0)
            errors.Add("RateLimiting:QueueLimit must be zero or greater.");

        // Correlation ID bounds.
        if (options.Correlation.MaxLength <= 0)
            errors.Add("Correlation:MaxLength must be greater than zero.");

        if (string.IsNullOrWhiteSpace(options.Correlation.HeaderName))
            errors.Add("Correlation:HeaderName must not be empty.");

        // Identity propagation claim names.
        if (string.IsNullOrWhiteSpace(options.IdentityPropagation.UserIdClaimType))
            errors.Add("IdentityPropagation:UserIdClaimType must not be empty.");

        if (string.IsNullOrWhiteSpace(options.IdentityPropagation.RolesClaimType))
            errors.Add("IdentityPropagation:RolesClaimType must not be empty.");

        return errors.Count > 0
            ? ValidateOptionsResult.Fail(errors)
            : ValidateOptionsResult.Success;
    }
}
