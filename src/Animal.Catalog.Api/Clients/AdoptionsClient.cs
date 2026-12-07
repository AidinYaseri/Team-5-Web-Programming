using System.Net.Http.Headers;
using System.Net.Http.Json;
using Animal.Contracts;

namespace Animal.Catalog.Api.Clients
{
    public interface IAdoptionsClient
    {
        // True when the pet has at least one Pending adoption application in the Adoptions service.
        Task<bool> HasPendingApplicationAsync(int petId, string accessToken, CancellationToken cancellationToken = default);
    }

    // Typed client for the Adoptions service (D4). The base address is "https+http://adoptions": service discovery
    // resolves it under the AppHost, or from the Services:adoptions configuration when started on its own.
    public sealed class AdoptionsClient(HttpClient httpClient) : IAdoptionsClient
    {
        public const string BaseAddress = "https+http://adoptions";

        // Before deleting a pet (Milestone 4 rule): GET /api/adoptions?status=Pending with the staff member's own token.
        // Only staff can delete pets, and staff tokens have adoptions.review and the staff role, which that endpoint needs.
        public Task<bool> HasPendingApplicationAsync(int petId, string accessToken, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

            return DependencyFailures.CallAsync("Adoptions", async () =>
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, "api/adoptions?status=Pending");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                using var response = await httpClient.SendAsync(request, cancellationToken);

                // 401/403 (the token can't review adoptions) or a server error: the delete fails with 500, nothing changes.
                response.EnsureSuccessStatusCode();
                var pending = await response.Content.ReadFromJsonAsync<List<AdoptionResponse>>(cancellationToken)
                    ?? throw new HttpRequestException("Adoptions returned an empty list.");
                return pending.Any(application => application.PetId == petId);
            }, cancellationToken);
        }
    }
}
