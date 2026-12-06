using Animal.Adoptions.Data.Repositories;
using Animal.Adoptions.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Animal.Adoptions.Data.Context
{
    // The Adoptions service's own database (adoptionsdb, D3). Nothing outside this service reads or writes it.
    public class AdoptionsDbContext : DbContext, IUnitOfWork
    {
        public AdoptionsDbContext(DbContextOptions<AdoptionsDbContext> options) : base(options)
        {
        }

        public DbSet<AdoptionApplication> AdoptionApplications => Set<AdoptionApplication>();
        public DbSet<Appointment> Appointments => Set<Appointment>();
        public DbSet<Notification> Notifications => Set<Notification>();

        // Each entity's mapping lives in its own IEntityTypeConfiguration class in Configurations/.
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AdoptionsDbContext).Assembly);
        }
    }
}
