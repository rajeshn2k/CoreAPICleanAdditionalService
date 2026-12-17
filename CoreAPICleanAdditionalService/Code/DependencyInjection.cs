using Core.Library.Clean.AdditionalService;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Core.API.Clean.AdditionalService
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplicationOpenTelemetry(
            this IServiceCollection services,
            IConfiguration configuration,
            IWebHostEnvironment environment)
        {
            var applicationName =
            configuration["Application:Name"]
            ?? "CoreAPICleanAdditionalService";

            var applicationVersion =
                configuration["Application:Version"]
                ?? "1.0.0";

            var resourceBuilder = ResourceBuilder.CreateDefault()
                .AddService(
                    serviceName: applicationName,
                    serviceVersion: applicationVersion)
                .AddAttributes(new Dictionary<string, object>
                {
                    ["deployment.environment.name"] =
                        environment.EnvironmentName,

                    ["host.name"] =
                        Environment.MachineName,

                    ["process.pid"] =
                        Environment.ProcessId
                });

            // -----------------------------------------
            // Remove all existing default logging providers
            // -----------------------------------------

            services.AddLogging(logging =>
            {
                logging.ClearProviders();

                // OpenTelemetry becomes the only logging provider
                logging.AddOpenTelemetry(options =>
                {
                    options.SetResourceBuilder(resourceBuilder);

                    options.IncludeFormattedMessage = true;
                    options.IncludeScopes = true;
                    options.ParseStateValues = true;

                    // Local console output
                    options.AddConsoleExporter();

                    // Centralized telemetry
                    options.AddOtlpExporter();
                });
            });

            // -----------------------------------------
            // OpenTelemetry Tracing and Metrics
            // -----------------------------------------

            services.AddOpenTelemetry()
                
                .ConfigureResource(resource => resource
                    .AddService(
                        serviceName: applicationName,
                        serviceVersion: applicationVersion)
                    .AddAttributes(new Dictionary<string, object>
                    {
                        ["deployment.environment.name"] = environment.EnvironmentName,
                        ["host.name"] = Environment.MachineName,
                        ["process.pid"] = Environment.ProcessId
                    }))

                .WithTracing(tracing => tracing
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    //
                    //.AddEntityFrameworkCoreInstrumentation()
                    .AddOtlpExporter())

                .WithMetrics(metrics => metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddOtlpExporter());

            return services;
        }

        public static IServiceCollection AddApplicationServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddSingleton(configuration);

            // Dependency Injection for Entity Framework + SQLite
            ConfigureServices_DataAccess(services, configuration);

            services.AddTransient<BookDirector>();
            services.AddTransient<PersonDirector>();
            services.AddSingleton<ICacheService, InMemoryCacheService>();
            services.AddScoped<IMessagePublisher, InMemoryMessagePublisher>();

            return services;
        }

        private static void ConfigureServices_DataAccess(IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<SqlDataBaseDataContext>(options =>
                {
                    options.UseSqlite(configuration.GetConnectionString("SqliteDBContext"));

                    //ENABLE LOGGING DATA
                    options.EnableDetailedErrors();

                    //// This code will log SQL query with parameter values, which is sensitive data
                    //if (environment.IsDevelopment())
                    //{
                    //    options.EnableSensitiveDataLogging();
                    //}
                });

            services.AddScoped<DbContext>(sp => sp.GetRequiredService<SqlDataBaseDataContext>());

            // Repositories
            services.AddScoped<IEntityGenericRepository<Book>, EntityFrameworkBookRepository>();
            services.AddScoped<IEntityGenericRepository<Person>, EntityFrameworkPersonRepository>();

            // Unit of Work
            services.AddScoped<IUnitOfWork, SqlDatabaseUnitOfWork>();
        }
    }
}