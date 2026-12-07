using Animal.Catalog.Data.Repositories;
using Animal.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Animal.Catalog.Data.Context
{
    // The Catalog service's own database (D3): pets and the shelters they belong to. Nothing else reads or writes it.
    public class CatalogDbContext : DbContext, IUnitOfWork
    {
        public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options)
        {
        }

        public DbSet<Pet> Pets => Set<Pet>();
        public DbSet<Shelter> Shelters => Set<Shelter>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogDbContext).Assembly);
        }
    }
}
