using Core.Library.Clean.AdditionalService;
using EfCore.Observability.DependencyInjection;
using Microsoft.EntityFrameworkCore;

namespace Core.API.Clean.AdditionalService
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplicationServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddSingleton(configuration);

            // EF Core Observability (Phase 1 / Phase 10)
            // Registers options, error classifier, metrics, tracing, logging, and all interceptors.
            services.AddEfCoreObservability(configuration);

            ConfigureServices_DataAccess(services, configuration);

            // Add Unit of Work and Directors
            services.AddTransient<BookDirector>();
            services.AddTransient<PersonDirector>();

            services.AddScoped<IMessagePublisher, EmptyMessagePublisher>();

            return services;
        }

        private static void ConfigureServices_DataAccess(IServiceCollection services, IConfiguration configuration)
        {
            // Add Entity Framework + SQLite
            // EnableSensitiveDataLogging and LogTo(Console.WriteLine) have been removed
            // as part of task 1.10. The observability framework provides structured
            // telemetry via its own interceptors and ILogger pipeline instead.
            services.AddDbContext<SqlDataBaseDataContext>((sp, options) =>
            {
                options.UseSqlite(configuration.GetConnectionString("SqliteDBContext"));
                options.EnableDetailedErrors();

                // Attach all observability interceptors (Phase 10 / task 10.3).
                options.AddObservabilityToDbContext(sp);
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
