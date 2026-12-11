using Core.Library.Clean.AdditionalService;
using Core.API.Clean.AdditionalService;
using EfCore.Observability.Metrics;
using EfCore.Observability.Tracing;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

public static class Program
{
    public static void Main(string[] args)
    {
        string assemblyName = System.Reflection.Assembly.GetExecutingAssembly().GetName().Name ?? "AdditionalService";

        // Resolve environment
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        if (string.IsNullOrEmpty(environment))
            environment = "Development";

        // Build configuration
        IConfiguration config = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: true)
            .Build();

        // Read Kestrel endpoint
        string kestrelEndpointUrl = config.GetSection("Kestrel:Endpoints:Http:Url").Value ?? "http://localhost:8080";

        var builder = WebApplication.CreateBuilder(args);

        // Apply configuration + Kestrel
        builder.Configuration.AddConfiguration(config);

        builder.WebHost.ConfigureKestrel(options =>
        {
            if (!string.IsNullOrEmpty(kestrelEndpointUrl))
            {
                var uri = new Uri(kestrelEndpointUrl);

                options.ListenAnyIP(uri.Port, listenOptions =>
                {
                    if (uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
                    {
                        listenOptions.UseHttps();
                    }
                });
            }
        });

        // Dependency Injection - Application Services
        builder.Services.AddApplicationServices(builder.Configuration);

        // OpenTelemetry Metrics (Phase 10.4)
        // Note: Do NOT add AddEntityFrameworkCoreInstrumentation() — the custom
        // observability framework handles all EF database spans to prevent duplicates.
        builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics =>
            {
                metrics.AddMeter(DatabaseMetrics.MeterName);
                // Export via OTLP when OTEL_EXPORTER_OTLP_ENDPOINT is configured.
                metrics.AddOtlpExporter();
            })
            .WithTracing(tracing =>
            {
                tracing.AddSource(DatabaseTracing.ActivitySourceName);
                // Export via OTLP when OTEL_EXPORTER_OTLP_ENDPOINT is configured.
                tracing.AddOtlpExporter();
            });

        // Add CORS
        builder.Services.AddCors(options =>
        {
            options.AddPolicy("AllowAll",
                policy =>
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
        });

        // Services
        builder.Services.AddControllers();

        //SWAGER
        builder.Services.AddOpenApi();
        builder.Services.AddEndpointsApiExplorer();

        var app = builder.Build();

        // Pipeline

        // ------------------------------------------------------------
        // Correlation ID
        // ------------------------------------------------------------

        app.UseCorrelationId();

        // ------------------------------------------------------------
        // Global Exception Handler
        // ------------------------------------------------------------

        app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

        // Use CORS
        app.UseCors("AllowAll");

        // Pipeline
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/openapi/v1.json", $"{assemblyName} v1");
            });
        }

        //app.UseHttpsRedirection();
        app.UseAuthorization();
        app.MapControllers();

        CreateDbIfNotExists(app);

        app.Run();
    }
    private static void CreateDbIfNotExists(IHost host)
    {
        using var scope = host.Services.CreateScope();
        var services = scope.ServiceProvider;

        var dbContext = services.GetRequiredService<SqlDataBaseDataContext>();

        // Create database if it does not exist
        dbContext.Database.EnsureCreated();

        //Data Seeding
        //DatabaseInitializerPerson.Initialize(dbContext);
        //DatabaseInitializerBook.Initialize(dbContext);
    }
}
