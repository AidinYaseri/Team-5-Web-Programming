using Animal.Adoptions.Api.Clients;
using Animal.Security;
using Microsoft.Net.Http.Headers;

namespace Animal.Adoptions.Api.Authorization
{
    // Replaces the claims transformation's lookup in the Users table: this service doesn't own users (D1, D3),
    // so it asks the Users service who the caller is, with the caller's own token (D4).
    // Scoped: the answer is kept for the rest of the request, because authentication can run more than once per request.
    public sealed class UsersServiceUserIdResolver(IUsersClient users, IHttpContextAccessor httpContextAccessor) : IUserIdResolver
    {
        private const string BearerPrefix = "Bearer ";

        private string? _resolvedSubject;
        private int? _resolvedUserId;

        public async Task<int?> FindUserIdAsync(string subject, CancellationToken cancellationToken)
        {
            if (_resolvedSubject == subject)
            {
                return _resolvedUserId;
            }

            var accessToken = ReadAccessToken();
            if (accessToken is null)
            {
                return null;
            }

            var cancel = httpContextAccessor.HttpContext?.RequestAborted ?? cancellationToken;
            var profile = await users.GetMeAsync(accessToken, cancel);

            _resolvedSubject = subject;
            _resolvedUserId = profile?.Id;
            return _resolvedUserId;
        }

        // The token this request was authenticated with. JWT bearer only accepts it from the Authorization header.
        private string? ReadAccessToken()
        {
            var header = httpContextAccessor.HttpContext?.Request.Headers[HeaderNames.Authorization].ToString();
            if (string.IsNullOrEmpty(header) || !header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var token = header[BearerPrefix.Length..].Trim();
            return token.Length == 0 ? null : token;
        }
    }
}
