using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Animal.Contracts;

namespace Animal.Adoptions.Api.Clients
{
    public interface IUsersClient
    {
        // The caller's own profile, or null when they have none yet (or Users refuses the token).
        Task<UserResponse?> GetMeAsync(string accessToken, CancellationToken cancellationToken = default);
    }

    // Typed client for the Users service (D4). The base address is "https+http://users".
    // GET /api/users/me is called with the caller's own access token, forwarded unchanged, so Users decides
    // who "me" is from a token it validates itself. This service never sends a user id of its own.
    public sealed class UsersClient(HttpClient httpClient) : IUsersClient
    {
        public const string BaseAddress = "https+http://users";

        public Task<UserResponse?> GetMeAsync(string accessToken, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

            return DependencyFailures.CallAsync("Users", async () =>
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, "api/users/me");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                using var response = await httpClient.SendAsync(request, cancellationToken);

                // 404: signed in but no profile yet. 401/403: Users doesn't accept this token for /me (for example
                // it lacks users.read). Either way there is no local user, so the policies that need one deny the call.
                if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    return null;
                }

                response.EnsureSuccessStatusCode();
                return await response.Content.ReadFromJsonAsync<UserResponse>(cancellationToken)
                    ?? throw new HttpRequestException("Users returned an empty profile.");
            }, cancellationToken);
        }
    }
}
