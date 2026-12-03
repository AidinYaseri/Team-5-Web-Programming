using Animal.Users.Data.Context;
using Animal.Users.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Animal.Users.Data
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddAnimalUsersData(this IServiceCollection services, string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

            services.AddDbContext<UsersDbContext>(options => options.UseSqlServer(connectionString));
            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UsersDbContext>());
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IProfilePictureStore, ProfilePictureStore>();

            return services;
        }
    }
}
