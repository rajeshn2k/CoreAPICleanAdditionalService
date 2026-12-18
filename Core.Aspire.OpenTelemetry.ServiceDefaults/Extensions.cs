using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.ServiceDiscovery;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Microsoft.Extensions.Hosting
{
    // Adds common Aspire services: service discovery, resilience, health checks, and OpenTelemetry.
    // This project should be referenced by each service project in your solution.
    // To learn more about using this project, see https://aka.ms/aspire/service-defaults
    public static class Extensions
    {
        private const string HealthEndpointPath = "/health";
        private const string AlivenessEndpointPath = "/alive";

        public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
        {
            builder.ConfigureOpenTelemetry();

            builder.AddDefaultHealthChecks();

            builder.Services.AddServiceDiscovery();

            builder.Services.ConfigureHttpClientDefaults(http =>
            {
                // Turn on resilience by default
                http.AddStandardResilienceHandler();

                // Turn on service discovery by default
                http.AddServiceDiscovery();
            });

            return builder;
        }

        public static TBuilder ConfigureOpenTelemetry<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
        {
            // NOTE: builder.Logging.AddOpenTelemetry() is intentionally NOT called here.
            // Serilog is the application's logging framework and owns the OTLP log export path
            // via Serilog.Sinks.OpenTelemetry. Adding the OTel ILogger provider here would
            // cause duplicate log events reaching the OTLP endpoint.
            // See: tech steering rule 5 — configure one intentional log export path.

            builder.Services.AddOpenTelemetry()
                .ConfigureResource(resource =>
                {
                    // Bind service.name from OTEL_SERVICE_NAME or fall back to the application name.
                    // Additional attributes (service.namespace, deployment.environment.name) may be
                    // supplied via OTEL_RESOURCE_ATTRIBUTES at runtime.
                    var serviceName = builder.Configuration["OTEL_SERVICE_NAME"]
                        ?? builder.Environment.ApplicationName;

                    var serviceVersion = builder.Configuration["OTEL_SERVICE_VERSION"]
                        ?? GetAssemblyVersion();

                    resource.AddService(
                        serviceName: serviceName,
                        serviceVersion: serviceVersion);

                    resource.AddAttributes(new Dictionary<string, object>
                    {
                        ["deployment.environment.name"] =
                            builder.Configuration["OTEL_RESOURCE_ATTRIBUTES_DEPLOYMENT_ENV"]
                            ?? builder.Environment.EnvironmentName
                    });
                })
                .WithMetrics(metrics =>
                {
                    metrics
                        .AddAspNetCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .AddRuntimeInstrumentation();
                })
                .WithTracing(tracing =>
                {
                    tracing
                        .AddSource(builder.Environment.ApplicationName)
                        .AddAspNetCoreInstrumentation(options =>
                        {
                            // Exclude health check and liveness endpoints from traces
                            // to avoid high-cardinality noise.
                            options.Filter = context =>
                                !context.Request.Path.StartsWithSegments(HealthEndpointPath)
                                && !context.Request.Path.StartsWithSegments(AlivenessEndpointPath);
                        })
                        .AddHttpClientInstrumentation();

                    // NOTE: OpenTelemetry.Instrumentation.SqlClient is not added here.
                    // The application uses Microsoft.EntityFrameworkCore.Sqlite, which does not
                    // go through Microsoft.Data.SqlClient. SqlClient instrumentation would have
                    // no effect and must not be added. If the provider changes to SQL Server
                    // in future, revisit this decision. SQL query activity is currently visible
                    // through the existing Serilog EF Core command logging.
                });

            builder.AddOpenTelemetryExporters();

            return builder;
        }

        private static TBuilder AddOpenTelemetryExporters<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
        {
            var useOtlpExporter = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

            if (useOtlpExporter)
            {
                // Exports traces and metrics via OTLP.
                // Log export is handled separately by Serilog.Sinks.OpenTelemetry in the API project.
                builder.Services.AddOpenTelemetry().UseOtlpExporter();
            }

            return builder;
        }

        public static TBuilder AddDefaultHealthChecks<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
        {
            builder.Services.AddHealthChecks()
                // Self liveness check — does not depend on SQL or any remote dependency.
                .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

            return builder;
        }

        public static WebApplication MapDefaultEndpoints(this WebApplication app)
        {
            // Health endpoints are exposed only in Development to avoid unauthenticated
            // disclosure of dependency details in production.
            // See https://aka.ms/aspire/healthchecks for guidance on production exposure.
            if (app.Environment.IsDevelopment())
            {
                // All registered health checks must pass for readiness.
                app.MapHealthChecks(HealthEndpointPath);

                // Only checks tagged "live" determine liveness.
                app.MapHealthChecks(AlivenessEndpointPath, new HealthCheckOptions
                {
                    Predicate = r => r.Tags.Contains("live")
                });
            }

            return app;
        }

        private static string GetAssemblyVersion()
        {
            return System.Reflection.Assembly
                .GetEntryAssembly()
                ?.GetName()
                .Version
                ?.ToString() ?? "0.0.0.0";
        }
    }
}
