// Milestone 5: one place that starts Keycloak, the databases, the services and the client (decisions D5 to D11).
// Run locally with `aspire run`, deploy with `aspire deploy` (docs/milestone-5/deployment.md).
// Names here must match docs/milestone-5/decisions.md (D5).
using Azure.Provisioning.AppContainers;

var builder = DistributedApplication.CreateBuilder(args);
var isPublish = builder.ExecutionContext.IsPublishMode;

// Azure Container Apps environment for `aspire deploy` (D11). Aspire also creates the container registry.
var aca = builder.AddAzureContainerAppEnvironment("aca-env")
    // No Aspire dashboard on Azure: Azure for Students creates an "express" environment, which can't host it.
    // Logs and health are in the Container Apps log instead.
    .WithDashboard(false);
// The environment's generated domain (for example "nicefield-1234.canadacentral.azurecontainerapps.io"),
// known only once Azure has created the environment.
var acaDomain = aca.GetOutput("AZURE_CONTAINER_APPS_ENVIRONMENT_DEFAULT_DOMAIN");

// Secrets (D9). Locally they come from this project's user-secrets ("Parameters:<name>"), or the
// dashboard asks for them on first run. `aspire deploy` asks for them and stores them as Container App secrets.
var clientSecret = builder.AddParameter("keycloak-client-secret", secret: true);
var keycloakAdminPassword = builder.AddParameter("keycloak-admin-password", secret: true);
var adopterPassword = builder.AddParameter("test-adopter-password", secret: true);
var staffPassword = builder.AddParameter("test-staff-password", secret: true);

// Keycloak, built from keycloak/Dockerfile with the realm inside (D7). Port 8080 stays fixed locally because
// the realm's issuer and the client's redirect URIs are tied to it. It is public on Azure (D10): the browser
// must reach the sign-in page.
var keycloak = builder.AddDockerfile("keycloak", "../../keycloak")
    .WithHttpEndpoint(port: 8080, targetPort: 8080, name: "http")
    .WithExternalHttpEndpoints()
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", "admin")
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", keycloakAdminPassword)
    .WithEnvironment("KC_HEALTH_ENABLED", "true")
    .WithEnvironment("ANIMAL_CLIENT_SECRET", clientSecret)
    .WithEnvironment("ANIMAL_ADOPTER_PASSWORD", adopterPassword)
    .WithEnvironment("ANIMAL_STAFF_PASSWORD", staffPassword);

// Public addresses. On Azure, Container Apps names each app after its resource, so the public URL is
// https://<resource>.<environment domain>. Locally they are the AppHost's own endpoints.
var keycloakUrl = isPublish
    ? ReferenceExpression.Create($"https://keycloak.{acaDomain}")
    : ReferenceExpression.Create($"{keycloak.GetEndpoint("http")}");
var clientUrl = isPublish
    ? ReferenceExpression.Create($"https://client.{acaDomain}")
    : ReferenceExpression.Create($"http://localhost:5012");
var authority = ReferenceExpression.Create($"{keycloakUrl}/realms/animal");

// Added to the realm's redirect URIs on import, so sign-in can return to the client.
keycloak.WithEnvironment("ANIMAL_CLIENT_URL", clientUrl);

if (isPublish)
{
    keycloak
        // Every token must name the public HTTPS address as its issuer, whichever address Keycloak is called on.
        .WithEnvironment("KC_HOSTNAME", keycloakUrl)
        // The Container Apps ingress ends HTTPS and forwards plain HTTP with X-Forwarded-* headers.
        .WithEnvironment("KC_PROXY_HEADERS", "xforwarded")
        // Dev mode keeps the realm in memory: exactly one replica, never scaled to zero. Keycloak is a Java
        // server that needs more memory than the 0.5 CPU / 1 GiB default.
        .PublishAsAzureContainerApp((_, app) =>
        {
            OneReplica(app);
            var container = app.Template.Containers[0].Value!;
            container.Resources = new AppContainerResources { Cpu = 1.0, Memory = "2Gi" };
            // Keycloak takes up to a minute or two to start. Without this, Container Apps' default checks can
            // restart it before it is ready, over and over. This gives it up to 5 minutes.
            container.Probes.Add(new ContainerAppProbe
            {
                ProbeType = ContainerAppProbeType.Startup,
                TcpSocket = new ContainerAppTcpSocketRequestInfo { Port = 8080 },
                InitialDelaySeconds = 10,
                PeriodSeconds = 10,
                FailureThreshold = 30,
            });
        });
}
else
{
    // Locally, the dashboard waits for Keycloak's own readiness check (management port 9000).
    keycloak
        .WithHttpEndpoint(targetPort: 9000, name: "management")
        .WithHttpHealthCheck("/health/ready", endpointName: "management");
}

// Only the client calls it, from its server. Locally it is internal to the AppHost; on Azure it is public (see below).
var api = builder.AddDotnetProject("api", "../Animal.API/Animal.API.csproj")
    .WaitFor(keycloak)
    .WithEnvironment("Authentication__Authority", authority)
    // The audience the realm puts in access tokens. appsettings.json only has a placeholder, so without this
    // every call on Azure (Production) would be refused with 401.
    .WithEnvironment("Authentication__Audience", "animal-api");

// Locally: one SQL Server container, with one database per service (D3, D8). On Azure each service uses SQLite instead.
var sql = isPublish ? null : builder.AddSqlServer("sql").WithDataVolume();

if (isPublish)
{
    // On Azure: a SQLite file inside the API container (D8, changed). Our Azure for Students subscription
    // refuses to create Azure SQL ("ProvisioningDisabled" in canadacentral, westus and northcentralus), and the
    // express environment can't run a SQL Server container (no TCP ingress). The API builds the schema and the
    // seed data on start. The file is lost when the container restarts, so the API runs exactly one replica.
    // Public on Azure (D10, changed): the express environment's proxy has no valid certificate for the internal
    // address (api.internal.<domain>), so the client couldn't connect over HTTPS, and plain HTTP isn't allowed.
    // Safe because every endpoint needs a valid token and scope (deny by default) except reading pets and
    // shelters, which are public pages anyway.
    api
        .WithExternalHttpEndpoints()
        .WithEnvironment("Database__Provider", "Sqlite")
        .WithEnvironment("ConnectionStrings__AnimalDb", "Data Source=/tmp/animal.db")
        .PublishAsAzureContainerApp((_, app) =>
        {
            OneReplica(app);
            NoDotnetRuntimeSettings(app);
        });
}
else
{
    // Locally: SQL Server in a container, data kept in a volume. The database starts empty, so the API applies
    // its migrations when it starts. Until the split (WI-3 to WI-5), the current API keeps its single database.
    var animalDb = sql!.AddDatabase("animaldb");
    api
        .WithReference(animalDb)
        .WaitFor(animalDb)
        .WithEnvironment("Database__MigrateOnStartup", "true");
}

// Catalog (WI-3, #76): pets and shelters, with its own database (D1, D3). Reads are public; staff change them.
// Before deleting a pet it asks Adoptions whether the pet has a pending application (D4); that address is set
// below, once "adoptions" exists.
var catalog = builder.AddDotnetProject("catalog", "../Animal.Catalog.Api/Animal.Catalog.Api.csproj")
    .WaitFor(keycloak)
    .WithEnvironment("Authentication__Authority", authority)
    .WithEnvironment("Authentication__Audience", "animal-api");

if (isPublish)
{
    // Same as the other services on Azure (D8 and D10, changed): SQLite inside the container (schema and seed data
    // created at start), one replica, public HTTPS.
    catalog
        .WithExternalHttpEndpoints()
        .WithEnvironment("Database__Provider", "Sqlite")
        .WithEnvironment("ConnectionStrings__catalogdb", "Data Source=/tmp/catalog.db")
        .PublishAsAzureContainerApp((_, app) =>
        {
            OneReplica(app);
            NoDotnetRuntimeSettings(app);
        });
}
else
{
    var catalogDb = sql!.AddDatabase("catalogdb");
    catalog
        .WithReference(catalogDb)
        .WaitFor(catalogDb)
        .WithEnvironment("Database__MigrateOnStartup", "true");
}

// Users (WI-4, #77): profiles and profile pictures, in SQLite (D8). Locally the file is on the users-data volume,
// so profiles survive a restart. On Azure the express environment can't mount Azure Files, so the file is in /tmp
// like the API's and resets when the container restarts (deployment.md, Known limitations).
var users = builder.AddDotnetProject("users", "../Animal.Users.Api/Animal.Users.Api.csproj")
    .WaitFor(keycloak)
    .WithEnvironment("Authentication__Authority", authority)
    .WithEnvironment("Authentication__Audience", "animal-api")
    // The database starts empty, so Users applies its (SQLite) migrations when it starts.
    .WithEnvironment("Database__MigrateOnStartup", "true");

if (isPublish)
{
    // Public on Azure for the same reason as the API (D10).
    users
        .WithExternalHttpEndpoints()
        .WithEnvironment("ConnectionStrings__UsersDb", "Data Source=/tmp/users.db")
        .PublishAsAzureContainerApp((_, app) =>
        {
            OneReplica(app);
            NoDotnetRuntimeSettings(app);
        });
}
else
{
    users.WithVolume("users-data", "/data", "USERS_DATA_DIR");
}

// Adoptions service (WI-5): applications, appointments and notifications, with its own database (D1, D3).
// It reaches Catalog and Users by their service discovery names, "catalog" and "users" (D4).
var adoptions = builder.AddDotnetProject("adoptions", "../Animal.Adoptions.Api/Animal.Adoptions.Api.csproj")
    .WaitFor(keycloak)
    .WaitFor(users)
    .WithEnvironment("Authentication__Authority", authority)
    .WithEnvironment("Authentication__Audience", "animal-api")
    .WaitFor(catalog);

if (isPublish)
{
    // Same as the API on Azure (D8 and D10, changed): SQLite inside the container, one replica, public HTTPS.
    // Internal addresses don't work in the express environment (D10), so the services' public addresses are used.
    adoptions
        .WithExternalHttpEndpoints()
        .WithEnvironment("Database__Provider", "Sqlite")
        .WithEnvironment("ConnectionStrings__adoptionsdb", "Data Source=/tmp/adoptions.db")
        .WithEnvironment("services__catalog__https__0", ReferenceExpression.Create($"https://catalog.{acaDomain}"))
        .WithEnvironment("services__users__https__0", ReferenceExpression.Create($"https://users.{acaDomain}"))
        .PublishAsAzureContainerApp((_, app) =>
        {
            OneReplica(app);
            NoDotnetRuntimeSettings(app);
        });
}
else
{
    var adoptionsDb = sql!.AddDatabase("adoptionsdb");
    adoptions
        .WithReference(adoptionsDb)
        .WaitFor(adoptionsDb)
        .WithReference(users)
        .WithReference(catalog)
        .WithEnvironment("Database__MigrateOnStartup", "true");
}

// Catalog's address for Adoptions. Not WithReference: Adoptions already references Catalog, so the address is set
// directly in the same form service discovery reads ("services__adoptions__...").
if (isPublish)
{
    catalog.WithEnvironment("services__adoptions__https__0", ReferenceExpression.Create($"https://adoptions.{acaDomain}"));
}
else
{
    catalog.WithEnvironment("services__adoptions__http__0", adoptions.GetEndpoint("http"));
}

// The Blazor client (WI-6). Its typed API clients call "catalog", "users" and "adoptions" by service discovery name;
// tokens stay in its server-side session (Milestone 4, D4). Public, so the browser can reach it (D10).
var client = builder.AddDotnetProject("client", "../Animal.Client/Animal.Client.csproj")
    .WaitFor(keycloak)
    .WaitFor(users)
    .WaitFor(adoptions)
    .WaitFor(catalog)
    .WithEnvironment("Authentication__Authority", authority)
    // Only appsettings.Development.json has it, so without this sign-in is turned off on Azure (Production).
    .WithEnvironment("Authentication__ClientId", "animal-client")
    .WithEnvironment("Authentication__ClientSecret", clientSecret)
    .WithExternalHttpEndpoints();

if (isPublish)
{
    client
        // On Azure the services are reached at their public HTTPS addresses (D10, changed): the express
        // environment can't serve internal HTTPS, so WithReference's internal addresses wouldn't work.
        .WithEnvironment("services__catalog__https__0", ReferenceExpression.Create($"https://catalog.{acaDomain}"))
        .WithEnvironment("services__users__https__0", ReferenceExpression.Create($"https://users.{acaDomain}"))
        .WithEnvironment("services__adoptions__https__0", ReferenceExpression.Create($"https://adoptions.{acaDomain}"))
        // Behind the ingress, use the original https scheme and host when building the sign-in redirect URL.
        .WithEnvironment("ASPNETCORE_FORWARDEDHEADERS_ENABLED", "true")
        // Sign-in sessions live in this process's memory (Milestone 4, D5): one replica, never scaled to zero.
        .PublishAsAzureContainerApp((_, app) =>
        {
            OneReplica(app);
            NoDotnetRuntimeSettings(app);
        });
}
else
{
    client
        .WithReference(users)
        .WithReference(adoptions)
        .WithReference(catalog);
}

builder.Build().Run();

static void OneReplica(ContainerApp app)
{
    app.Template.Scale.MinReplicas = 1;
    app.Template.Scale.MaxReplicas = 1;
}

// Aspire turns on Container Apps' ".NET runtime" option (shared data protection keys) for .NET projects, but
// the express environment Azure for Students gets refuses it (ExpressDotnetRuntimeNotSupported). With one
// client replica the keys don't need sharing; a restart only signs people out, like the in-memory sessions.
static void NoDotnetRuntimeSettings(ContainerApp app)
{
    // Aspire adds it as an extra property on the configuration (runtime.dotnet.autoConfigureDataProtection).
    app.Configuration.ProvisionableProperties.Remove("AutoConfigureDataProtection");
}
