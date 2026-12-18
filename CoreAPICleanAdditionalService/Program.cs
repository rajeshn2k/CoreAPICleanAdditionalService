using Asp.Versioning;
using Core.API.Clean.AdditionalService;
using Core.Library.Clean.AdditionalService;
using Serilog;
using Serilog.Sinks.OpenTelemetry;

public static class Program
{
    public static void Main(string[] args)
    {
        string assemblyName = System.Reflection.Assembly.GetExecutingAssembly().GetName().Name ?? "AdditionalService";

        var builder = WebApplication.CreateBuilder(args);

        builder.AddServiceDefaults();

        // --------------------------------------------------
        // Configure Serilog
        // --------------------------------------------------
        builder.Host.UseSerilog((context, services, configuration) =>
        {
            configuration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext();

            // Add OTLP log export via Serilog when an OTLP endpoint is configured.
            // This is the single intentional OTLP log path — the OpenTelemetry ILogger
            // provider is NOT added in ServiceDefaults to prevent duplicate export.
            var otlpEndpoint = context.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];
            if (!string.IsNullOrWhiteSpace(otlpEndpoint))
            {
                // Determine protocol: default to grpc, honour OTEL_EXPORTER_OTLP_PROTOCOL.
                var protocol = context.Configuration["OTEL_EXPORTER_OTLP_PROTOCOL"]
                    ?.ToLowerInvariant() switch
                {
                    "http/protobuf" => OtlpProtocol.HttpProtobuf,
                    _               => OtlpProtocol.Grpc
                };

                configuration.WriteTo.OpenTelemetry(options =>
                {
                    options.Endpoint = otlpEndpoint;
                    options.Protocol = protocol;

                    // Attach the same service.name the OTel SDK uses so logs
                    // and traces are correlated by service identity in the backend.
                    options.ResourceAttributes = new Dictionary<string, object>
                    {
                        ["service.name"] = context.Configuration["OTEL_SERVICE_NAME"]
                            ?? context.HostingEnvironment.ApplicationName,
                        ["deployment.environment.name"] =
                            context.HostingEnvironment.EnvironmentName
                    };
                });
            }
        });

        // ------------------------------------------------------------
        // Configuration
        // ------------------------------------------------------------

        string environment = builder.Environment.EnvironmentName;

        builder.Configuration.SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: true);

        // ------------------------------------------------------------
        // Kestrel
        // ------------------------------------------------------------

        string kestrelEndpointUrl = builder.Configuration
                .GetSection("Kestrel:Endpoints:Http:Url").Value ?? "http://localhost:8080";

        builder.WebHost.ConfigureKestrel(options =>
        {
            var uri = new Uri(kestrelEndpointUrl);

            options.ListenAnyIP(uri.Port, listenOptions =>
            {
                if (uri.Scheme.Equals(
                        "https",
                        StringComparison.OrdinalIgnoreCase))
                {
                    listenOptions.UseHttps();
                }
            });
        });

        // ------------------------------------------------------------
        // Application Services
        // ------------------------------------------------------------

        builder.Services.AddApplicationServices(builder.Configuration);

        //builder.Services.AddHostedService<InMemoryMessageConsumer>();

        // ------------------------------------------------------------
        // CORS
        // ------------------------------------------------------------

        builder.Services.AddCors(options =>
        {
            options.AddPolicy("AllowAll", policy =>
            {
                policy
                    .AllowAnyOrigin()
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });

        // ------------------------------------------------------------
        // Controllers
        // ------------------------------------------------------------

        builder.Services.AddControllers();

        // ------------------------------------------------------------
        // API Versioning
        // ------------------------------------------------------------

        builder.Services
            .AddApiVersioning(options =>
            {
                // Default API version
                options.DefaultApiVersion = new ApiVersion(1, 0);

                // If no version is specified, use v1
                options.AssumeDefaultVersionWhenUnspecified = true;

                // Adds response headers such as:
                // api-supported-versions: 1.0, 2.0
                options.ReportApiVersions = true;

                // Support multiple version readers:
                //
                // URL:
                //   /api/v2/Book
                //
                // Header:
                //   X-Api-Version: 2.0
                //
                // Query string:
                //   /api/Book?api-version=2.0
                //
                options.ApiVersionReader = ApiVersionReader.Combine(
                    new UrlSegmentApiVersionReader(),
                    new HeaderApiVersionReader("X-Api-Version"),
                    new QueryStringApiVersionReader("api-version"));
            })
            .AddApiExplorer(options =>
            {
                // Generates groups: (v1)(v2)
                options.GroupNameFormat = "'v'VVV";

                // Replaces {version:apiVersion} with the
                // actual version in generated API descriptions.
                options.SubstituteApiVersionInUrl = true;
            });

        // ------------------------------------------------------------
        // OpenAPI - V1
        // ------------------------------------------------------------

        builder.Services.AddOpenApi("v1", options =>
        {
            options.ShouldInclude = description => description.GroupName == "v1";
        });

        // ------------------------------------------------------------
        // OpenAPI - V2
        // ------------------------------------------------------------

        builder.Services.AddOpenApi("v2", options =>
        {
            options.ShouldInclude = description => description.GroupName == "v2";
        });

        // ------------------------------------------------------------
        // Build
        // ------------------------------------------------------------

        var app = builder.Build();

        // ------------------------------------------------------------
        // Build
        // ------------------------------------------------------------

        app.MapDefaultEndpoints();

        // ------------------------------------------------------------
        // Correlation ID
        // ------------------------------------------------------------

        app.UseCorrelationId();

        // Serilog request logging
        app.UseCustomSerilogRequestLogging();

        // ------------------------------------------------------------
        // Global Exception Handler
        // ------------------------------------------------------------

        app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

        // ------------------------------------------------------------
        // CORS
        // ------------------------------------------------------------

        app.UseCors("AllowAll");

        // ------------------------------------------------------------
        // OpenAPI / Swagger
        // ------------------------------------------------------------

        if (app.Environment.IsDevelopment())
        {
            // --------------------------------------------------------
            // OpenAPI JSON documents
            //
            // /openapi/v1.json
            // /openapi/v2.json
            // --------------------------------------------------------

            app.MapOpenApi("/openapi/{documentName}.json");

            // --------------------------------------------------------
            // Swagger UI
            //
            // /swagger
            // --------------------------------------------------------

            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint(
                    "/openapi/v1.json",
                    $"{assemblyName} v1");

                options.SwaggerEndpoint(
                    "/openapi/v2.json",
                    $"{assemblyName} v2");

                options.RoutePrefix = "swagger";
            });
        }

        // ------------------------------------------------------------
        // Authorization
        // ------------------------------------------------------------

        app.UseAuthorization();

        // ------------------------------------------------------------
        // Controllers
        // ------------------------------------------------------------

        app.MapControllers();

        // ------------------------------------------------------------
        // Database
        // ------------------------------------------------------------

        CreateDbIfNotExists(app);

        // ------------------------------------------------------------
        // Run
        // ------------------------------------------------------------

        app.Run();
    }

    // ------------------------------------------------------------
    // Database Initialization
    // ------------------------------------------------------------

    private static void CreateDbIfNotExists(IHost host)
    {
        using var scope = host.Services.CreateScope();

        var services = scope.ServiceProvider;

        var dbContext =
            services.GetRequiredService<SqlDataBaseDataContext>();

        dbContext.Database.EnsureCreated();
    }
}