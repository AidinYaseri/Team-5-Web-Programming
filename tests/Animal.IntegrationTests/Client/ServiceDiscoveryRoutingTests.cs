extern alias ClientApp;

using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ClientProgram = ClientApp::Program;
using ClientServices = ClientApp::Animal.Client.Services;

namespace Animal.IntegrationTests.Client
{
    // WI-6: each typed API client in the real Blazor client calls the service that owns its data (D1), through
    // service discovery (D4), not one shared API address. The addresses here stand in for what the AppHost supplies.
    public sealed class ServiceDiscoveryRoutingTests : IDisposable
    {
        private readonly RecordingHandler _handler = new();
        private readonly WebApplicationFactory<ClientProgram> _factory;

        public ServiceDiscoveryRoutingTests()
        {
            _factory = new WebApplicationFactory<ClientProgram>().WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Services:catalog:http:0", "http://catalog.test");
                builder.UseSetting("Services:users:http:0", "http://users.test");
                builder.UseSetting("Services:adoptions:http:0", "http://adoptions.test");
                builder.ConfigureTestServices(services =>
                    services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() => _handler)));
            });
        }

        // Typed clients are registered under their type's name.
        [Theory]
        [InlineData(nameof(ClientServices.PetsApiClient), "api/pets", "catalog.test")]
        [InlineData(nameof(ClientServices.SheltersApiClient), "api/shelters", "catalog.test")]
        [InlineData(nameof(ClientServices.UsersApiClient), "api/users/me", "users.test")]
        [InlineData(nameof(ClientServices.AdoptionsApiClient), "api/adoptions/mine", "adoptions.test")]
        [InlineData(nameof(ClientServices.AppointmentsApiClient), "api/appointments", "adoptions.test")]
        [InlineData(nameof(ClientServices.NotificationsApiClient), "api/notifications", "adoptions.test")]
        public async Task EachApiClient_CallsTheServiceThatOwnsItsData(string clientName, string path, string expectedHost)
        {
            var http = _factory.Services.GetRequiredService<IHttpClientFactory>().CreateClient(clientName);

            using var response = await http.GetAsync(path);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var request = Assert.Single(_handler.Requests);
            Assert.Equal(expectedHost, request.Host);
            Assert.Equal("/" + path, request.AbsolutePath);
        }

        [Theory]
        [InlineData(nameof(ClientServices.PetsApiClient), "https+http://catalog/")]
        [InlineData(nameof(ClientServices.SheltersApiClient), "https+http://catalog/")]
        [InlineData(nameof(ClientServices.UsersApiClient), "https+http://users/")]
        [InlineData(nameof(ClientServices.AdoptionsApiClient), "https+http://adoptions/")]
        [InlineData(nameof(ClientServices.AppointmentsApiClient), "https+http://adoptions/")]
        [InlineData(nameof(ClientServices.NotificationsApiClient), "https+http://adoptions/")]
        public void EachApiClient_UsesAServiceDiscoveryName_NotAHostAndPort(string clientName, string expected)
        {
            var http = _factory.Services.GetRequiredService<IHttpClientFactory>().CreateClient(clientName);

            Assert.Equal(new Uri(expected), http.BaseAddress);
        }

        public void Dispose() => _factory.Dispose();

        private sealed class RecordingHandler : HttpMessageHandler
        {
            private readonly List<Uri> _requests = [];

            public IReadOnlyList<Uri> Requests
            {
                get
                {
                    lock (_requests)
                    {
                        return _requests.ToList();
                    }
                }
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                lock (_requests)
                {
                    _requests.Add(request.RequestUri!);
                }

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("[]") });
            }
        }
    }
}
