using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var sqlPort = int.TryParse(builder.Configuration["Infrastructure:Sql:Port"], out var configuredSqlPort)
    ? configuredSqlPort
    : 1433;
var keycloakPort = int.TryParse(builder.Configuration["Infrastructure:Keycloak:Port"], out var configuredKeycloakPort)
    ? configuredKeycloakPort
    : 8080;

var apiUrls = builder.AddParameter("api-urls", value: "http://localhost:5103");
var apiBaseUrl = builder.AddParameter("api-base-url", value: "http://localhost:5103/");
var usersApiUrls = builder.AddParameter("users-api-urls", value: "http://localhost:5102");
var keycloakAuthority = builder.AddParameter("keycloak-authority", value: $"http://localhost:{keycloakPort}/realms/animal");
var keycloakAudience = builder.AddParameter("keycloak-audience", value: "animal-api");
var keycloakClientId = builder.AddParameter("keycloak-client-id", value: "animal-client");
var clientOrigin = builder.AddParameter("client-origin", value: "http://localhost:5012");

var sqlPassword = builder.AddParameter("sql-password", value: "Your_strong_password123", secret: true);
var sql = builder.AddSqlServer("sql", sqlPassword, port: sqlPort);
var animalDb = sql.AddDatabase("AnimalDb");
var usersDb = sql.AddDatabase("UsersDb");

var keycloakAdmin = builder.AddParameter("keycloak-admin", value: "admin");
var keycloakAdminPassword = builder.AddParameter("keycloak-admin-password", value: "Admin123!", secret: true);
var keycloak = builder.AddContainer("keycloak", "quay.io/keycloak/keycloak", "26.0.7")
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", keycloakAdmin)
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", keycloakAdminPassword)
    .WithHttpEndpoint(port: keycloakPort, targetPort: 8080, name: "http")
    .WithBindMount("../../keycloak/animal-realm.json", "/opt/keycloak/data/import/animal-realm.json", isReadOnly: true)
    .WithArgs("start-dev", "--http-port=8080", "--import-realm");

var api = builder.AddDotnetProject("animal-api", "../Animal.API/Animal.API.csproj")
    .WithReference(animalDb)
    .WithEnvironment("ASPNETCORE_URLS", apiUrls)
    .WithEnvironment("Authentication__Authority", keycloakAuthority)
    .WithEnvironment("Authentication__Audience", keycloakAudience)
    .WithEnvironment("Cors__ClientOrigin", clientOrigin)
    .WaitFor(keycloak);

var usersApi = builder.AddDotnetProject("animal-users-api", "../Animal.Users.Api/Animal.Users.Api.csproj")
    .WithReference(usersDb)
    .WithEnvironment("ASPNETCORE_URLS", usersApiUrls)
    .WithEnvironment("Authentication__Authority", keycloakAuthority)
    .WithEnvironment("Authentication__Audience", keycloakAudience)
    .WaitFor(keycloak);

builder.AddDotnetProject("animal-client", "../Animal.Client/Animal.Client.csproj")
    .WithReference(api)
    .WithEnvironment("Authentication__Authority", keycloakAuthority)
    .WithEnvironment("Authentication__ClientId", keycloakClientId)
    .WithEnvironment("AnimalApi__BaseUrl", apiBaseUrl)
    .WaitFor(keycloak);

builder.Build().Run();
