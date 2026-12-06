using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Animal.Adoptions.Data.Context
{
    // Used by `dotnet ef` only. At run time the connection string comes from the AppHost or user-secrets.
    public class AdoptionsDbContextFactory : IDesignTimeDbContextFactory<AdoptionsDbContext>
    {
        public AdoptionsDbContext CreateDbContext(string[] args)
        {
            var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__adoptionsdb")
                ?? "Server=(localdb)\\mssqllocaldb;Database=AnimalAdoptions;Trusted_Connection=True;TrustServerCertificate=True";

            var optionsBuilder = new DbContextOptionsBuilder<AdoptionsDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            return new AdoptionsDbContext(optionsBuilder.Options);
        }
    }
}
