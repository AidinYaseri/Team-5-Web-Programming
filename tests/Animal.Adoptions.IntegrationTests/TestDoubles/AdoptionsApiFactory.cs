using Animal.Adoptions.Data.Context;
using Animal.Adoptions.Domain.Entities;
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
using Microsoft.Extensions.Http.Resilience;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Animal.Adoptions.IntegrationTests.TestDoubles
{
    // Runs the Adoptions service's real Program.cs with three swaps: SQLite in memory instead of SQL Server,
    // a local signing key instead of Keycloak, and FakeServicesHandler instead of the Catalog and Users services.
    // Service discovery, the resilience handler, the typed clients and the claims transformation are all real.
    public sealed class AdoptionsApiFactory : WebApplicationFactory<Program>
    {
        // Kept open for the factory's lifetime: an in-memory SQLite database disappears when its last connection closes.
        private readonly SqliteConnection _connection = new("DataSource=:memory:");
        private readonly TestTokenFactory _tokenFactory = new();
        private readonly Action<IServiceCollection>? _configureTestServices;

        public AdoptionsApiFactory()
        {
            _connection.Open();
        }

        // For a test that needs to swap one more service, for example a fixed TimeProvider.
        internal AdoptionsApiFactory(Action<IServiceCollection> configureTestServices) : this()
        {
            _configureTestServices = configureTestServices;
        }

        public FakeServicesHandler OtherServices { get; } = new();

        // Staff operations (adoptions.review) need this role as well as the scope.
        public static readonly string[] StaffRoles = ["staff"];

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // Where service discovery sends "https+http://catalog" and "https+http://users" (D4).
            builder.UseSetting("Services:catalog:http:0", $"http://{FakeServicesHandler.CatalogHost}");
            builder.UseSetting("Services:users:http:0", $"http://{FakeServicesHandler.UsersHost}");
            builder.UseSetting("ConnectionStrings:adoptionsdb", "DataSource=:memory:");

            builder.ConfigureTestServices(services =>
            {
                // Both are needed: EF Core 9+ keeps the UseSqlServer call in IDbContextOptionsConfiguration.
                services.RemoveAll<DbContextOptions<AdoptionsDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AdoptionsDbContext>>();
                services.AddDbContext<AdoptionsDbContext>(options => options.UseSqlite(_connection));

                // Every outgoing call ends at the fake services instead of the network.
                services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() => OtherServices));
                // Keep the real retries (GET only), but without waiting between them, so failure tests stay fast.
                services.ConfigureAll<HttpStandardResilienceOptions>(options => options.Retry.Delay = TimeSpan.Zero);

                services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    var signingKey = _tokenFactory.SigningKey;
                    var configuration = new OpenIdConnectConfiguration { Issuer = TestTokenFactory.Issuer };
                    configuration.SigningKeys.Add(signingKey);

                    options.Authority = TestTokenFactory.Issuer;
                    options.Audience = TestTokenFactory.Audience;
                    options.RequireHttpsMetadata = false;
                    options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
                    options.TokenValidationParameters.ValidIssuer = TestTokenFactory.Issuer;
                    options.TokenValidationParameters.ValidAudience = TestTokenFactory.Audience;
                    options.TokenValidationParameters.IssuerSigningKey = signingKey;
                    options.TokenValidationParameters.IssuerSigningKeys = [signingKey];
                });

                _configureTestServices?.Invoke(services);
            });
        }

        // Builds the schema once the host exists.
        protected override IHost CreateHost(IHostBuilder builder)
        {
            var host = base.CreateHost(builder);

            using var scope = host.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<AdoptionsDbContext>().Database.EnsureCreated();

            return host;
        }

        // Empties this service's tables and the fake services, then adds the given rows.
        public void Reset(IEnumerable<Notification>? notifications = null, IEnumerable<Appointment>? appointments = null)
        {
            OtherServices.Reset();

            using var scope = Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AdoptionsDbContext>();

            context.Notifications.RemoveRange(context.Notifications);
            context.Appointments.RemoveRange(context.Appointments);
            context.AdoptionApplications.RemoveRange(context.AdoptionApplications);
            context.SaveChanges();

            context.Notifications.AddRange(notifications ?? []);
            context.Appointments.AddRange(appointments ?? []);
            context.SaveChanges();
        }

        // Reads this service's database directly, to check what was (or wasn't) saved.
        public T Query<T>(Func<AdoptionsDbContext, T> query)
        {
            using var scope = Services.CreateScope();
            return query(scope.ServiceProvider.GetRequiredService<AdoptionsDbContext>());
        }

        public string CreateToken(string? subject, IEnumerable<string> scopes, IEnumerable<string>? roles = null,
            IEnumerable<System.Security.Claims.Claim>? extraClaims = null) =>
            _tokenFactory.CreateToken(subject: subject, scopes: scopes, roles: roles, extraClaims: extraClaims);

        public HttpClient CreateAuthenticatedClient(string subject, IEnumerable<string> scopes, IEnumerable<string>? roles = null)
        {
            var client = CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", CreateToken(subject, scopes, roles));
            return client;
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
