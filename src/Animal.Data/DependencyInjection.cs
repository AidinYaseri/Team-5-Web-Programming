using Animal.Data.Context;
using Animal.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Animal.Data
{
    public static class DependencyInjection
    {
        // Registers the DbContext, the unit of work and the repositories. Called once from the API's Program.cs.
        // SQL Server normally. SQLite on Azure, where our Azure for Students subscription can't create Azure SQL
        // (docs/milestone-5/deployment.md). The integration tests already run every repository on SQLite.
        public static IServiceCollection AddAnimalData(this IServiceCollection services, string connectionString, bool useSqlite = false)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

            services.AddDbContext<AnimalDbContext>(options =>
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
            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AnimalDbContext>());
            services.AddScoped<IPetRepository, PetRepository>();
            services.AddScoped<IShelterRepository, ShelterRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IProfilePictureStore, ProfilePictureStore>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IAppointmentRepository, AppointmentRepository>();
            services.AddScoped<IAdoptionRepository, AdoptionRepository>();

            return services;
        }
    }
}
