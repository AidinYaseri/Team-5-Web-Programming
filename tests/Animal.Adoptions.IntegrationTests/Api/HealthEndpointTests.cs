using System.Net;
using Animal.Adoptions.IntegrationTests.TestDoubles;

namespace Animal.Adoptions.IntegrationTests.Api;

// WI-5 acceptance criterion: /health is healthy. Azure Container Apps and the smoke check call it without a token,
// so it must work anonymously, reveal nothing, and not depend on Catalog or Users being up.
public class HealthEndpointTests : IClassFixture<AdoptionsApiFactory>
{
    private readonly AdoptionsApiFactory _factory;

    public HealthEndpointTests(AdoptionsApiFactory factory)
    {
        _factory = factory;
        factory.Reset();
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    public async Task HealthEndpoint_WithoutToken_ReturnsHealthyAndNoDetails(string path)
    {
        _factory.OtherServices.CatalogFailure = () => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        _factory.OtherServices.UsersFailure = () => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", body);
    }
}
