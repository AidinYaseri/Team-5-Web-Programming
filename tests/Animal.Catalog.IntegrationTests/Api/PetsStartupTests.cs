using Animal.Contracts;
using System.Net.Http.Json;

namespace Animal.Catalog.IntegrationTests.Api
{
    // Uses the real Program.cs registrations (only the database provider is swapped) to check the DI wiring.
    public class PetsStartupTests : IClassFixture<CatalogApiFactory>
    {
        private readonly HttpClient _client;

        public PetsStartupTests(CatalogApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        // Controller -> PetService -> PetRepository -> CatalogDbContext all resolve, and the seed data comes back.
        [Fact]
        public async Task GetPets_WithRealServices_ReturnsSeedData()
        {
            var pets = await _client.GetFromJsonAsync<List<PetResponse>>("/api/pets");

            Assert.NotNull(pets);
            Assert.Equal(5, pets.Count);
        }
    }
}
