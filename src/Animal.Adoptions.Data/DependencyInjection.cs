using Animal.Adoptions.Data.Context;
using Animal.Adoptions.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Animal.Adoptions.Data
{
    public static class DependencyInjection
    {
        // Registers the DbContext, the unit of work and the repositories. Called once from the service's Program.cs.
        // SQL Server normally. SQLite on Azure, where our Azure for Students subscription can't create Azure SQL (D8).
        public static IServiceCollection AddAdoptionsData(this IServiceCollection services, string connectionString, bool useSqlite = false)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

            services.AddDbContext<AdoptionsDbContext>(options =>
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
            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AdoptionsDbContext>());
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IAppointmentRepository, AppointmentRepository>();
            services.AddScoped<IAdoptionRepository, AdoptionRepository>();

            return services;
        }
    }
}
