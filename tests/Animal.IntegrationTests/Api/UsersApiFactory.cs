extern alias UsersApi;

using System.Security.Cryptography;
using Animal.Users.Data.Context;
using Animal.Users.Domain.Entities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Animal.IntegrationTests.Api
{
    public class UsersApiFactory : WebApplicationFactory<UsersApi::Program>
    {
        private readonly SqliteConnection _connection = new("DataSource=:memory:");
        private readonly TestTokenFactory _tokenFactory = new();
        private readonly Action<IServiceCollection>? _configureTestServices;
        private readonly Action<ILoggingBuilder>? _configureLogging;

        public UsersApiFactory()
        {
            _connection.Open();
        }

        internal UsersApiFactory(
            Action<IServiceCollection>? configureTestServices,
            Action<ILoggingBuilder>? configureLogging)
        {
            _configureTestServices = configureTestServices;
            _configureLogging = configureLogging;
            _connection.Open();
        }

        internal UsersApiFactory(Action<IServiceCollection> configureTestServices)
            : this(configureTestServices, null)
        {
        }

        internal UsersApiFactory(Action<ILoggingBuilder> configureLogging)
            : this(null, configureLogging)
        {
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            if (_configureLogging is not null)
            {
                builder.ConfigureLogging(_configureLogging);
            }

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<DbContextOptions<UsersDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<UsersDbContext>>();
                services.AddDbContext<UsersDbContext>(options => options.UseSqlite(_connection));
                services.PostConfigure<JwtBearerOptions>(
                    JwtBearerDefaults.AuthenticationScheme,
                    options =>
                    {
                        var signingKey = _tokenFactory.SigningKey;
                        var configuration = new OpenIdConnectConfiguration
                        {
                            Issuer = TestTokenFactory.Issuer
                        };
                        configuration.SigningKeys.Add(signingKey);

                        options.Authority = TestTokenFactory.Issuer;
                        options.Audience = TestTokenFactory.Audience;
                        options.RequireHttpsMetadata = false;
                        options.ConfigurationManager =
                            new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
                        options.TokenValidationParameters.ValidIssuer = TestTokenFactory.Issuer;
                        options.TokenValidationParameters.ValidAudience = TestTokenFactory.Audience;
                        options.TokenValidationParameters.IssuerSigningKey = signingKey;
                        options.TokenValidationParameters.IssuerSigningKeys = [signingKey];
                    });

                _configureTestServices?.Invoke(services);
            });
        }

        public DeviceSession SignInDevice(string subject, IEnumerable<string> scopes, TimeSpan issuedAgo = default)
        {
            var tokenId = Guid.NewGuid().ToString("N");
            var token = _tokenFactory.CreateToken(subject: subject, scopes: scopes, tokenId: tokenId,
                issuedAt: DateTimeOffset.UtcNow - issuedAgo);
            var client = CreateClient();
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            return new DeviceSession(client, token, tokenId);
        }

        public sealed record DeviceSession(HttpClient Client, string Token, string TokenId) : IDisposable
        {
            public void Dispose() => Client.Dispose();
        }

        public HttpClient CreateAuthenticatedClient(string subject, IEnumerable<string> scopes)
        {
            var client = CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue(
                    "Bearer",
                    _tokenFactory.CreateToken(subject: subject, scopes: scopes));
            return client;
        }

        public string CreateToken(
            string? issuer = null,
            string? audience = null,
            DateTimeOffset? expiresAt = null,
            string? subject = "test-subject",
            IEnumerable<string>? scopes = null,
            string scopeClaimType = "scope",
            RSA? signingKey = null,
            IEnumerable<System.Security.Claims.Claim>? extraClaims = null,
            IEnumerable<string>? roles = null) =>
            _tokenFactory.CreateToken(
                issuer,
                audience,
                expiresAt,
                subject,
                scopes,
                scopeClaimType,
                signingKey,
                extraClaims,
                roles);

        protected override IHost CreateHost(IHostBuilder builder)
        {
            var host = base.CreateHost(builder);

            using var scope = host.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<UsersDbContext>().Database.EnsureCreated();

            return host;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing)
            {
                _tokenFactory.Dispose();
                _connection.Dispose();
            }
        }
    }
}
