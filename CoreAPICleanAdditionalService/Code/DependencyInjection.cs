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

            // Logger
            //services.AddSingleton<ServiceActionLogger>();

            // Dependency Injection for Entity Framework + SQLite
            ConfigureServices_DataAccess(services, configuration);

            // Dependency Injection and Register for Directors
            services.AddTransient<BookDirector>();
            services.AddTransient<PersonDirector>();

            services.AddSingleton<ICacheService, InMemoryCacheService>();

            services.AddScoped<IMessagePublisher, InMemoryMessagePublisher>();

            return services;
        }

        //Dependency Injection for Entity Framework + SQLite
        private static void ConfigureServices_DataAccess(IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<SqlDataBaseDataContext>(options =>
                {
                    options.UseSqlite(configuration.GetConnectionString("SqliteDBContext"));

                    options.EnableDetailedErrors();
                    options.EnableSensitiveDataLogging();

                    options.LogTo(Console.WriteLine, LogLevel.Error);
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