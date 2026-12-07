using System.Net;

namespace Animal.Catalog.IntegrationTests.Api;

// Milestone 5 (WI-2): every service exposes Aspire's health endpoints. Azure Container Apps and the
// post-deployment smoke check call them without a token, so they must work anonymously and reveal nothing.
public class HealthEndpointTests : IClassFixture<CatalogApiFactory>
{
    private readonly CatalogApiFactory _factory;

    public HealthEndpointTests(CatalogApiFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    public async Task HealthEndpoint_WithoutToken_ReturnsHealthyAndNoDetails(string path)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", body);
    }
}
