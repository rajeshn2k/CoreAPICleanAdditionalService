using Enterprise.YarpGateway.Configuration;
using Microsoft.Extensions.Options;

namespace Enterprise.YarpGateway.Extensions;

/// <summary>
/// Registers and validates strongly-typed gateway configuration options.
/// Requirement 10, Requirement 11: options pattern with startup validation.
/// </summary>
internal static class ConfigurationExtensions
{
    /// <summary>
    /// Registers <see cref="GatewayOptions"/> from the "Gateway" configuration section,
    /// and wires up the startup validator so the application fails fast on bad config.
    /// </summary>
    public static IServiceCollection AddGatewayOptions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<GatewayOptions>()
            .Bind(configuration.GetSection(GatewayOptions.SectionName))
            .ValidateOnStart();

        // Register the environment-aware validator.
        services.AddSingleton<IValidateOptions<GatewayOptions>, GatewayOptionsValidator>();

        return services;
    }
}
