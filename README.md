# Animal Adoption

Team 5 · Web Programming III

Animal Adoption is a .NET 10 web application split into three ASP.NET Core services (Catalog, Users, Adoptions) and a Blazor Server client, run together by .NET Aspire and deployed to Azure Container Apps. Sign-in goes through Keycloak. The client only talks to the services over HTTP and never references their data or domain projects.

## Projects

```text
src/Animal.Catalog.Domain|Data|Api/     Pets and shelters (port 5101)
src/Animal.Users.Domain|Data|Api/       Profiles and profile pictures (port 5102)
src/Animal.Adoptions.Domain|Data|Api/   Adoption applications, visits and notifications (port 5103)
src/Animal.Client/                      Blazor Server UI, OIDC sign-in, typed HTTP clients (port 5012)
src/Animal.Contracts/                   Request and response DTOs shared by the services and their tests
src/Animal.Security/                    JWT validation, scope policies, staff role, ICurrentUser
src/Animal.ServiceDefaults/             Aspire health checks, telemetry, resilience, service discovery
src/Animal.AppHost/                     Aspire composition, local and Azure
keycloak/                               Keycloak image with the animal realm baked in
tests/                                  One unit and one integration test project per service, plus shared ones
docs/milestone-5/                       Decisions, deployment guide, evidence
```

Inside each service the Milestone 3 layering holds: Domain references nothing, Data references Domain, Api references its own Domain and Data plus the shared projects. A service never references another service's projects or database. `LayerDependencyTests` checks all of this in CI. Decisions and names: [docs/milestone-5/decisions.md](docs/milestone-5/decisions.md).

## Architecture

```mermaid
flowchart LR
    Browser[Browser]
    Client[client<br/>Blazor Server]
    Keycloak[keycloak<br/>OIDC identity provider]
    Catalog[catalog<br/>pets, shelters]
    Users[users<br/>profiles, pictures]
    Adoptions[adoptions<br/>applications, visits, notifications]
    CatalogDb[(catalogdb)]
    UsersDb[(users db)]
    AdoptionsDb[(adoptionsdb)]

    Browser <-->|UI + session-key cookie| Client
    Client <-->|authorization code + PKCE| Keycloak
    Client -->|bearer token| Catalog
    Client -->|bearer token| Users
    Client -->|bearer token| Adoptions
    Adoptions -->|pet lookup, mark adopted| Catalog
    Adoptions -->|who is me| Users
    Catalog -->|pending applications before a delete| Adoptions
    Catalog --> CatalogDb
    Users --> UsersDb
    Adoptions --> AdoptionsDb
```

Full diagrams (Mermaid source and PNG): [service diagram](docs/diagrams/service-diagram.mmd) with Azure Container Apps, the registry and the AppHost, [database diagram](docs/diagrams/database-diagram.mmd) with one database per service, and [services class diagram](docs/diagrams/services-class-diagram.mmd). To re-render a PNG after changing a `.mmd` file, paste it into https://mermaid.live and export PNG.

Each service owns its own database (D3). Calls between services forward the caller's own access token (D4), and every service validates the token itself (signature, issuer, audience, lifetime) and checks a scope per operation, plus the `staff` role for staff operations. The session and the access token stay on the client's server; the browser only gets an `HttpOnly` cookie holding a session key. Details: [auth.md](docs/milestone-3/auth.md) and [decisions.md](docs/milestone-5/decisions.md) (D4).

## Run with Aspire

The AppHost starts everything with one command: Keycloak, a SQL Server container (one database per service), the three services and the client. The services find each other by name (`catalog`, `users`, `adoptions`).

Prerequisites, once per machine: the .NET 10 SDK, **Docker Desktop running**, and the Aspire CLI:

```powershell
dotnet tool install --global Aspire.Cli --version 17.0.0
```

Choose the secret values once. They stay in your user profile, never in the repository, and Keycloak gets the same values when it imports the realm. This generates random ones:

```powershell
function New-Secret($n) { -join ((48..57)+(65..90)+(97..122) | Get-Random -Count $n | ForEach-Object {[char]$_}) }
dotnet user-secrets set "Parameters:keycloak-client-secret" (New-Secret 40) --project src/Animal.AppHost
dotnet user-secrets set "Parameters:keycloak-admin-password" (New-Secret 20) --project src/Animal.AppHost
dotnet user-secrets set "Parameters:test-adopter-password" (New-Secret 16) --project src/Animal.AppHost
dotnet user-secrets set "Parameters:test-staff-password" (New-Secret 16) --project src/Animal.AppHost
```

See them with `dotnet user-secrets list --project src/Animal.AppHost`. Then, from the repository root:

```powershell
aspire run
```

Open the dashboard link it prints. When every resource is **Running** and healthy, open the `client` endpoint and sign in as `adopter1` or `staff1`. Each service applies its migrations on startup and has `/health` and `/alive`.

## Run one service on its own

Each service also starts on its own with `dotnet run`, on its D5 port, using the settings in its `appsettings.Development.json`:

```powershell
dotnet run --project src/Animal.Catalog.Api      # http://localhost:5101
dotnet run --project src/Animal.Users.Api        # http://localhost:5102
dotnet run --project src/Animal.Adoptions.Api    # http://localhost:5103
dotnet run --project src/Animal.Client           # http://localhost:5012
```

Started this way, Catalog and Adoptions need **SQL Server Express LocalDB** (`sqllocaldb info` to check), Users uses a local SQLite file, and sign-in needs Keycloak from Docker Compose ([identity-provider-setup.md](docs/milestone-4/identity-provider-setup.md)). The services find each other through the `Services` section of their `appsettings.Development.json`. `aspire run` is the easier way to run the whole thing.

## Deploy to Azure

`aspire deploy --clear-cache` deploys the same AppHost to Azure Container Apps in `rg-team5-animal` (Canada Central). The full steps, the problems we hit with Azure for Students and their fixes, the evidence script and the teardown are in [docs/milestone-5/deployment.md](docs/milestone-5/deployment.md).

## Tear down

After the demo, delete the resource group. This removes every Azure resource the deployment created:

```powershell
az group delete --name rg-team5-animal --yes --no-wait
```

`az group exists --name rg-team5-animal` prints `false` once the deletion has finished.

## Data and tests

Each service has its own `DbContext` and migrations in its Data project (`src/Animal.<Service>.Data/Migrations`). On Azure the services use SQLite instead, because our subscription can't create Azure SQL (D8).

Run the whole test suite with:

```powershell
dotnet test Team-5-Web-Programming.slnx
```

The tests need no Keycloak, Docker or database server: they sign their own test tokens and use in-memory SQLite, and calls to other services are faked. CI runs them, plus a migration check for every service, on every push to the milestone branch and every pull request.

| Project | What it covers |
|---|---|
| `tests/Animal.Catalog.UnitTests` | Pet and shelter rules, the pet service with fakes |
| `tests/Animal.Catalog.IntegrationTests` | Catalog endpoints, authentication and authorization, repositories, the Adoptions check on delete, client contract tests for pets and shelters |
| `tests/Animal.Adoptions.UnitTests` | Adoption, visit and notification rules, the adoption service |
| `tests/Animal.Adoptions.IntegrationTests` | Adoptions endpoints, failures of Catalog and Users, provider and client contract tests |
| `tests/Animal.UnitTests` | User and picture rules, the user service, scope policies, client API classes and token handling, layer rules |
| `tests/Animal.IntegrationTests` | Users endpoints and picture rules, the cross-device journey, the client host and sign-out, client failure handling |

Tests that moved or were removed when the API was split: [test-moves.md](docs/milestone-5/test-moves.md).

## Security documents

- [docs/milestone-4/decisions.md](docs/milestone-4/decisions.md): security decisions (identity provider, tokens, picture rules, storage, secrets)
- [docs/milestone-4/threat-model.md](docs/milestone-4/threat-model.md): threats, mitigations and the tests that prove them
- [docs/milestone-4/secrets-and-config.md](docs/milestone-4/secrets-and-config.md): which settings are secret and where they live
- [docs/milestone-3/auth.md](docs/milestone-3/auth.md): scope and role required by every endpoint

## Team conventions

- Work from an issue and branch, then submit a pull request into the milestone branch for peer review.
- Keep `bin/`, `obj/`, `.vs/`, and `*.user` files out of commits.
- Keep Mermaid sources, README diagrams, and rendered images in sync when the architecture changes.
- Use only fictional data in seed rows and tests. Never commit credentials, access tokens, or production connection strings.
