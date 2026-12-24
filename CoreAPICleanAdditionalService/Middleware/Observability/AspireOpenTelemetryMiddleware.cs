using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Microsoft.Extensions.Hosting
{
    // Adds common Aspire services: service discovery, resilience, health checks, and OpenTelemetry.
    // Can live in a shared ServiceDefaults project or directly inside the Web API project.
    // To learn more, see https://aka.ms/aspire/service-defaults
    public static class AspireOpenTelemetryMiddleware
    {
        private const string HealthEndpointPath = "/health";
        private const string AlivenessEndpointPath = "/alive";

        /// <summary>
        /// PURPOSE: Single entry point that registers telemetry, health checks,
        /// service discovery and HTTP resilience.
        /// </summary>
        /// <remarks>
        /// DEPENDS ON:
        ///   - NuGet: Microsoft.Extensions.Http.Resilience, Microsoft.Extensions.ServiceDiscovery.
        ///
        /// OUTPUT: Returns the same builder, with services added to builder.Services.
        /// Every client created by IHttpClientFactory gets retry, timeout,
        /// circuit breaker, rate limiting and service discovery.
        /// A client created with "new HttpClient()" gets none of these.
        ///
        /// ENABLE: Call builder.AddServiceDefaults() in Program.cs before builder.Build().
        /// DISABLE: Remove that call to turn everything off, or comment out single lines below.
        ///
        /// CODE CHANGES:
        ///   - Use AddHttpClient(...) for outgoing calls.
        ///   - Retries also apply to POST, PUT, PATCH and DELETE. If repeating a call is unsafe, use:
        ///     http.AddStandardResilienceHandler(o => o.Retry.DisableForUnsafeHttpMethods());
        ///   - Service discovery is used for logical names (e.g. http://catalog), which
        ///     need matching entries from Aspire AppHost or the "Services" configuration section.
        /// </remarks>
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

        /// <summary>
        /// PURPOSE: Configures OpenTelemetry metrics and traces, and the service identity
        /// (name, version, environment) attached to them.
        /// </summary>
        /// <remarks>
        /// DEPENDS ON:
        ///   - NuGet: OpenTelemetry.Extensions.Hosting and the AspNetCore, Http and Runtime
        ///     instrumentation packages.
        ///   - Optional settings: OTEL_SERVICE_NAME, OTEL_SERVICE_VERSION,
        ///     OTEL_RESOURCE_ATTRIBUTES_DEPLOYMENT_ENV (the last two are read by this code).
        ///   - AddOpenTelemetryExporters and GetAssemblyVersion (below).
        ///
        /// OUTPUT: Returns the builder. At runtime produces request, outgoing HTTP and
        /// runtime metrics, plus traces. Nothing leaves the app unless an exporter is set up.
        /// Logs are not handled here; Serilog owns them.
        ///
        /// ENABLE: Called by AddServiceDefaults.
        /// DISABLE: Remove that call. To drop one signal, remove WithMetrics or WithTracing.
        ///
        /// CODE CHANGES:
        ///   - Custom spans are captured only from an ActivitySource named after the
        ///     application, e.g. new ActivitySource(builder.Environment.ApplicationName).
        ///     Add more AddSource(...) calls for other names.
        ///   - The deployment.environment.name set here takes priority over the same key
        ///     in OTEL_RESOURCE_ATTRIBUTES. Use OTEL_RESOURCE_ATTRIBUTES_DEPLOYMENT_ENV.
        /// </remarks>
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
                    // Additional attributes (such as service.namespace) may be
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
                    //// if you want database calls to appear as spans in your traces, is EF Core instrumentation
                    //// dotnet add package OpenTelemetry.Instrumentation.EntityFrameworkCore --prerelease
                    //.AddEntityFrameworkCoreInstrumentation();   // add this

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

        /// <summary>
        /// PURPOSE: Sends traces and metrics to an OTLP endpoint
        /// (Aspire dashboard, OpenTelemetry Collector, etc.).
        /// </summary>
        /// <remarks>
        /// DEPENDS ON:
        ///   - NuGet: OpenTelemetry.Exporter.OpenTelemetryProtocol.
        ///   - Setting: OTEL_EXPORTER_OTLP_ENDPOINT.
        ///
        /// OUTPUT: Returns the builder; registers the OTLP exporter when the endpoint is set.
        ///
        /// ENABLE: Set OTEL_EXPORTER_OTLP_ENDPOINT, e.g. http://localhost:4317.
        /// Aspire AppHost normally sets it for you.
        /// DISABLE: Leave the setting empty.
        ///
        /// CODE CHANGES: None to switch it on or off. Do not also call AddOtlpExporter()
        /// elsewhere, because mixing it with UseOtlpExporter() throws at runtime.
        /// Serilog needs its own endpoint configuration for logs.
        /// </remarks>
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

        /// <summary>
        /// PURPOSE: Registers the health check service and a basic "self" liveness check.
        /// </summary>
        /// <remarks>
        /// DEPENDS ON: ASP.NET Core health checks (part of the framework).
        ///
        /// OUTPUT: Returns the builder. "self" always reports Healthy and is tagged "live".
        /// It creates no URL by itself; MapDefaultEndpoints does that.
        ///
        /// ENABLE: Called by AddServiceDefaults.
        /// DISABLE: Remove that call. MapDefaultEndpoints must then be removed too,
        /// unless health checks are registered elsewhere, or startup fails.
        ///
        /// CODE CHANGES: To check SQLite, add the package
        /// Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore and register
        /// AddDbContextCheck for SqlDataBaseDataContext. Do not tag it "live".
        /// </remarks>
        public static TBuilder AddDefaultHealthChecks<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
        {
            builder.Services.AddHealthChecks()
                // Self liveness check — does not depend on SQL or any remote dependency.
                .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

            return builder;
        }

        /// <summary>
        /// PURPOSE: Exposes the health check URLs.
        /// </summary>
        /// <remarks>
        /// DEPENDS ON: Health checks registered by AddDefaultHealthChecks.
        ///
        /// OUTPUT: Returns the app. In Development:
        ///   /health runs all checks (readiness).
        ///   /alive runs only checks tagged "live" (liveness).
        /// Healthy and Degraded return HTTP 200; Unhealthy returns 503.
        ///
        /// ENABLE: Call app.MapDefaultEndpoints() after builder.Build().
        /// DISABLE: Remove that call.
        ///
        /// CODE CHANGES: Outside Development the URLs are not mapped. To use them in
        /// production (e.g. Kubernetes probes), change the environment condition and
        /// protect the endpoints (authorization or an internal-only port).
        /// If you have a fallback authorization policy, probes may need AllowAnonymous().
        /// </remarks>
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

        /// <summary>
        /// PURPOSE: Fallback service version for telemetry.
        /// </summary>
        /// <remarks>
        /// DEPENDS ON: The entry assembly's version.
        ///
        /// OUTPUT: A string such as "1.0.0.0", or "0.0.0.0" if it cannot be read.
        ///
        /// ENABLE: Used when OTEL_SERVICE_VERSION is not set.
        /// DISABLE: Set OTEL_SERVICE_VERSION to override the result.
        ///
        /// CODE CHANGES: Set the Version (or AssemblyVersion) property in the Web API
        /// .csproj to report a meaningful value.
        /// </remarks>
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
