using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Animal.Contracts;

namespace Animal.Adoptions.Api.Clients
{
    public interface ICatalogClient
    {
        // The pet, or null when Catalog has no pet with that id.
        Task<PetResponse?> GetPetAsync(int petId, CancellationToken cancellationToken = default);

        // Sets the pet's IsAvailable to false in Catalog, keeping every other field as given.
        // Returns false when Catalog has no pet with that id.
        Task<bool> MarkUnavailableAsync(PetResponse pet, string accessToken, CancellationToken cancellationToken = default);
    }

    // Typed client for the Catalog service (D4). The base address is "https+http://catalog": service discovery
    // resolves it under the AppHost, or from the Services:catalog configuration when started on its own.
    public sealed class CatalogClient(HttpClient httpClient) : ICatalogClient
    {
        public const string BaseAddress = "https+http://catalog";

        // GET /api/pets/{id} is anonymous, so no token is sent.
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

        // On approval (decision in D4): PUT /api/pets/{id} with the pet's current fields and IsAvailable = false, using the
        // approving staff member's own token (staff have pets.write and the staff role). PUT replaces every field, so the
        // other fields are sent back exactly as Catalog returned them. Not retried: PUT is an unsafe method (AddServiceDefaults).
        public Task<bool> MarkUnavailableAsync(PetResponse pet, string accessToken, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(pet);
            ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

            return DependencyFailures.CallAsync("Catalog", async () =>
            {
                using var request = new HttpRequestMessage(HttpMethod.Put, $"api/pets/{pet.Id}")
                {
                    Content = JsonContent.Create(new UpdatePetRequest
                    {
                        Name = pet.Name,
                        Species = pet.Species,
                        Breed = pet.Breed,
                        Age = pet.Age,
                        IsAvailable = false,
                        ShelterId = pet.ShelterId
                    })
                };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                using var response = await httpClient.SendAsync(request, cancellationToken);
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return false;
                }

                // 401/403 (the token can't edit pets) or a server error: the approval fails with 500 and nothing is saved.
                response.EnsureSuccessStatusCode();
                return true;
            }, cancellationToken);
        }
    }
}
