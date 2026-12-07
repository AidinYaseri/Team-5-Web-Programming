using Animal.Adoptions.Api.Clients;
using Animal.Security;

namespace Animal.Adoptions.Api.Authorization
{
    // Replaces the claims transformation's lookup in the Users table: this service doesn't own users (D1, D3),
    // so it asks the Users service who the caller is, with the caller's own token (D4).
    // Scoped: the answer is kept for the rest of the request, because authentication can run more than once per request.
    public sealed class UsersServiceUserIdResolver(
        IUsersClient users,
        ICallerAccessToken callerToken,
        IHttpContextAccessor httpContextAccessor) : IUserIdResolver
    {
        private string? _resolvedSubject;
        private int? _resolvedUserId;

        public async Task<int?> FindUserIdAsync(string subject, CancellationToken cancellationToken)
        {
            if (_resolvedSubject == subject)
            {
                return _resolvedUserId;
            }

            var accessToken = callerToken.Value;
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
    }
}
