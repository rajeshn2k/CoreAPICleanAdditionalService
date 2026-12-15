using Core.Library.Clean.AdditionalService;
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