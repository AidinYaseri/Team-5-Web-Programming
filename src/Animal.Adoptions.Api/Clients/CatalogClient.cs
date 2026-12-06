using System.Net;
using System.Net.Http.Json;
using Animal.Contracts;

namespace Animal.Adoptions.Api.Clients
{
    public interface ICatalogClient
    {
        // The pet, or null when Catalog has no pet with that id.
        Task<PetResponse?> GetPetAsync(int petId, CancellationToken cancellationToken = default);
    }

    // Typed client for the Catalog service (D4). The base address is "https+http://catalog": service discovery
    // resolves it under the AppHost, or from the Services:catalog configuration when started on its own.
    // GET /api/pets/{id} is anonymous, so no token is sent.
    public sealed class CatalogClient(HttpClient httpClient) : ICatalogClient
    {
        public const string BaseAddress = "https+http://catalog";

        public Task<PetResponse?> GetPetAsync(int petId, CancellationToken cancellationToken = default) =>
            DependencyFailures.CallAsync("Catalog", async () =>
            {
                using var response = await httpClient.GetAsync($"api/pets/{petId}", cancellationToken);
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return null;
                }

                // Anything else that isn't 2xx is Catalog failing, not "no such pet": 500, nothing saved.
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadFromJsonAsync<PetResponse>(cancellationToken)
                    ?? throw new HttpRequestException("Catalog returned an empty pet.");
            }, cancellationToken);
    }
}
