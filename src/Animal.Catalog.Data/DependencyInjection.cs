using Animal.Catalog.Data.Context;
using Animal.Catalog.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Animal.Catalog.Data
{
    public static class DependencyInjection
    {
        // Registers the DbContext, the unit of work and the repositories. Called once from the service's Program.cs.
        // SQL Server normally. SQLite on Azure, where our Azure for Students subscription can't create Azure SQL (D8).
        public static IServiceCollection AddCatalogData(this IServiceCollection services, string connectionString, bool useSqlite = false)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

            services.AddDbContext<CatalogDbContext>(options =>
            {
                if (useSqlite)
                {
                    options.UseSqlite(connectionString);
                }
                else
                {
                    options.UseSqlServer(connectionString);
                }
            });
            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<CatalogDbContext>());
            services.AddScoped<IPetRepository, PetRepository>();
            services.AddScoped<IShelterRepository, ShelterRepository>();

            return services;
        }
    }
}
