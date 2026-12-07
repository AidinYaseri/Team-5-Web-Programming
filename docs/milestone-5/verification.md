# Post-deployment smoke check and test evidence (WI-8, #81)

Run by **Darcy** on **2026-12-07** against the live Azure deployment (WI-7, #80), plus the local `aspire run` stack and the solution's build and tests. Every step below is what was done, what was expected and what actually happened. Nothing here is a secret: no password, token, client secret or subscription id, and the screenshots show no secret.

The deployment under test (the five public URLs WI-7 recorded, `deployment.md`):

| Resource | URL | What it is |
|---|---|---|
| `client` | `https://client.mangobay-e19b5e46.canadacentral.azurecontainerapps.io` | Blazor Server UI, the entry point |
| `keycloak` | `https://keycloak.mangobay-e19b5e46.canadacentral.azurecontainerapps.io` | OIDC provider, realm `animal` |
| `catalog` | `https://catalog.mangobay-e19b5e46.canadacentral.azurecontainerapps.io` | pets and shelters (WI-3) |
| `users` | `https://users.mangobay-e19b5e46.canadacentral.azurecontainerapps.io` | profiles and pictures (WI-4) |
| `adoptions` | `https://adoptions.mangobay-e19b5e46.canadacentral.azurecontainerapps.io` | applications, visits, notifications (WI-5) |

## 1. Each service reports healthy

`/health` is Aspire's health check (`MapDefaultEndpoints`); it answers `Healthy` with 200 when the service and its database are ready. Checked with a plain HTTP request, so the result does not depend on the browser.

| # | Check | Expected | Actual | Result |
|---|---|---|---|---|
| 1.1 | `GET catalog/health` | 200 `Healthy` | 200, body `Healthy` | pass |
| 1.2 | `GET users/health` | 200 `Healthy` | 200, body `Healthy` | pass |
| 1.3 | `GET adoptions/health` | 200 `Healthy` | 200, body `Healthy` | pass |
| 1.4 | `GET catalog/api/pets` | 200 with the seed pets | 200, five pets: Biscuit (Dog, available), Mochi (Cat, adopted), Rex (Dog, adopted), Pepper (Rabbit, available), Luna (Cat, available) | pass |
| 1.5 | `GET catalog/api/shelters` | 200, public | 200 | pass |
| 1.6 | `GET users/api/users/me` with no token | 401 (deny by default) | 401, empty body | pass |
| 1.7 | `GET adoptions/api/notifications` with no token | 401 (deny by default) | 401, empty body | pass |
| 1.8 | `GET keycloak/realms/animal/.well-known/openid-configuration` | 200 | 200 | pass |
| 1.9 | `aspire run` dashboard, all resources | every resource Running | "All 8 resources are running" (`keycloak`, `sql`, `adoptionsdb`, `catalogdb`, `adoptions`, `catalog`, `client`, `users`) | pass |

Azure has no Aspire dashboard (the express environment can't host it, `deployment.md` → Known limitations), so health on Azure is read from each service's `/health`, which is the same check the dashboard reports. The local dashboard is screenshot 1 below.

![All 8 Aspire resources running under aspire run](evidence/aspire-run-dashboard.png)

*Screenshot 1: `aspire run` dashboard, `https://localhost:17161/resources`, 2026-12-07. The four Aspire parameters are listed by name only.*

## 2. The journey: sign in, browse, apply, see the notification

Worked through in a private browser window, starting from the `client` URL. The UI text quoted is what the page showed.

| # | Step | Expected | Actual | Result |
|---|---|---|---|---|
| 2.1 | Open the `client` URL, signed out | Pets page loads, five pets, nav shows **Sign in** | Pets page, five pets, nav shows **Sign in** | pass |
| 2.2 | Click **Sign in** and sign in as `adopter1` | Browser goes to `keycloak.<domain>` (realm `animal`) and comes back signed in | Keycloak's "Sign in to your account" page, then back on `/pets` with nav showing **Sign out** | pass |
| 2.3 | Browse: open **Luna** (`/pets/5`) | Details of the pet | "Luna", Cat / Domestic Shorthair / 9 / Available / Shelter 1, with **Book a visit** and **Apply to adopt** | pass |
| 2.4 | Click **Apply to adopt** | The application is created and confirmed | "Your application for Luna was sent. See my applications" | pass |
| 2.5 | Open **🔔 Notifications** | A notification for the application | "We received your application to adopt Luna." at the top, 12/07/2026 04:30, above the earlier "We received your application to adopt Pepper.", "Your application to adopt Mochi was approved." and "We received your application to adopt Mochi." | pass |
| 2.6 | Click **Sign out** | Signed out, back on the home page | Redirected to `/`, nav shows **Sign in** | pass |

Step 2.5 also shows the Adoptions service is writing notifications and that the client reads them with the adopter's own token, which is the round trip the milestone asked for. The approval side of the journey (staff approves, the pet turns **Adopted** through Catalog, D4) was already recorded in `deployment.md` (Deployment log) and is visible in 1.4: Mochi and Rex are `isAvailable: false` in Catalog and show as **Adopted** in the UI.

![Pets page on Azure, signed out](evidence/azure-pets.png)

*Screenshot 2: the `client`'s pets page on Azure after signing out, the five seed pets with their status.*

## 3. Edge case: an adopter tries a staff action

| # | Step | Expected | Actual | Result |
|---|---|---|---|---|
| 3.1 | As `adopter1`, click **Delete** on Biscuit and **Confirm delete** | Refused: 403, nothing deleted | The page shows "Your account doesn't have permission for this action." and Biscuit is still listed as Available | pass |

Catalog requires `pets.write` **and** the `staff` role for every change, and it checks the caller's token itself, so an adopter token is refused before anything touches the database. The other edge case (a pet with a pending application can't be deleted, 409, because Catalog asks Adoptions first) was run in the same session and is recorded in `deployment.md`.

**Observation, not fixed here:** the adopter's session still *shows* the staff-only controls — the **Add a pet** / **Edit** / **Delete** buttons and the **Review applications** nav link — so the refusal arrives when the action is attempted, not by hiding the control. The API is the authority and refuses correctly (3.1), so this is a UI problem only. It is out of scope for WI-8 and should be its own issue (hide staff controls behind the `staff` role, as `AuthorizeView` already does for signed-in sections).

## 4. `dotnet build` and `dotnet test`

Run on 2026-12-07 on Windows, .NET SDK 10.0.401, from the repository root.

| Command | Expected | Actual |
|---|---|---|
| `dotnet build Team-5-Web-Programming.slnx` | succeeds | **Build succeeded, 0 warnings, 0 errors** |
| `dotnet build Team-5-Web-Programming.sln` | succeeds | **Build succeeded, 0 warnings, 0 errors** (after the fix below) |

**Found and fixed:** the old `Team-5-Web-Programming.sln` still listed `Animal.API`, `Animal.Data` and `Animal.Domain`, which the split deleted, so a plain `dotnet build` at the root failed with `MSB3202: The project file ... was not found` before compiling anything. It was also missing the nine new service projects and four new test projects, while CI and the README use the `.slnx`. The three deleted entries were removed and the thirteen current projects added, so both files now describe the same solution and both build clean.

### Tests, per project

`dotnet test Team-5-Web-Programming.slnx` (and the same on the `.sln`), 0 failed, 0 skipped:

| Project | Tests |
|---|---|
| `tests/Animal.Catalog.UnitTests` | 39 |
| `tests/Animal.Adoptions.UnitTests` | 43 |
| `tests/Animal.UnitTests` | 126 |
| `tests/Animal.Catalog.IntegrationTests` | 98 |
| `tests/Animal.Adoptions.IntegrationTests` | 66 |
| `tests/Animal.IntegrationTests` | 79 |
| **Total** | **451** |

That is 208 unit tests and 243 integration tests across six projects.

### Compared to the Milestone 4 baseline

The baseline (D12, `decisions.md`) is **364 tests in two projects**: `Animal.UnitTests` and `Animal.IntegrationTests`. Milestone 5 has **451 tests in six projects**, **87 more**.

The move is not a one-to-one mapping of projects, because the split gave each service its own test projects:

| Milestone 4 | Milestone 5 |
|---|---|
| `tests/Animal.UnitTests` (pet, shelter, adoption, appointment, notification and user rules, the API services, scopes, client classes, layer rules) | `Animal.Catalog.UnitTests` (39) + `Animal.Adoptions.UnitTests` (43) + `Animal.UnitTests` (126, users, client classes, scopes, layers) |
| `tests/Animal.IntegrationTests` (endpoints, repositories, auth, contract tests, client host) | `Animal.Catalog.IntegrationTests` (98) + `Animal.Adoptions.IntegrationTests` (66) + `Animal.IntegrationTests` (79, users, pictures, cross-device, client host) |

So 364 became 451 with no project losing the behaviour it covered. The 87 extra tests are the ones the split needed, all listed in `test-moves.md`: the pet delete conflict became three tests instead of one (pending application → 409, the staff token is forwarded, an Adoptions failure → 503/500 and the pet stays), the pet service tests added the forwarded token and the kept pet, the Adoptions endpoint and service tests were extended, and each service's contract tests now run against that service.

Per-project counts for the Milestone 4 side are not recorded anywhere in the repository — only the 364 total is (`test-moves.md`, D12) — so the table above compares per project on the Milestone 5 side and by total against the baseline.

### CI

The GitHub Actions workflow (`.github/workflows/Ci.yml`) ran on the `feature/milestone-5-aspire-azure` branch after the last push on 2026-12-07 and **passed**: the gitleaks secret scan, restore, build, every test project and the migration check per service. CI does not deploy (WI-7).

## 5. Tests removed during the split (with a reason)

Nothing lost coverage; every removal has a replacement or checks code that no longer exists. The full mapping is in [`test-moves.md`](test-moves.md); in short:

| Removed | Reason |
|---|---|
| `Animal.IntegrationTests/Api/AdoptionsEndpointTests` (19) | Replaced by `Animal.Adoptions.IntegrationTests/Api/AdoptionsEndpointTests` (21), the same endpoints on the service that now owns them |
| `Animal.IntegrationTests/Api/AppointmentsEndpointTests` (6) | Replaced by `Animal.Adoptions.IntegrationTests` (7) |
| `Animal.IntegrationTests/Api/NotificationsEndpointTests` (8) | Replaced by `Animal.Adoptions.IntegrationTests` (8) |
| `Animal.UnitTests/Api/AdoptionServiceTests` (7) | Replaced by `Animal.Adoptions.UnitTests/Api/AdoptionServiceTests` (15) |
| `Animal.UnitTests/Domain/AdoptionRulesTests` (10), `AppointmentRulesTests` (9), `NotificationRulesTests` (3) | Moved to `Animal.Adoptions.UnitTests/Domain` (13, 9, 3) |
| Three `adoptions.review` rows in `AuthTests` | They tested the deleted API's authorization for review endpoints; the Adoptions service tests its own (`Queue_ReviewScopeWithoutStaffRole_ReturnsForbidden`, `ApproveAndReject_AsAdopterWithoutReviewScope_ReturnForbidden`) |
| `LayerDependencyTests`: `Domain_HasNoProjectOrPackageReferences`, `Data_ReferencesOnlyDomain`, `Data_DoesNotUseAspNetCore`, `Api_ReferencesDataAndDomain_ButNotTheClient` | They named `Animal.Domain`, `Animal.Data` and `Animal.API`, which no longer exist; the same four rules are checked for `Catalog*`, `Users*` and `Adoptions*` |
| `Animal.IntegrationTests/Api/AnimalApiFactory` | Test host for the deleted API; each service has its own (`CatalogApiFactory`, `UsersApiFactory`, `AdoptionsApiFactory`) |

## 6. What this check does not cover

- No test or check calls Azure (D12); everything above was run by hand against the deployment.
- No load or performance testing, and no redeploy or teardown: the deployment stays up for the demo, and its SQLite data is what the run below left behind.
- Give the demo data a look before presenting: after this run, Mochi and Rex are **Adopted**, and the applications for **Pepper** and **Luna** are pending (`adopter1`). A redeploy resets all of it to the seed data.
- Keycloak and the client keep their sessions in memory (known limitations in `deployment.md`), so a restart of either signs everyone out.
