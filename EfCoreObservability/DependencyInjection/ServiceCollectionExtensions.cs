using EfCore.Observability.Abstractions;
using EfCore.Observability.Configuration;
using EfCore.Observability.Diagnostics;
using EfCore.Observability.Interceptors;
using EfCore.Observability.Logging;
using EfCore.Observability.Metrics;
using EfCore.Observability.Tracing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace EfCore.Observability.DependencyInjection;

/// <summary>
/// Extension methods for registering the EF Core Observability framework
/// with the application's dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all EF Core Observability services, interceptors, and telemetry components.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/> to register services into.</param>
    /// <param name="configuration">
    /// The application configuration. The section <c>EfCoreObservability</c> is read.
    /// </param>
    /// <returns>The original <see cref="IServiceCollection"/> for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="services"/> or <paramref name="configuration"/> is null.
    /// </exception>
    public static IServiceCollection AddEfCoreObservability(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // -------------------------------------------------------------------------
        // Logging infrastructure (required for DatabaseTelemetryLogger)
        // -------------------------------------------------------------------------
        services.AddLogging();

        // -------------------------------------------------------------------------
        // Options
        // -------------------------------------------------------------------------
        services
            .AddOptions<EfCoreObservabilityOptions>()
            .Bind(configuration.GetSection(EfCoreObservabilityOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<EfCoreObservabilityOptions>,
            EfCoreObservabilityOptionsValidator>();

        // -------------------------------------------------------------------------
        // Error classification (Phase 1)
        // -------------------------------------------------------------------------
        services.AddSingleton<IDbErrorClassifier, SqliteErrorClassifier>();

        // -------------------------------------------------------------------------
        // Metrics (Phase 2)
        // -------------------------------------------------------------------------
        services.TryAddSingleton<IDatabaseMetrics, DatabaseMetrics>();

        // -------------------------------------------------------------------------
        // Distributed Tracing (Phase 8)
        // -------------------------------------------------------------------------
        services.TryAddSingleton<IDatabaseTracing, DatabaseTracing>();

        // -------------------------------------------------------------------------
        // Structured Logging (Phase 9)
        // -------------------------------------------------------------------------
        services.TryAddSingleton<IDatabaseTelemetryLogger, DatabaseTelemetryLogger>();

        // -------------------------------------------------------------------------
        // Interceptors (Phases 3–7) — all singletons
        // -------------------------------------------------------------------------
        services.TryAddSingleton<DatabaseCommandInterceptor>();
        services.TryAddSingleton<DatabaseConnectionInterceptor>();
        services.TryAddSingleton<DatabaseTransactionInterceptor>();
        services.TryAddSingleton<DatabaseSaveChangesInterceptor>();
        services.TryAddSingleton<DatabaseMaterializationInterceptor>();
        services.TryAddSingleton<DatabaseQueryExpressionInterceptor>();
        services.TryAddSingleton<DatabaseIdentityResolutionInterceptor>();

        return services;
    }

    /// <summary>
    /// Applies all registered EF Core Observability interceptors to a
    /// <see cref="DbContextOptionsBuilder"/>.
    /// Call this inside your <c>AddDbContext</c> options lambda:
    /// <code>
    /// services.AddDbContext&lt;MyDbContext&gt;(options =>
    /// {
    ///     options.UseSqlite(...);
    ///     options.AddObservabilityToDbContext(sp);
    /// });
    /// </code>
    /// </summary>
    /// <param name="builder">The EF Core options builder to configure.</param>
    /// <param name="serviceProvider">
    /// A service provider from which to resolve the interceptor singletons.
    /// </param>
    /// <returns>The <paramref name="builder"/> for chaining.</returns>
    public static DbContextOptionsBuilder AddObservabilityToDbContext(
        this DbContextOptionsBuilder builder,
        IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(serviceProvider);

        var opts = serviceProvider
            .GetRequiredService<IOptionsMonitor<EfCoreObservabilityOptions>>()
            .CurrentValue;

        if (!opts.Enabled) return builder;

        builder.AddInterceptors(
            serviceProvider.GetRequiredService<DatabaseCommandInterceptor>(),
            serviceProvider.GetRequiredService<DatabaseConnectionInterceptor>(),
            serviceProvider.GetRequiredService<DatabaseTransactionInterceptor>(),
            serviceProvider.GetRequiredService<DatabaseSaveChangesInterceptor>());

        if (opts.EnableMaterializationMetrics)
            builder.AddInterceptors(
                serviceProvider.GetRequiredService<DatabaseMaterializationInterceptor>());

        if (opts.EnableQueryExpressionDiagnostics)
            builder.AddInterceptors(
                serviceProvider.GetRequiredService<DatabaseQueryExpressionInterceptor>());

        if (opts.EnableIdentityResolutionDiagnostics)
            builder.AddInterceptors(
                serviceProvider.GetRequiredService<DatabaseIdentityResolutionInterceptor>());

        return builder;
    }
}
