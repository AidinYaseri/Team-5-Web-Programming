using Animal.Security;
using Animal.Users.Data.Repositories;

namespace Animal.Users.Api.Authorization
{
    // This service owns the Users table, so it resolves the token's sub straight from its repository.
    public sealed class RepositoryUserIdResolver(IUserRepository users) : IUserIdResolver
    {
        public async Task<int?> FindUserIdAsync(string subject, CancellationToken cancellationToken)
        {
            var user = await users.GetByExternalIdAsync(subject, cancellationToken);
            return user?.Id;
        }
    }
}
