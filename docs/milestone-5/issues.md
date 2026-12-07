# Milestone 5 work items

One GitHub issue per work item (#74 to #83). Commits and PRs reference the issue number. Decisions referenced as D1 to D13 are in [decisions.md](decisions.md).

| WI | Issue | Title | Owner | Depends on |
|---|---|---|---|---|
| 1 | #74 | Agree Milestone 5 names, boundaries and ownership | Aiden | none |
| 2 | #75 | Add the Aspire AppHost, ServiceDefaults, Keycloak and SQL resources | Aiden | WI-1 |
| 3 | #76 | Split out the Catalog service | Darcy | WI-1, WI-2 (shared projects) |
| 4 | #77 | Split out the Users service | Darcy | WI-1, WI-2 |
| 5 | #78 | Split out the Adoptions service | Chloe | WI-1, WI-2; contract tests need WI-3, WI-4 |
| 6 | #79 | Point the client at the three services | Chloe | WI-2; end to end needs WI-3 to WI-5 |
| 7 | #80 | Deploy to Azure Container Apps, CI and teardown | Aiden | WI-2 to WI-6 |
| 8 | #81 | Post-deployment smoke check and test evidence | Darcy | WI-7 |
| 9 | #82 | Deck, demo script and fallback recording | Chloe | WI-7 (live URLs), WI-8 |
| 10 | #83 | Docs, contribution slides and the milestone PR | All | everything |

WI-2 lands first with the shared projects (`Animal.Contracts`, `Animal.Security`, `Animal.ServiceDefaults`) and an AppHost that still runs the old API. After that, WI-3, WI-4 and WI-5 run in parallel.

---

## WI-1 (#74): Agree Milestone 5 names, boundaries and ownership

**Owner:** Aiden · **Depends on:** none

Record the decisions the spec asks for before parallel work: service boundaries, project names, Aspire resource names, ports, Azure resource group and region, and who owns what.

### Acceptance criteria
- [ ] `docs/milestone-5/decisions.md` covers D1 to D13, including the agreed names table (D5).
- [ ] All ten work items exist as issues with an owner, dependencies and acceptance criteria.
- [ ] Darcy and Chloe approve in a comment on this issue before WI-3 to WI-6 start.

---

## WI-2 (#75): Add the Aspire AppHost, ServiceDefaults, Keycloak and SQL resources

**Owner:** Aiden · **Depends on:** WI-1

### Tasks
- Add `Animal.AppHost` (Aspire 17, `Microsoft.NET.Sdk`, `Aspire.Hosting.AppHost`, `Aspire.Hosting.Dotnet`) and `Animal.ServiceDefaults`.
- Add the shared projects `Animal.Contracts` (DTOs only) and `Animal.Security` (JWT setup, scope policies, staff role, `ICurrentUser`), moved out of `Animal.API`.
- `keycloak/Dockerfile` with the realm baked in, and placeholders for the client secret, user passwords and redirect URL (D7).
- `AddAzureSqlServer("sql").RunAsContainer()` with a data volume and the three databases (D8).
- Secret parameters for the client secret, the Keycloak admin password and the test user passwords (D9).
- To start with, the AppHost runs the existing `Animal.API` and the client, so `aspire run` works before the split.

### Acceptance criteria
- [ ] `aspire run` starts Keycloak, SQL, the API and the client, and the dashboard shows every resource healthy.
- [ ] Signing in through the client works without copying a secret from the Keycloak console (the placeholder sets it).
- [ ] No secret or connection string in any committed file. CI's secret scan passes.
- [ ] Every service calls `AddServiceDefaults()` and `MapDefaultEndpoints()`; `/health` returns healthy.

---

## WI-3 (#76): Split out the Catalog service

**Owner:** Darcy · **Depends on:** WI-1, WI-2

### Tasks
- `Animal.Catalog.Domain`, `.Data`, `.Api`: pets and shelters, their rules, repositories, `CatalogDbContext`, a fresh `InitialCreate` migration and the seed data.
- Register `catalog` in the AppHost with `WithReference(catalogdb)` and `WithReference(keycloak)`.
- Move the pet and shelter tests into `Animal.Catalog.UnitTests` and `Animal.Catalog.IntegrationTests`.

### Acceptance criteria
- [ ] `dotnet run --project src/Animal.Catalog.Api` starts on its own (port 5101) and `/health` is healthy.
- [ ] The same endpoints, scopes, staff role rules and status codes as Milestone 4. The moved tests pass.
- [ ] No reference to another service's projects or `DbContext` (layer test).

---

## WI-4 (#77): Split out the Users service

**Owner:** Darcy · **Depends on:** WI-1, WI-2

### Tasks
- `Animal.Users.Domain`, `.Data`, `.Api`: profiles and profile pictures (SkiaSharp, the 3 MB request filter, `nosniff`), `UsersDbContext` and a fresh migration.
- Register `users` in the AppHost with its database and Keycloak.
- Move the user, picture, cross-device and WI-8 failure tests.

### Acceptance criteria
- [ ] Starts on its own (port 5102) and `/health` is healthy.
- [ ] Every Milestone 4 picture rule still has its test: format, content type, size, dimensions, malformed, 413 before parsing, profile unchanged on failure, exact 500/503.
- [ ] `GET /api/users/me` works for the Adoptions service with a forwarded token (used by WI-5).

---

## WI-5 (#78): Split out the Adoptions service

**Owner:** Chloe · **Depends on:** WI-1, WI-2; contract tests need WI-3, WI-4

### Tasks
- `Animal.Adoptions.Domain`, `.Data`, `.Api`: adoption applications, appointments, notifications, `AdoptionsDbContext`, and a fresh migration without cross-service foreign keys (D3).
- Typed HTTP clients: `CatalogClient` (`GET /api/pets/{id}`, anonymous) and `UsersClient` (`GET /api/users/me`, forwarding the caller's token), using `https+http://catalog` and `https+http://users`.
- Replace the claims transformation that read the Users table with the `UsersClient` call.
- Register `adoptions` in the AppHost with `WithReference(catalog)`, `WithReference(users)`, its database and Keycloak.

### Acceptance criteria
- [ ] Starts on its own (port 5103, with Catalog and Users addresses set in configuration) and `/health` is healthy.
- [ ] Applying for a pet that doesn't exist returns 404. A Catalog or Users failure returns 503 or 500 with nothing saved.
- [ ] Contract tests serialize the real Catalog and Users response DTOs and show the Adoptions clients read them.
- [ ] Notifications are still created for apply, approve, reject and appointment changes.

---

## WI-6 (#79): Point the client at the three services

**Owner:** Chloe · **Depends on:** WI-2; the end-to-end check needs WI-3 to WI-5

### Tasks
- Each typed API client gets its base address from service discovery (`https+http://catalog`, `users`, `adoptions`) instead of one `AnimalApi:BaseUrl`.
- Register `client` in the AppHost with `WithReference` to the three services and Keycloak, and external ingress.
- Update the client contract tests.

### Acceptance criteria
- [ ] Under `aspire run`: sign in, browse pets, apply for one, see the notification, view the profile picture.
- [ ] Tokens still stay on the server (Milestone 4 D4). `ClientTokenHandlingTests` pass.

---

## WI-7 (#80): Deploy to Azure Container Apps, CI and teardown

**Owner:** Aiden · **Depends on:** WI-2 to WI-6

### Tasks
- `aspire add azure-appcontainers`, `builder.AddAzureContainerAppEnvironment("aca-env")`, ingress as in D10.
- Confirm the Azure for Students allowed region and the Azure SQL free offer, then `aspire deploy` to `rg-team5-animal`.
- Update CI (`.github/workflows/Ci.yml`) for the new solution: restore, build, test, clear failure output, and the secret scan. CI does not deploy.
- `docs/milestone-5/deployment.md`: exact commands, the parameters to enter, the teardown (`aspire destroy` or delete the resource group), and the run by a second member.

**Changed on 2026-12-07:** the second member no longer has to redeploy to Azure. Redeploying needs the deployer's Azure subscription and secrets, and replaces the live data right before the demo. The spec's requirement ("the same member must not be the only person who can run the system") is met by another member running the system from the docs instead.

### Acceptance criteria
- [ ] Deployment output, the ACR image list, the resource inventory and the public URLs are saved in `docs/milestone-5/` (no secrets or subscription id visible).
- [ ] The client and Keycloak answer over HTTPS from a fresh browser. The three APIs are not public.
- [ ] Another member has run the system using only the docs: `aspire run` locally from the README, and the "Check it" list in `deployment.md` against the live Azure deployment.

---

## WI-8 (#81): Post-deployment smoke check and test evidence

**Owner:** Darcy · **Depends on:** WI-7

### Tasks
- A short written smoke check against Azure: each service's health reports healthy (through the dashboard or the Container Apps log), plus the journey: sign in, browse, apply, see the notification, and one edge case (for example, an adopter gets 403 on a staff action).
- Record `dotnet build`, `dotnet test` (counts per project, compared to the 364 baseline), and the `aspire run` dashboard screenshot.

### Acceptance criteria
- [ ] `docs/milestone-5/verification.md` with each step, the expected and actual result, and screenshots without secrets.
- [ ] Any test removed during the split is listed with a reason.

---

## WI-9 (#82): Deck, demo script and fallback recording

**Owner:** Chloe · **Depends on:** WI-7, WI-8

### Tasks
- `docs/presentation/milestone-5.pptx` with every required section: title, problem and scope, architecture (deployment diagram), service boundaries, Aspire composition, delivery, security, quality, demo script, lessons learned, one slide per member.
- `docs/milestone-5/demo-script.md`: steps, URLs, expected results, who drives which part.
- A short fallback recording of a successful run against Azure, kept off the demo machine.

### Acceptance criteria
- [ ] The deck fits 8 to 10 minutes of slides and 5 to 7 minutes of demo. Rehearsed once with timing.
- [ ] Every member presents a section and drives part of the demo.
- [ ] No secrets, tokens or subscription ids on any slide or in the recording.

---

## WI-10 (#83): Docs, contribution slides and the milestone PR

**Owner:** All · **Depends on:** everything

### Tasks
- README: the new project layout, `aspire run`, running one service on its own, deploying, tearing down.
- Updated diagrams: service diagram (three services, AppHost, Azure Container Apps, ACR) and database diagram (one per service).
- Each member writes their own contribution slide and paragraph: work items and PRs, what they built, the hardest problem, what they learned, what they'd do differently.
- The milestone PR from `feature/milestone-5-aspire-azure` into `main`, with the summary, architecture notes, deployment and test results, deck path and review notes.

### Acceptance criteria
- [ ] Each member's contribution text is written by that member.
- [ ] The PR link, the deck and the evidence are submitted on Léa.
