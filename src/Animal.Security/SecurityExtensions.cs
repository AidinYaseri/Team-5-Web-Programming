using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace Animal.Security
{
    public static class SecurityExtensions
    {
        // Resource server setup used by every service: validate the provider's access tokens (signature, issuer,
        // audience, lifetime), the scope policies with deny by default, and the current user from token claims.
        // Moved unchanged from the Milestone 4 API, so all three services enforce exactly the same rules.
        public static TBuilder AddAnimalSecurity<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
        {
            ArgumentNullException.ThrowIfNull(builder);
            var configuration = builder.Configuration;
            var isDevelopment = builder.Environment.IsDevelopment();

            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = configuration["Authentication:Authority"]
                        ?? throw new InvalidOperationException("Authentication authority is missing.");
                    options.Audience = configuration["Authentication:Audience"]
                        ?? throw new InvalidOperationException("Authentication audience is missing.");
                    // A local provider such as Keycloak may run on plain http in Development only.
                    options.RequireHttpsMetadata = !isDevelopment;
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters.ValidateIssuerSigningKey = true;
                    options.TokenValidationParameters.ValidateIssuer = true;
                    options.TokenValidationParameters.ValidateAudience = true;
                    options.TokenValidationParameters.ValidateLifetime = true;
                    // The default allows tokens up to 5 minutes past their expiry; keep only a small margin for clock drift.
                    options.TokenValidationParameters.ClockSkew = TimeSpan.FromSeconds(30);
                    // Keycloak signs access tokens with RS256. Refuse every other algorithm, including "none".
                    options.TokenValidationParameters.ValidAlgorithms = [SecurityAlgorithms.RsaSha256];
                });

            builder.Services.AddAuthorization(AuthorizationPolicies.Configure);
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

            return builder;
        }

        // Adds the local user id claim for the token's sub, using the service's own lookup (D4).
        // Services whose policies never need a local user (for example Catalog) don't call this.
        public static IServiceCollection AddUserIdResolver<TResolver>(this IServiceCollection services)
            where TResolver : class, IUserIdResolver
        {
            ArgumentNullException.ThrowIfNull(services);
            services.AddScoped<IUserIdResolver, TResolver>();
            services.AddTransient<IClaimsTransformation, SubjectToUserIdClaimsTransformation>();
            return services;
        }
    }
}
