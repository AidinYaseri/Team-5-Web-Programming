using System.Net;
using System.Net.Http.Json;
using Animal.Adoptions.IntegrationTests.TestDoubles;
using Animal.Contracts;
using Polly.Timeout;

namespace Animal.Adoptions.IntegrationTests.Api
{
    // WI-5 acceptance criterion: a Catalog or Users failure returns 503 (timeout) or 500 (anything else),
    // with nothing saved, the same generic failure as Milestone 4 (D4). Also checks how each call is made:
    // Catalog without a token, Users with the caller's own token.
    public sealed class DependencyFailureTests : IClassFixture<AdoptionsApiFactory>
    {
        private readonly AdoptionsApiFactory _factory;

        public DependencyFailureTests(AdoptionsApiFactory factory)
        {
            _factory = factory;
            factory.Reset();
            factory.OtherServices.AddUser(51);
            factory.OtherServices.AddPet(1, "Biscuit");
        }

        private HttpClient Adopter() => _factory.CreateAuthenticatedClient("51", ["adoptions.read", "adoptions.write", "users.read"]);

        private static Task<HttpResponseMessage> ApplyAsync(HttpClient client) =>
            client.PostAsJsonAsync("/api/adoptions", new CreateAdoptionRequest { PetId = 1 });

        private void AssertNothingSaved()
        {
            Assert.Equal(0, _factory.Query(db => db.AdoptionApplications.Count()));
            Assert.Equal(0, _factory.Query(db => db.Notifications.Count()));
        }

        // The resilience handler's timeout throws TimeoutRejectedException; it must surface as 503.
        public static TheoryData<string, Func<HttpResponseMessage>, HttpStatusCode> Failures => new()
        {
            { "catalog", () => new HttpResponseMessage(HttpStatusCode.InternalServerError), HttpStatusCode.InternalServerError },
            { "catalog", () => throw new HttpRequestException("Connection refused."), HttpStatusCode.InternalServerError },
            { "catalog", () => throw new TimeoutRejectedException("Catalog timed out."), HttpStatusCode.ServiceUnavailable },
            { "users", () => new HttpResponseMessage(HttpStatusCode.InternalServerError), HttpStatusCode.InternalServerError },
            { "users", () => throw new HttpRequestException("Connection refused."), HttpStatusCode.InternalServerError },
            { "users", () => throw new TimeoutRejectedException("Users timed out."), HttpStatusCode.ServiceUnavailable },
        };

        [Theory]
        [MemberData(nameof(Failures))]
        public async Task Apply_WhenAServiceFails_ReturnsGenericFailureAndSavesNothing(
            string service, Func<HttpResponseMessage> failure, HttpStatusCode expected)
        {
            if (service == "catalog")
            {
                _factory.OtherServices.CatalogFailure = failure;
            }
            else
            {
                _factory.OtherServices.UsersFailure = failure;
            }

            using var client = Adopter();

            var response = await ApplyAsync(client);
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(expected, response.StatusCode);
            // Generic ProblemDetails: no exception text, no stack trace, nothing about the other service.
            Assert.DoesNotContain("Connection refused", body);
            Assert.DoesNotContain("timed out", body);
            Assert.DoesNotContain("stackTrace", body, StringComparison.OrdinalIgnoreCase);
            AssertNothingSaved();
        }

        [Fact]
        public async Task Approve_WhenCatalogFails_LeavesTheApplicationPending()
        {
            using var adopter = Adopter();
            var applied = await ApplyAsync(adopter);
            Assert.Equal(HttpStatusCode.Created, applied.StatusCode);
            var created = (await applied.Content.ReadFromJsonAsync<AdoptionResponse>())!;
            using var reviewer = _factory.CreateAuthenticatedClient("staff-1", ["adoptions.review"], AdoptionsApiFactory.StaffRoles);
            _factory.OtherServices.CatalogFailure = () => new HttpResponseMessage(HttpStatusCode.InternalServerError);

            var response = await reviewer.PostAsync($"/api/adoptions/{created.Id}/approve", content: null);

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal("Pending", _factory.Query(db => db.AdoptionApplications.Single().Status.ToString()));
            // Only the "we received your application" notification from applying.
            Assert.Equal(1, _factory.Query(db => db.Notifications.Count()));
        }

        // D4: Catalog is updated before the approval is saved. If Catalog refuses the update (or fails), nothing is saved:
        // the application stays pending, no new notifications, and the pet keeps its availability.
        [Theory]
        [InlineData(HttpStatusCode.InternalServerError)]
        [InlineData(HttpStatusCode.Forbidden)]
        public async Task Approve_WhenCatalogUpdateFails_ReturnsServerErrorAndSavesNothing(HttpStatusCode catalogAnswer)
        {
            using var adopter = Adopter();
            var applied = await ApplyAsync(adopter);
            var created = (await applied.Content.ReadFromJsonAsync<AdoptionResponse>())!;
            using var reviewer = _factory.CreateAuthenticatedClient("staff-1", ["adoptions.review"], AdoptionsApiFactory.StaffRoles);
            _factory.OtherServices.CatalogUpdateFailure = () => new HttpResponseMessage(catalogAnswer);

            var response = await reviewer.PostAsync($"/api/adoptions/{created.Id}/approve", content: null);

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal("Pending", _factory.Query(db => db.AdoptionApplications.Single().Status.ToString()));
            Assert.Equal(1, _factory.Query(db => db.Notifications.Count()));
            Assert.True(_factory.OtherServices.Pets[1].IsAvailable);
        }

        // The PUT is not retried (unsafe method), so a failed update is attempted exactly once.
        [Fact]
        public async Task Approve_WhenCatalogUpdateFails_IsNotRetried()
        {
            using var adopter = Adopter();
            var created = (await (await ApplyAsync(adopter)).Content.ReadFromJsonAsync<AdoptionResponse>())!;
            using var reviewer = _factory.CreateAuthenticatedClient("staff-1", ["adoptions.review"], AdoptionsApiFactory.StaffRoles);
            _factory.OtherServices.CatalogUpdateFailure = () => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

            await reviewer.PostAsync($"/api/adoptions/{created.Id}/approve", content: null);

            Assert.Single(_factory.OtherServices.Requests, r => r.Method == HttpMethod.Put);
        }

        // D4: the Users call carries the caller's own access token, unchanged; the anonymous Catalog call carries none.
        [Fact]
        public async Task Apply_ForwardsTheCallersTokenToUsers_AndSendsNoTokenToCatalog()
        {
            var token = _factory.CreateToken("51", ["adoptions.write", "users.read"]);
            using var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            Assert.Equal(HttpStatusCode.Created, (await ApplyAsync(client)).StatusCode);

            var requests = _factory.OtherServices.Requests;
            var usersCall = Assert.Single(requests, r => r.Uri.Host == FakeServicesHandler.UsersHost);
            Assert.Equal("/api/users/me", usersCall.Uri.AbsolutePath);
            Assert.Equal($"Bearer {token}", usersCall.Authorization);
            var catalogCall = Assert.Single(requests, r => r.Uri.Host == FakeServicesHandler.CatalogHost);
            Assert.Equal("/api/pets/1", catalogCall.Uri.AbsolutePath);
            Assert.Null(catalogCall.Authorization);
        }

        // Without a token there is nobody to look up, so Users is never called.
        [Fact]
        public async Task AnonymousRequest_DoesNotCallUsers()
        {
            using var client = _factory.CreateClient();

            var response = await client.GetAsync("/api/notifications");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.DoesNotContain(_factory.OtherServices.Requests, r => r.Uri.Host == FakeServicesHandler.UsersHost);
        }
    }
}
