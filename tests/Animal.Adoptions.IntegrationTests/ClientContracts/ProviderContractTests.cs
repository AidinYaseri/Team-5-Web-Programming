using System.Net;
using System.Text.Json;
using Animal.Adoptions.Api.Clients;
using Animal.Adoptions.IntegrationTests.TestDoubles;
using Animal.Contracts;

namespace Animal.Adoptions.IntegrationTests.ClientContracts
{
    // WI-5 acceptance criterion and D4: the Adoptions clients read what Catalog and Users actually send.
    // Each test serializes the providers' real response DTOs (Animal.Contracts.PetResponse and UserResponse, the types
    // their controllers return) with ASP.NET Core's web defaults, then checks the client reads every field back.
    // If a provider renames or retypes a field, these fail instead of the adopter's request.
    public sealed class ProviderContractTests
    {
        private static HttpClient ClientFor(Func<HttpRequestMessage, HttpResponseMessage> respond, string baseAddress) =>
            new(new DelegateHandler(respond)) { BaseAddress = new Uri(baseAddress) };

        [Fact]
        public async Task CatalogClient_ReadsEveryFieldOfCatalogsPetResponse()
        {
            var sent = new PetResponse(7, "Biscuit", "Dog", "Beagle", 3, IsAvailable: true, ShelterId: 2);
            HttpRequestMessage? request = null;
            var catalog = new CatalogClient(ClientFor(r => { request = r; return FakeServicesHandler.Json(sent); }, "http://catalog.test/"));

            var received = await catalog.GetPetAsync(7);

            Assert.Equal(sent, received);
            Assert.Equal("/api/pets/7", request!.RequestUri!.AbsolutePath);
            Assert.Null(request.Headers.Authorization);
        }

        // The JSON names the client depends on, as the provider writes them.
        [Fact]
        public void CatalogPetResponse_SerializesWithTheNamesTheClientReads()
        {
            var json = JsonSerializer.Serialize(new PetResponse(7, "Biscuit", "Dog", "Beagle", 3, true, 2), JsonSerializerOptions.Web);

            Assert.Contains("\"id\":7", json);
            Assert.Contains("\"name\":\"Biscuit\"", json);
            Assert.Contains("\"isAvailable\":true", json);
            Assert.Contains("\"shelterId\":2", json);
        }

        [Fact]
        public async Task CatalogClient_NotFound_ReturnsNull()
        {
            var catalog = new CatalogClient(ClientFor(_ => new HttpResponseMessage(HttpStatusCode.NotFound), "http://catalog.test/"));

            Assert.Null(await catalog.GetPetAsync(999));
        }

        [Fact]
        public async Task CatalogClient_ServerError_Throws()
        {
            var catalog = new CatalogClient(ClientFor(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError), "http://catalog.test/"));

            await Assert.ThrowsAsync<HttpRequestException>(() => catalog.GetPetAsync(1));
        }

        // The body is Catalog's real UpdatePetRequest: every field of the pet unchanged except IsAvailable = false,
        // because PUT replaces the whole pet. Sent with the reviewer's token.
        [Fact]
        public async Task CatalogClient_MarkUnavailable_SendsCatalogsUpdatePetRequestWithEveryFieldKept()
        {
            var pet = new PetResponse(7, "Biscuit", "Dog", "Beagle", 3, IsAvailable: true, ShelterId: 2);
            HttpRequestMessage? request = null;
            string? body = null;
            var catalog = new CatalogClient(ClientFor(r =>
            {
                request = r;
                body = r.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }, "http://catalog.test/"));

            Assert.True(await catalog.MarkUnavailableAsync(pet, "reviewer-token"));

            Assert.Equal(HttpMethod.Put, request!.Method);
            Assert.Equal("/api/pets/7", request.RequestUri!.AbsolutePath);
            Assert.Equal("reviewer-token", request.Headers.Authorization?.Parameter);
            var sent = JsonSerializer.Deserialize<UpdatePetRequest>(body!, JsonSerializerOptions.Web)!;
            Assert.Equal(("Biscuit", "Dog", "Beagle", 3, false, 2), (sent.Name, sent.Species, sent.Breed, sent.Age, sent.IsAvailable, sent.ShelterId));
        }

        [Fact]
        public async Task CatalogClient_MarkUnavailable_NotFound_ReturnsFalse_AndRefusalThrows()
        {
            var pet = new PetResponse(7, "Biscuit", "Dog", "Beagle", 3, true, 2);
            var missing = new CatalogClient(ClientFor(_ => new HttpResponseMessage(HttpStatusCode.NotFound), "http://catalog.test/"));
            var refused = new CatalogClient(ClientFor(_ => new HttpResponseMessage(HttpStatusCode.Forbidden), "http://catalog.test/"));

            Assert.False(await missing.MarkUnavailableAsync(pet, "token"));
            await Assert.ThrowsAsync<HttpRequestException>(() => refused.MarkUnavailableAsync(pet, "token"));
        }

        [Fact]
        public async Task UsersClient_ReadsEveryFieldOfUsersUserResponse_AndForwardsTheToken()
        {
            var sent = new UserResponse(51, "Ada Adopter", "ada@example.test", "555-0100", HasPicture: true);
            HttpRequestMessage? request = null;
            var users = new UsersClient(ClientFor(r => { request = r; return FakeServicesHandler.Json(sent); }, "http://users.test/"));

            var received = await users.GetMeAsync("the-callers-token");

            Assert.Equal(sent, received);
            Assert.Equal("/api/users/me", request!.RequestUri!.AbsolutePath);
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("the-callers-token", request.Headers.Authorization?.Parameter);
        }

        [Fact]
        public void UsersUserResponse_SerializesWithTheIdNameTheClientReads()
        {
            var json = JsonSerializer.Serialize(new UserResponse(51, "Ada", "ada@example.test", "555-0100", false), JsonSerializerOptions.Web);

            Assert.Contains("\"id\":51", json);
        }

        // No profile yet (404), or a token Users won't accept for /me (401, 403): no local user, not an error.
        [Theory]
        [InlineData(HttpStatusCode.NotFound)]
        [InlineData(HttpStatusCode.Unauthorized)]
        [InlineData(HttpStatusCode.Forbidden)]
        public async Task UsersClient_NoProfileOrRefused_ReturnsNull(HttpStatusCode status)
        {
            var users = new UsersClient(ClientFor(_ => new HttpResponseMessage(status), "http://users.test/"));

            Assert.Null(await users.GetMeAsync("token"));
        }

        [Fact]
        public async Task UsersClient_ServerError_Throws()
        {
            var users = new UsersClient(ClientFor(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError), "http://users.test/"));

            await Assert.ThrowsAsync<HttpRequestException>(() => users.GetMeAsync("token"));
        }

        // HttpClient's own timeout (no resilience handler here) still becomes TimeoutException, so the API answers 503.
        [Fact]
        public async Task UsersClient_HttpClientTimeout_ThrowsTimeoutException()
        {
            var users = new UsersClient(new HttpClient(new HangingHandler())
            {
                BaseAddress = new Uri("http://users.test/"),
                Timeout = TimeSpan.FromMilliseconds(50)
            });

            await Assert.ThrowsAsync<TimeoutException>(() => users.GetMeAsync("token"));
        }

        private sealed class DelegateHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                Task.FromResult(respond(request));
        }

        private sealed class HangingHandler : HttpMessageHandler
        {
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
                throw new InvalidOperationException("Unreachable.");
            }
        }
    }
}
