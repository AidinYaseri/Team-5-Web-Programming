# Tests moved or removed in the split (D12)

When the old `Animal.API`, `Animal.Data` and `Animal.Domain` were split into Catalog, Users and Adoptions and then deleted (D2), every test that used them was either **moved** to the service that now owns the behaviour, **pointed at** the new service's copy of the same code, or **removed** because the service's own tests already cover the same thing. No behaviour lost its test. Counts in the tables are test methods (a `[Theory]` counts once); the totals below are what `dotnet test` reports (every `[Theory]` case counts).

Baseline at the end of Milestone 4: 364 tests in two projects. After the split: 451 tests in six projects (`dotnet test` on 2026-12-07).

## Moved to Catalog (WI-3, #76)

| Old test | New place | Change |
|---|---|---|
| `Animal.UnitTests/Domain/PetRulesTests`, `ShelterRulesTests` | `Animal.Catalog.UnitTests/Domain` | Namespaces only |
| `Animal.UnitTests/Api/PetServiceTests` | `Animal.Catalog.UnitTests/Api` | The "open application" fake moved from the pet repository to a fake Adoptions client; 2 tests added (the caller's token is forwarded, an Adoptions failure keeps the pet) |
| `Animal.IntegrationTests/Data/PetRepositoryTests`, `ShelterRepositoryTests`, `SqliteTestDatabase`, `DataProviderTests` | `Animal.Catalog.IntegrationTests/Data` | Run against `CatalogDbContext` |
| `Animal.IntegrationTests/Api/PetsEndpointTests`, `SheltersEndpointTests`, `PetsStartupTests`, `HealthEndpointTests` | `Animal.Catalog.IntegrationTests/Api` | Run against the Catalog service. `DeletePet_WithAdoptionApplication_ReturnsConflict` became 3 tests, because the check now asks the Adoptions service (D4): pending application gives 409, the staff token is forwarded, and an Adoptions failure gives 503/500 and keeps the pet |
| `Animal.IntegrationTests/Api/AuthTests` | `Animal.Catalog.IntegrationTests/Api` | The three `adoptions.review` rows were dropped; the Adoptions service tests its own review endpoints (`Queue_ReviewScopeWithoutStaffRole_ReturnsForbidden`, `ApproveAndReject_AsAdopterWithoutReviewScope_ReturnForbidden`) |
| `Animal.IntegrationTests/ClientContracts/PetsApiClientContractTests`, `SheltersApiClientContractTests` | `Animal.Catalog.IntegrationTests/ClientContracts` | Run the client's classes against Catalog |

## Pointed at the Users service (WI-4, #77)

These still live in the shared test projects, but now test `Animal.Users.*` instead of the deleted copies:

| Test | Now tests |
|---|---|
| `Animal.UnitTests/Api/UserServiceTests` | `Animal.Users.Api.Services.UserService` |
| `Animal.UnitTests/Domain/UserRulesTests`, `ProfilePictureRulesTests` | `Animal.Users.Domain.Services` |
| `Animal.IntegrationTests/Data/UserRepositoryTests`, `ProfilePictureStoreTests`, `SqliteTestDatabase` | `Animal.Users.Data` (`UsersDbContext`) |
| `Animal.IntegrationTests/ClientContracts/UsersApiClientContractTests` | the Users service (`UsersApiFactory`) |

## Removed, already covered by the Adoptions service (WI-5, #78)

| Removed | Covered by |
|---|---|
| `Animal.IntegrationTests/Api/AdoptionsEndpointTests` (19) | `Animal.Adoptions.IntegrationTests/Api/AdoptionsEndpointTests` (21) |
| `Animal.IntegrationTests/Api/AppointmentsEndpointTests` (6) | `Animal.Adoptions.IntegrationTests/Api/AppointmentsEndpointTests` (7) |
| `Animal.IntegrationTests/Api/NotificationsEndpointTests` (8) | `Animal.Adoptions.IntegrationTests/Api/NotificationsEndpointTests` (8) |
| `Animal.UnitTests/Api/AdoptionServiceTests` (7) | `Animal.Adoptions.UnitTests/Api/AdoptionServiceTests` (15) |
| `Animal.UnitTests/Domain/AdoptionRulesTests` (10), `AppointmentRulesTests` (9), `NotificationRulesTests` (3) | `Animal.Adoptions.UnitTests/Domain`: the same three files (13, 9, 3) |

## Removed with the deleted projects

| Removed | Why |
|---|---|
| `LayerDependencyTests`: `Domain_HasNoProjectOrPackageReferences`, `Data_ReferencesOnlyDomain`, `Data_DoesNotUseAspNetCore`, `Api_ReferencesDataAndDomain_ButNotTheClient` | They checked `Animal.Domain`, `Animal.Data` and `Animal.API`, which no longer exist. The same rules are checked for each service (`Catalog*`, `Users*`, `Adoptions*`) |
| `Animal.IntegrationTests/Api/AnimalApiFactory` | Test host for the deleted API. Each service has its own (`CatalogApiFactory`, `UsersApiFactory`, `AdoptionsApiFactory`) |
