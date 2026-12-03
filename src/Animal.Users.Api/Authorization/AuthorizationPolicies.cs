using Microsoft.AspNetCore.Authorization;

namespace Animal.Users.Api.Authorization
{
    public static class AuthorizationPolicies
    {
        public const string UsersRead = "users.read";
        public const string UsersWrite = "users.write";

        public static readonly string[] All = [UsersRead, UsersWrite];

        public static void Configure(AuthorizationOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);

            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();

            foreach (var scope in All)
            {
                options.AddPolicy(scope, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireAssertion(context => ScopeClaims.HasScope(context.User, scope)));
            }
        }
    }
}
