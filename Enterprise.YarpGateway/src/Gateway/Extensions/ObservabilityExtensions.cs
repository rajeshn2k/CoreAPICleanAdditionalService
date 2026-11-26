using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Enterprise.YarpGateway.Extensions;

/// <summary>
/// Configures OpenTelemetry tracing, metrics and logging.
/// Requirement 9, ADR-006.
/// </summary>
internal static class ObservabilityExtensions
{
    public static IServiceCollection AddGatewayObservability(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var serviceName = configuration["Observability:ServiceName"] ?? "enterprise-yarp-gateway";
        var otlpEndpoint = configuration["Observability:OtlpEndpoint"];

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(
                    serviceName: serviceName,
                    serviceVersion: typeof(ObservabilityExtensions).Assembly
                        .GetName().Version?.ToString() ?? "0.0.0"))
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation(opts =>
                    {
                        // Exclude health check noise from traces.
                        opts.Filter = httpContext =>
                            !httpContext.Request.Path.StartsWithSegments("/health");
                    })
                    .AddHttpClientInstrumentation();

                if (environment.IsDevelopment())
                    tracing.AddConsoleExporter();

                if (!string.IsNullOrWhiteSpace(otlpEndpoint))
                    tracing.AddOtlpExporter(opts => opts.Endpoint = new Uri(otlpEndpoint));
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();
                // Avoid high-cardinality labels; custom YARP metrics added in Phase 5.

                if (environment.IsDevelopment())
                    metrics.AddConsoleExporter();

                if (!string.IsNullOrWhiteSpace(otlpEndpoint))
                    metrics.AddOtlpExporter(opts => opts.Endpoint = new Uri(otlpEndpoint));
            });

        // Wire OpenTelemetry logging provider.
        services.AddLogging(logging =>
        {
            logging.AddOpenTelemetry(otelLogging =>
            {
                otelLogging.IncludeFormattedMessage = true;
                otelLogging.IncludeScopes = true;

                if (environment.IsDevelopment())
                    otelLogging.AddConsoleExporter();

                if (!string.IsNullOrWhiteSpace(otlpEndpoint))
                    otelLogging.AddOtlpExporter(opts => opts.Endpoint = new Uri(otlpEndpoint));
            });
        });

        return services;
    }
}
