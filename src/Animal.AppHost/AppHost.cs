// Milestone 5: one place that starts Keycloak, the databases, the services and the client (decisions D5 to D9).
// Run with `aspire run` from the repository root. Names here must match docs/milestone-5/decisions.md (D5).
var builder = DistributedApplication.CreateBuilder(args);

// Azure Container Apps environment for `aspire publish` / `aspire deploy` (WI-7). Nothing is deployed by publishing.
builder.AddAzureContainerAppEnvironment("aca-env");

// Secrets (D9). Locally they come from this project's user-secrets ("Parameters:<name>"), or the
// dashboard asks for them on first run. `aspire deploy` asks for them and stores them as Container App secrets.
var clientSecret = builder.AddParameter("keycloak-client-secret", secret: true);
var keycloakAdminPassword = builder.AddParameter("keycloak-admin-password", secret: true);
var adopterPassword = builder.AddParameter("test-adopter-password", secret: true);
var staffPassword = builder.AddParameter("test-staff-password", secret: true);

// Keycloak, built from keycloak/Dockerfile with the realm inside (D7). Port 8080 stays fixed because the
// realm's issuer and the client's redirect URIs are tied to it locally.
var keycloak = builder.AddDockerfile("keycloak", "../../keycloak")
    .WithHttpEndpoint(port: 8080, targetPort: 8080, name: "http")
    .WithHttpEndpoint(targetPort: 9000, name: "management")
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", "admin")
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", keycloakAdminPassword)
    .WithEnvironment("KC_HEALTH_ENABLED", "true")
    .WithEnvironment("ANIMAL_CLIENT_SECRET", clientSecret)
    .WithEnvironment("ANIMAL_ADOPTER_PASSWORD", adopterPassword)
    .WithEnvironment("ANIMAL_STAFF_PASSWORD", staffPassword)
    .WithHttpHealthCheck("/health/ready", endpointName: "management");

var authority = ReferenceExpression.Create($"{keycloak.GetEndpoint("http")}/realms/animal");

// SQL Server in a container locally (data kept in a volume), Azure SQL Database when deployed (D8).
var sql = builder.AddAzureSqlServer("sql")
    .RunAsContainer(container => container.WithDataVolume());

// Until the split (WI-3 to WI-5), the current API keeps its single database.
var animalDb = sql.AddDatabase("animaldb");

var api = builder.AddDotnetProject("api", "../Animal.API/Animal.API.csproj")
    .WithReference(animalDb)
    .WaitFor(animalDb)
    .WaitFor(keycloak)
    .WithEnvironment("Authentication__Authority", authority)
    // The SQL container starts empty, so the API applies its migrations when it starts.
    .WithEnvironment("Database__MigrateOnStartup", "true");

// Users (WI-4) owns its profiles and profile pictures in SQLite. The volume is a local Aspire store directory
// when running and an Azure Files share on Azure, so the file survives a restart; the same database setup as
// the API, with its connection string passed by the AppHost instead of a server resource (D8).
var users = builder.AddDotnetProject("users", "../Animal.Users.Api/Animal.Users.Api.csproj")
    .WithVolume("users-data", "/data", "USERS_DATA_DIR")
    .WaitFor(keycloak)
    .WithEnvironment("Authentication__Authority", authority)
    // The volume starts empty, so Users applies its migrations when it starts.
    .WithEnvironment("Database__MigrateOnStartup", "true");

builder.AddDotnetProject("client", "../Animal.Client/Animal.Client.csproj")
    .WithReference(api)
    .WithReference(users)
    .WaitFor(api)
    .WaitFor(users)
    .WaitFor(keycloak)
    // Service discovery resolves "api" to wherever the AppHost started it, instead of a fixed localhost port.
    .WithEnvironment("AnimalApi__BaseUrl", "https+http://api")
    .WithEnvironment("Authentication__Authority", authority)
    .WithEnvironment("Authentication__ClientSecret", clientSecret)
    .WithExternalHttpEndpoints();

builder.Build().Run();
