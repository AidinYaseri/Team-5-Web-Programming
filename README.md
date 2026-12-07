# Animal Adoption

Team 5 · Web Programming III

Animal Adoption is a .NET 10 web application with an ASP.NET Core API, a Blazor Server client, and SQL Server persistence. The client uses HTTP APIs and never references the data or domain projects.

## Projects

```text
src/Animal.Client/   Blazor Server UI, OIDC sign-in, typed HTTP clients
src/Animal.API/      REST controllers, request/response contracts, application services
src/Animal.Domain/   Entities, enums, business rules, domain exceptions
src/Animal.Data/     EF Core DbContext, configurations, migrations, repositories
tests/               xUnit unit and API integration tests
docs/diagrams/       Mermaid diagram sources and rendered images
```

Project references flow inward: `Animal.API` references `Animal.Domain` and `Animal.Data`; `Animal.Data` references `Animal.Domain`. `Animal.Client` references none of the backend projects.

## Architecture

```mermaid
flowchart LR
    Browser[Browser]
    Client[Animal.Client<br/>Blazor Server]
    Identity[Keycloak<br/>OIDC identity provider]
    API[Animal.API<br/>REST endpoints]
    Auth[JWT bearer + scope policies<br/>+ staff role]
    Subject[Resolve token sub to User.ExternalId]
    Services[Application services]
    Domain[Animal.Domain<br/>entities + rules]
    Data[Animal.Data<br/>EF Core repositories]
    DB[(SQL Server)]

    Browser <-->|interactive UI + session-key cookie| Client
    Client <-->|authorization code + PKCE| Identity
    Client -->|HTTP / JSON + bearer token| API
    API --> Auth
    Auth --> Subject
    Subject --> Data
    API --> Services
    Services --> Domain
    Services --> Data
    Data --> DB
```

The client and API are separate processes. `Animal.Client` calls the API through typed `HttpClient` services. Sign-in uses Keycloak with the authorization code flow and PKCE. The session and the access token stay on the client's server (`InMemoryTicketStore`); the browser only gets an `HttpOnly` cookie holding a session key, so page scripts never see a token and signing out ends that device's session. The API validates every bearer token (signature, issuer, audience, lifetime) and checks a scope per operation, plus the `staff` role for staff operations. Details: [auth.md](docs/milestone-3/auth.md).

### Sign-in and API request flow

```mermaid
sequenceDiagram
    actor Adopter
    participant Client as Blazor Client
    participant IdP as OIDC Provider
    participant API as Animal API
    Adopter->>Client: Choose Sign in
    Client->>IdP: Authorization request (code + PKCE challenge)
    IdP-->>Client: Authorization code
    Client->>IdP: Exchange code with PKCE verifier
    IdP-->>Client: ID token and API access token
    Client-->>Adopter: Server-side session (cookie holds only a session key)
    Client->>API: HTTP request with bearer access token
    API->>API: Validate signature, issuer, audience, lifetime, scope (and staff role)
    API-->>Client: JSON response
```

Source diagrams: [service-diagram.mmd](docs/diagrams/service-diagram.mmd) and [services-class-diagram.mmd](docs/diagrams/services-class-diagram.mmd). The database diagram is [database-diagram.png](docs/diagrams/database-diagram.png) (source: [database-diagram.mmd](docs/diagrams/database-diagram.mmd)). To re-render the PNGs after changing a `.mmd` file, use https://mermaid.live or `npx @mermaid-js/mermaid-cli -i <file>.mmd -o <file>.png`.

## Run with Aspire (Milestone 5)

The Aspire AppHost (`src/Animal.AppHost`) starts everything with one command: Keycloak (built from `keycloak/Dockerfile` with the realm inside), a SQL Server container, the API, the Users service, the Adoptions service and the client. The client reaches each service by its service discovery name (`catalog`, `users`, `adoptions`). Until the Catalog service is added, `catalog` points at the API. Names and decisions: [docs/milestone-5/decisions.md](docs/milestone-5/decisions.md).

Prerequisites, once per machine: the .NET 10 SDK, **Docker Desktop running**, and the Aspire CLI:

```powershell
dotnet tool install --global Aspire.Cli --version 17.0.0
```

Choose the secret values once. They stay in your user profile, never in the repository. Pick any values you like; Keycloak is given the same values when it imports the realm, so there is nothing to copy from its console:

```powershell
dotnet user-secrets set "Parameters:keycloak-client-secret" "<any long random value>" --project src/Animal.AppHost
dotnet user-secrets set "Parameters:keycloak-admin-password" "<admin console password>" --project src/Animal.AppHost
dotnet user-secrets set "Parameters:test-adopter-password" "<password for adopter1 and adopter2>" --project src/Animal.AppHost
dotnet user-secrets set "Parameters:test-staff-password" "<password for staff1>" --project src/Animal.AppHost
```

Then, from the repository root:

```powershell
aspire run
```

Open the dashboard link it prints. When every resource shows **Running** and healthy, open the `client` endpoint and sign in as `adopter1` or `staff1` with the passwords you chose. The API applies its migrations to the SQL container on startup. Each service also has `/health` and `/alive`.

## Run locally

Prerequisites (each machine, once):

- **.NET 10 SDK.** Check with `dotnet --list-sdks`; a .NET 8 SDK alone gives `NETSDK1045`. Install with `winget install Microsoft.DotNet.SDK.10` or from https://aka.ms/dotnet/download.
- **SQL Server Express LocalDB** (comes with Visual Studio, or install `SqlLocalDB.msi` from the SQL Server Express download → *Download Media* → *LocalDB*). Check with `sqllocaldb info`. Without it the API answers 500 on every database call. To use another SQL Server, override `ConnectionStrings:AnimalDb` with a user-secret for `src/Animal.API` or the `ConnectionStrings__AnimalDb` environment variable (steps in [secrets-and-config.md](docs/milestone-4/secrets-and-config.md#local-setup)).
- **EF Core tools 10:** `dotnet tool install --global dotnet-ef --version 10.0.12` (or `update` if an older version is installed).

If a build fails with `The file is locked by: "Animal.API (...)"`, stop the running API first.

Restore and build the solution:

```powershell
dotnet restore Team-5-Web-Programming.slnx
dotnet build Team-5-Web-Programming.slnx
```

In one terminal, start the API:

```powershell
dotnet run --project src/Animal.API
```

The API listens on `http://localhost:5015` and `https://localhost:7298`. Its OpenAPI document is available at `/openapi/v1.json` in Development, and health is available at `/health`.

The Users service listens on `http://localhost:5102`, keeps its profiles in SQLite (`users.db` in Development) and exposes `/health` and `/alive` too.

In a second terminal, start the client:

```powershell
dotnet run --project src/Animal.Client
```

The client listens on `http://localhost:5012`. Started this way, it looks for the services at the addresses in the `Services` section of `src/Animal.Client/appsettings.Development.json`: Catalog on `5101`, Users on `5102` and Adoptions on `5103` (decision D5). Until the Catalog service exists, use `aspire run` instead, which points `catalog` at the API for you. Browse pets without signing in.

In Visual Studio, you can start both processes together by right-clicking the solution, choosing **Configure Startup Projects**, selecting **Multiple startup projects**, and setting both `Animal.API` and `Animal.Client` to **Start**. The API must be listening on `http://localhost:5015` before the client loads API-backed pages.

You can also run the stack through .NET Aspire AppHost:

```powershell
dotnet run --project src/Animal.AppHost
```

AppHost starts SQL Server, Keycloak, the API, the Users service and the Blazor client together. The Keycloak container imports `keycloak/animal-realm.json` automatically (`--import-realm`), so the `animal` realm and clients are available on first start.

Quick smoke check after AppHost starts:

```powershell
Invoke-WebRequest http://localhost:5015/health -UseBasicParsing
```

AppHost uses development-only defaults for `sql-password` and `keycloak-admin-password`. Override them with your own values before sharing the environment.

### Sign-in (Keycloak)

If you run without AppHost (API + Client only), start Keycloak with Docker Compose as described in [identity-provider-setup.md](docs/milestone-4/identity-provider-setup.md) (about 10 minutes). It imports the `animal` realm and creates the test users `adopter1`, `adopter2` and `staff1` (staff role).

The authority, audience and client ID are already in `appsettings.Development.json`. The only value you set yourself is the client secret, which stays out of the repository:

```powershell
dotnet user-secrets set "Authentication:ClientSecret" "<secret from Keycloak>" --project src/Animal.Client
```

The Keycloak admin password goes in `keycloak/.env` (gitignored, copy `.env.example`). The API maps the validated token's `sub` to the local user's `ExternalId`; the provider never sends the database's numeric user ID. The local API CORS origin is configurable through `Cors:ClientOrigin` (Development defaults to `http://localhost:5012`).

### Profile picture

Signed-in users can upload a PNG or JPEG on **My profile**. The API (`/api/users/me/picture`) checks the file's real format and declared type, rejects files over 2 MB or 2048 × 2048 pixels before decoding, re-encodes the image with SkiaSharp (removing metadata), and stores it in the `ProfilePictures` table, so it shows on every device the user signs in on. There is no route with a user id: each user can only reach their own picture.

## Data and tests

EF Core mappings are in `src/Animal.Data/Configurations`; migrations are in `src/Animal.Data/Migrations`. Apply migrations with:

```powershell
dotnet ef database update --project src/Animal.Data --startup-project src/Animal.Data
```

Run the whole test suite with:

```powershell
dotnet test Team-5-Web-Programming.slnx
```

The tests need no Keycloak, Docker or database server: they sign their own test tokens and use in-memory SQLite. CI runs them on every pull request into `main` or the milestone branch.

| Type | Where | What it covers | Run only these |
|---|---|---|---|
| Unit | `tests/Animal.UnitTests` | Domain rules, application services with fakes, client API classes and token handling, layer rules | `dotnet test tests/Animal.UnitTests` |
| Integration | `tests/Animal.IntegrationTests/Api`, `Data`, `Client` | API status codes and responses through the real `Program.cs`, repositories, authentication and authorization, upload rules, failure handling, the client host | `dotnet test tests/Animal.IntegrationTests` |
| Contract | `tests/Animal.IntegrationTests/ClientContracts` | Each client API class against the real API, plus client failure handling ([testing.md](docs/milestone-4/testing.md)) | `dotnet test tests/Animal.IntegrationTests --filter "FullyQualifiedName~ClientContracts"` |
| End-to-end | `CrossDeviceProfileTests`, `ClientSignOutTests` | The cross-device profile and picture journey and sign-out, plus a manual check with Keycloak ([cross-device-manual-check.md](docs/milestone-4/cross-device-manual-check.md)) | `dotnet test tests/Animal.IntegrationTests --filter "FullyQualifiedName~CrossDevice\|FullyQualifiedName~ClientSignOut"` |

## Security documents (Milestone 4)

- [decisions.md](docs/milestone-4/decisions.md): security decisions (identity provider, tokens, picture rules, storage, secrets)
- [api-contracts.md](docs/milestone-4/api-contracts.md): picture endpoints and authorization changes
- [threat-model.md](docs/milestone-4/threat-model.md): threats, mitigations and the tests that prove them
- [secrets-and-config.md](docs/milestone-4/secrets-and-config.md): which settings are secret and where they live
- [auth.md](docs/milestone-3/auth.md): scope and role required by every endpoint

## Team conventions

- Work from an issue and branch, then submit a pull request for peer review.
- Keep `bin/`, `obj/`, `.vs/`, and `*.user` files out of commits.
- Keep Mermaid sources, README diagrams, and rendered images in sync when the architecture changes.
- Use only fictional data in seed rows and tests. Never commit credentials, access tokens, or production connection strings.
