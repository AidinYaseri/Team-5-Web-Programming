using Animal.Users.Data.Repositories;
using Animal.Users.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Animal.Users.Data.Context
{
    public class UsersDbContext : DbContext, IUnitOfWork
    {
        public UsersDbContext(DbContextOptions<UsersDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<ProfilePicture> ProfilePictures => Set<ProfilePicture>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(UsersDbContext).Assembly);
        }
    }
}
