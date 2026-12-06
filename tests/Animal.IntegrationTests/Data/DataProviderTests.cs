using Animal.Data;
using Animal.Data.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Animal.IntegrationTests.Data
{
    // AddAnimalData picks the database provider: SQL Server normally, SQLite on Azure (Milestone 5, deployment.md).
    public class DataProviderTests
    {
        [Fact]
        public void AddAnimalData_UsesSqlServer_ByDefault()
        {
            using var provider = new ServiceCollection()
                .AddAnimalData("Server=localhost;Database=unused")
                .BuildServiceProvider();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider.GetRequiredService<AnimalDbContext>();

            Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", context.Database.ProviderName);
        }

        [Fact]
        public async Task AddAnimalData_WithSqlite_CreatesSchemaAndSeedData()
        {
            var file = Path.Combine(Path.GetTempPath(), $"animal-{Guid.NewGuid():N}.db");
            try
            {
                using var provider = new ServiceCollection()
                    .AddAnimalData($"Data Source={file};Pooling=False", useSqlite: true)
                    .BuildServiceProvider();
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<AnimalDbContext>();

                Assert.Equal("Microsoft.EntityFrameworkCore.Sqlite", context.Database.ProviderName);
                Assert.True(await context.Database.EnsureCreatedAsync());
                Assert.Equal(2, await context.Shelters.CountAsync());
                Assert.Equal(5, await context.Pets.CountAsync());
            }
            finally
            {
                File.Delete(file);
            }
        }
    }
}
