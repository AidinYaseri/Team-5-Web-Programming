using Animal.Catalog.Api.Clients;

namespace Animal.Catalog.IntegrationTests.Api
{
    // Stands in for the Adoptions service (D4), so these tests never call another service.
    public sealed class FakeAdoptionsClient : IAdoptionsClient
    {
        // Pets that have a Pending application in Adoptions.
        public HashSet<int> PendingPetIds { get; set; } = [];

        // When set, the call fails the way DependencyFailures reports it (TimeoutException = 503, anything else = 500).
        public Exception? Failure { get; set; }

        public string? LastAccessToken { get; private set; }

        public Task<bool> HasPendingApplicationAsync(int petId, string accessToken, CancellationToken cancellationToken = default)
        {
            LastAccessToken = accessToken;
            return Failure is null ? Task.FromResult(PendingPetIds.Contains(petId)) : Task.FromException<bool>(Failure);
        }

        public void Reset()
        {
            PendingPetIds = [];
            Failure = null;
            LastAccessToken = null;
        }
    }
}
