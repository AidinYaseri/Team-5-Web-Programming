using System.Net;

namespace Animal.IntegrationTests.Api;

// WI-4: the Users service uses the shared Aspire health endpoints. Azure Container Apps and the
// post-deployment smoke check call them without a token, so they must work anonymously and reveal nothing.
public class UsersHealthEndpointTests : IClassFixture<UsersApiFactory>
{
    private readonly UsersApiFactory _factory;

    public UsersHealthEndpointTests(UsersApiFactory factory)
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
