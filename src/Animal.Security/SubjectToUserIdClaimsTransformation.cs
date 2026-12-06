using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace Animal.Security
{
    // Providers send an opaque subject, not our database's integer key. Resolve that subject to a local user id.
    // Each service supplies the lookup (IUserIdResolver): the Users service reads its own table, other services ask
    // the Users service over HTTP (Milestone 5, D4).
    public sealed class SubjectToUserIdClaimsTransformation(IUserIdResolver users) : IClaimsTransformation
    {
        public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
        {
            // Never trust a local database ID supplied by the external identity provider.
            foreach (var identity in principal.Identities)
            {
                foreach (var claim in identity.FindAll(ScopeClaims.LocalUserId).ToList())
                {
                    identity.RemoveClaim(claim);
                }
            }

            var subject = principal.FindFirst(ScopeClaims.Subject)?.Value;
            if (string.IsNullOrWhiteSpace(subject))
            {
                return principal;
            }

            var userId = await users.FindUserIdAsync(subject, CancellationToken.None);
            if (userId is not > 0)
            {
                return principal;
            }

            var subjectIdentity = principal.Identities.FirstOrDefault(candidate => candidate.HasClaim(ScopeClaims.Subject, subject));
            if (subjectIdentity is not null)
            {
                subjectIdentity.AddClaim(new Claim(ScopeClaims.LocalUserId, userId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }

            return principal;
        }
    }
}
