using Animal.Contracts;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Animal.Catalog.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Animal.Catalog.IntegrationTests.Api
{
    public class PetsEndpointTests : IClassFixture<CatalogApiFactory>
    {
        private readonly CatalogApiFactory _factory;
        private readonly HttpClient _client;

        public PetsEndpointTests(CatalogApiFactory factory)
        {
            _factory = factory;
            factory.Adoptions.Reset();

            // xUnit makes a new instance per test, so every test starts from these known pets, not the seed data.
            factory.ResetPets(
            [
                new Pet { Id = 1, Name = "Biscuit", Species = "Dog", Breed = "Beagle", Age = 3, IsAvailable = true, ShelterId = 1 },
                new Pet { Id = 2, Name = "Mochi", Species = "Cat", Breed = "Siamese", Age = 1, IsAvailable = true, ShelterId = 1 },
                new Pet { Id = 3, Name = "Rex", Species = "Dog", Breed = "German Shepherd", Age = 7, IsAvailable = false, ShelterId = 2 }
            ]);

            _client = factory.CreateClient();
        }

        private static CreatePetRequest NewPet() =>
            new() { Name = "Nugget", Species = "Rabbit", Breed = "Mini Rex", Age = 1, IsAvailable = true, ShelterId = 2 };

        private async Task<int[]> GetIdsAsync(string url)
        {
            var response = await _client.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var pets = await response.Content.ReadFromJsonAsync<List<PetResponse>>();
            Assert.NotNull(pets);
            return pets.Select(p => p.Id).ToArray();
        }

        // Builds a write request. With a scope, it carries a real signed access token for that scope
        // (from CatalogApiFactory); without one, it has no Authorization header at all.
        private HttpRequestMessage WriteRequest(HttpMethod method, string url, object? body = null, string? scope = null)
        {
            var request = new HttpRequestMessage(method, url);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            if (scope is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _factory.CreateToken(scopes: [scope], roles: CatalogApiFactory.StaffRoles));
            }

            return request;
        }

        [Fact]
        public async Task GetPets_WithoutQuery_ReturnsAllPets()
        {
            var ids = await GetIdsAsync("/api/pets");

            Assert.Equal([1, 2, 3], ids);
        }

        [Fact]
        public async Task GetPets_BySpecies_ReturnsMatchingPets()
        {
            var ids = await GetIdsAsync("/api/pets?species=dog");

            Assert.Equal([1, 3], ids);
        }

        [Fact]
        public async Task GetPets_BySpecies_UppercaseIsEquivalent()
        {
            var lower = await GetIdsAsync("/api/pets?species=dog");
            var upper = await GetIdsAsync("/api/pets?species=DOG");

            Assert.Equal(lower, upper);
        }

        [Fact]
        public async Task GetPets_WithAllFilters_ReturnsOnlyPetsMatchingEveryFilter()
        {
            var ids = await GetIdsAsync("/api/pets?species=Dog&maxAge=5&availableOnly=true");

            Assert.Equal([1], ids);
        }

        [Fact]
        public async Task GetPets_SpeciesExactlyFiftyCharacters_ReturnsOk()
        {
            var fifty = new string('a', 50);
            var ids = await GetIdsAsync($"/api/pets?species={fifty}");

            // GetIdsAsync already checks for 200, so this proves the length is allowed. No pet has that species.
            Assert.Empty(ids);
        }

        [Fact]
        public async Task GetPets_WhenNothingMatches_ReturnsEmptyArray()
        {
            Assert.Empty(await GetIdsAsync("/api/pets?species=parrot"));
        }

        [Fact]
        public async Task GetPets_MaxAge100_ReturnsAllPets()
        {
            var ids = await GetIdsAsync("/api/pets?maxAge=100");

            Assert.Equal([1, 2, 3], ids);
        }

        [Fact]
        public async Task GetPets_ReturnsDtoFieldsAsCamelCaseJson()
        {
            var json = await _client.GetStringAsync("/api/pets?species=cat");

            Assert.Contains("\"name\":\"Mochi\"", json);
            Assert.Contains("\"isAvailable\":true", json);
        }

        [Theory]
        [InlineData("/api/pets?maxAge=-1")]
        [InlineData("/api/pets?maxAge=101")]
        [InlineData("/api/pets?maxAge=abc")]
        [InlineData("/api/pets?maxAge=3.5")]
        [InlineData("/api/pets?availableOnly=maybe")]
        public async Task GetPets_WithInvalidQuery_ReturnsValidationProblem(string url)
        {
            var response = await _client.GetAsync(url);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
            Assert.NotNull(problem);
            Assert.NotEmpty(problem.Errors);
        }

        [Fact]
        public async Task GetPets_WithSpeciesLongerThan50Characters_ReturnsBadRequest()
        {
            var response = await _client.GetAsync("/api/pets?species=" + new string('a', 51));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task GetPets_AvailableOnlyFalse_EqualsNoFilter()
        {
            var none = await GetIdsAsync("/api/pets");
            var withFalse = await GetIdsAsync("/api/pets?availableOnly=false");

            Assert.Equal(none, withFalse);
        }


        [Fact]
        public async Task GetPet_Existing_ReturnsPet()
        {
            var pet = await _client.GetFromJsonAsync<PetResponse>("/api/pets/2");

            Assert.NotNull(pet);
            Assert.Equal("Mochi", pet.Name);
        }

        [Fact]
        public async Task GetPet_Missing_ReturnsNotFoundProblem()
        {
            var response = await _client.GetAsync("/api/pets/999");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }

        [Fact]
        public async Task CreatePet_Valid_ReturnsCreatedWithLocation()
        {
            using var request = WriteRequest(HttpMethod.Post, "/api/pets", NewPet(), scope: "pets.write");
            using var response = await _client.SendAsync(request);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var created = await response.Content.ReadFromJsonAsync<PetResponse>();
            Assert.NotNull(created);
            Assert.Equal("Nugget", created.Name);
            Assert.EndsWith($"/api/pets/{created.Id}", response.Headers.Location?.ToString(), StringComparison.OrdinalIgnoreCase);

            // It really was saved: a separate request finds it.
            var fetched = await _client.GetFromJsonAsync<PetResponse>($"/api/pets/{created.Id}");
            Assert.Equal(created, fetched);
        }

        [Fact]
        public async Task CreatePet_MissingName_ReturnsValidationProblem()
        {
            var request = NewPet();
            request.Name = "";

            using var message = WriteRequest(HttpMethod.Post, "/api/pets", request, scope: "pets.write");
            using var response = await _client.SendAsync(message);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreatePet_UnknownShelter_ReturnsNotFound()
        {
            var request = NewPet();
            request.ShelterId = 99;

            using var message = WriteRequest(HttpMethod.Post, "/api/pets", request, scope: "pets.write");
            using var response = await _client.SendAsync(message);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task CreatePet_WithoutAuthentication_Returns401()
        {
            using var message = WriteRequest(HttpMethod.Post, "/api/pets", NewPet());
            using var response = await _client.SendAsync(message);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreatePet_WithoutWritePermission_Returns403()
        {
            using var message = WriteRequest(HttpMethod.Post, "/api/pets", NewPet(), scope: "pets.read");
            using var response = await _client.SendAsync(message);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task UpdatePet_Existing_ReturnsNoContentAndSaves()
        {
            var request = new UpdatePetRequest { Name = "Biscuit", Species = "Dog", Breed = "Beagle", Age = 4, IsAvailable = false, ShelterId = 1 };

            using var message = WriteRequest(HttpMethod.Put, "/api/pets/1", request, scope: "pets.write");
            using var response = await _client.SendAsync(message);

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            var pet = await _client.GetFromJsonAsync<PetResponse>("/api/pets/1");
            Assert.Equal(4, pet!.Age);
            Assert.False(pet.IsAvailable);
        }

        [Fact]
        public async Task UpdatePet_Missing_ReturnsNotFound()
        {
            var request = new UpdatePetRequest { Name = "Ghost", Species = "Cat", Age = 2, ShelterId = 1 };

            using var message = WriteRequest(HttpMethod.Put, "/api/pets/999", request, scope: "pets.write");
            using var response = await _client.SendAsync(message);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task UpdatePet_WithoutAuthentication_Returns401()
        {
            var request = new UpdatePetRequest { Name = "Ghost", Species = "Cat", Age = 2, ShelterId = 1 };

            using var message = WriteRequest(HttpMethod.Put, "/api/pets/1", request);
            using var response = await _client.SendAsync(message);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task UpdatePet_WithoutWritePermission_Returns403()
        {
            var request = new UpdatePetRequest { Name = "Ghost", Species = "Cat", Age = 2, ShelterId = 1 };

            using var message = WriteRequest(HttpMethod.Put, "/api/pets/1", request, scope: "pets.read");
            using var response = await _client.SendAsync(message);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task DeletePet_Existing_ReturnsNoContentAndRemovesIt()
        {
            using var message = WriteRequest(HttpMethod.Delete, "/api/pets/3", scope: "pets.write");
            using var response = await _client.SendAsync(message);

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/api/pets/3")).StatusCode);
        }

        [Fact]
        public async Task DeletePet_Missing_ReturnsNotFound()
        {
            using var message = WriteRequest(HttpMethod.Delete, "/api/pets/999", scope: "pets.write");
            using var response = await _client.SendAsync(message);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task DeletePet_WithoutAuthentication_Returns401()
        {
            using var message = WriteRequest(HttpMethod.Delete, "/api/pets/1");
            using var response = await _client.SendAsync(message);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task DeletePet_WithoutWritePermission_Returns403()
        {
            using var message = WriteRequest(HttpMethod.Delete, "/api/pets/1", scope: "pets.read");
            using var response = await _client.SendAsync(message);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        // Applications live in the Adoptions service now (D3), so Catalog asks it before deleting (D4).
        [Fact]
        public async Task DeletePet_WithPendingApplicationInAdoptions_ReturnsConflictAndKeepsPet()
        {
            _factory.Adoptions.PendingPetIds = [1];

            using var request = WriteRequest(HttpMethod.Delete, "/api/pets/1", scope: "pets.write");
            using var response = await _client.SendAsync(request);

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/pets/1")).StatusCode);
        }

        [Fact]
        public async Task DeletePet_AsksAdoptionsWithTheStaffMembersOwnToken()
        {
            using var request = WriteRequest(HttpMethod.Delete, "/api/pets/2", scope: "pets.write");
            var sentToken = request.Headers.Authorization!.Parameter;

            using var response = await _client.SendAsync(request);

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal(sentToken, _factory.Adoptions.LastAccessToken);
        }

        // Same failure rule as the other service calls (D4): a timeout is 503, anything else 500, and nothing changes.
        [Theory]
        [InlineData(true, HttpStatusCode.ServiceUnavailable)]
        [InlineData(false, HttpStatusCode.InternalServerError)]
        public async Task DeletePet_WhenAdoptionsFails_ReturnsGenericErrorAndKeepsPet(bool timeout, HttpStatusCode expected)
        {
            _factory.Adoptions.Failure = timeout
                ? new TimeoutException("The Adoptions service did not respond in time.")
                : new HttpRequestException("Adoptions returned 500.");

            using var request = WriteRequest(HttpMethod.Delete, "/api/pets/1", scope: "pets.write");
            using var response = await _client.SendAsync(request);

            Assert.Equal(expected, response.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/pets/1")).StatusCode);
        }
    }
}
