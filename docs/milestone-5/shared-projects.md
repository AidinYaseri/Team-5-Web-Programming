# Shared projects for the services (WI-2, #75)

Every service (WI-3 Catalog, WI-4 Users, WI-5 Adoptions) uses these three shared projects. Don't copy their code into a service: reference the project instead, so all services validate tokens and report health the same way.

| Project | What it holds | Rule |
|---|---|---|
| `Animal.ServiceDefaults` | Aspire health checks (`/health`, `/alive`), telemetry, resilience, service discovery | References nothing else |
| `Animal.Contracts` | Request and response DTOs (`PetResponse`, `UserResponse`, `CreateAdoptionRequest`, ...) | No logic, no project or package references |
| `Animal.Security` | JWT bearer validation (RS256 only, 30-second clock skew, issuer and audience), the scope policies with deny by default, the staff role, `ICurrentUser` | No reference to any service, its data or EF Core |

`LayerDependencyTests` checks these rules.

## In a service's `Program.cs`

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();      // health, telemetry, service discovery
builder.AddAnimalSecurity();       // the same token validation and policies as Milestone 4

// Only if the service's policies need the caller's local user id (adoptions.read, appointments.*, notifications.read):
builder.Services.AddUserIdResolver<YourResolver>();

// ... your services, DbContext, controllers ...

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapDefaultEndpoints();         // /health and /alive, anonymous
app.Run();
```

`IUserIdResolver` turns the token's `sub` into the local user id:

- **Users (WI-4)** owns the Users table, so its resolver reads it from the repository. Copy `Animal.API/Authorization/RepositoryUserIdResolver.cs`.
- **Adoptions (WI-5)** doesn't own users, so its resolver calls `GET https+http://users/api/users/me` with the caller's token (decision D4) and returns the `id` from the `UserResponse`.
- **Catalog (WI-3)** has no policy that needs a local user, so it doesn't call `AddUserIdResolver`.

## Mapping entities to DTOs

The DTOs in `Animal.Contracts` have no `FromEntity` methods anymore, because Contracts must not reference a Domain project. Each service keeps its own mapping, like `Animal.API/Mapping/ResponseMappings.cs` (`pet.ToResponse()`). Take the methods for your entities into your service.

## Configuration each service needs

| Key | Under `aspire run` | Started on its own (`dotnet run`) |
|---|---|---|
| `Authentication:Authority` | set by the AppHost from the `keycloak` endpoint | `appsettings.Development.json`: `http://localhost:8080/realms/animal` |
| `Authentication:Audience` | `animal-api` | the same |
| `ConnectionStrings:<db>` | set by `WithReference(<db>)` | LocalDB or user-secrets |
