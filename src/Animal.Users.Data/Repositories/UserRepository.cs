using Animal.Users.Data.Context;
using Animal.Users.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Animal.Users.Data.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly UsersDbContext _context;

        public UserRepository(UsersDbContext context)
        {
            _context = context;
        }

        public Task<User?> GetByExternalIdAsync(string externalId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(externalId);

            return _context.Users.FirstOrDefaultAsync(user => user.ExternalId == externalId, cancellationToken);
        }

        public Task<bool> EmailInUseAsync(string normalizedEmail, int? exceptUserId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(normalizedEmail);

            var query = _context.Users
                .AsNoTracking()
                .Where(user => user.Email == normalizedEmail);

            if (exceptUserId.HasValue)
            {
                query = query.Where(user => user.Id != exceptUserId.Value);
            }

            return query.AnyAsync(cancellationToken);
        }

        public void Add(User user)
        {
            ArgumentNullException.ThrowIfNull(user);
            _context.Users.Add(user);
        }
    }
}
