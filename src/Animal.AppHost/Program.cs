using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var apiUrls = builder.AddParameter("api-urls", value: "http://localhost:5102");
var apiBaseUrl = builder.AddParameter("api-base-url", value: "http://localhost:5102/");
var keycloakAuthority = builder.AddParameter("keycloak-authority", value: "http://localhost:8080/realms/animal");
var keycloakAudience = builder.AddParameter("keycloak-audience", value: "animal-api");
var keycloakClientId = builder.AddParameter("keycloak-client-id", value: "animal-client");
var clientOrigin = builder.AddParameter("client-origin", value: "http://localhost:5012");

var sqlPassword = builder.AddParameter("sql-password", secret: true);
var sql = builder.AddSqlServer("sql", sqlPassword, port: 1433);
var animalDb = sql.AddDatabase("AnimalDb");

var keycloakAdmin = builder.AddParameter("keycloak-admin", value: "admin");
var keycloakAdminPassword = builder.AddParameter("keycloak-admin-password", secret: true);
var keycloak = builder.AddContainer("keycloak", "quay.io/keycloak/keycloak", "26.0")
    .WithEnvironment("KEYCLOAK_ADMIN", keycloakAdmin)
    .WithEnvironment("KEYCLOAK_ADMIN_PASSWORD", keycloakAdminPassword)
    .WithHttpEndpoint(port: 8080, targetPort: 8080, name: "http")
    .WithArgs("start-dev");

var api = builder.AddDotnetProject("animal-api", "../Animal.API/Animal.API.csproj")
    .WithReference(animalDb)
    .WithEnvironment("ASPNETCORE_URLS", apiUrls)
    .WithEnvironment("Authentication__Authority", keycloakAuthority)
    .WithEnvironment("Authentication__Audience", keycloakAudience)
    .WithEnvironment("Cors__ClientOrigin", clientOrigin)
    .WaitFor(keycloak);

builder.AddDotnetProject("animal-client", "../Animal.Client/Animal.Client.csproj")
    .WithReference(api)
    .WithEnvironment("Authentication__Authority", keycloakAuthority)
    .WithEnvironment("Authentication__ClientId", keycloakClientId)
    .WithEnvironment("AnimalApi__BaseUrl", apiBaseUrl)
    .WaitFor(keycloak);

builder.Build().Run();
