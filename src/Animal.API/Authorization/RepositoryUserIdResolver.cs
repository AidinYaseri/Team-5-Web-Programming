using Animal.Data.Repositories;
using Animal.Security;

namespace Animal.API.Authorization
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
