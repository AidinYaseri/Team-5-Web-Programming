# Milestone 4 Part 2: ChargeGrid review (Aiden Yaseri)

Date: 2026-11-23 (review) and 2026-11-25 (work items). Reviewing team: Team 5. Reviewed team: ChargeGrid.

Repository: https://github.com/metergames/charge-grid

Reviewed branch: ChargeGrid has no `feature/milestone-4-security` branch. Their Milestone 4 branch is
`milestone-4` (`3e89bb8`), squash-merged into `master` as `a4c1c99` ("Milestone 4: Security (#78)")
with no content difference, so `master` at `a4c1c99` was reviewed. The work items were checked
again and filed against `master` at `f8c58b346aa98fcd5ecbccb9e297820af877ed7a`. That commit only
adds their own Part 2 review documents and guidance (3 files), so the code is identical at both commits.

Status: 5 findings confirmed by Aiden Yaseri and filed as GitHub issues on ChargeGrid's repository.
Code tracing was done with an AI assistant (Claude Code); Aiden reviewed each finding's evidence
and made the filing decision. ChargeGrid fixed all 5 in their PR #85 (see "Follow-up").

## Method

1. Before reading code, read ChargeGrid's:
   - startup instructions (`README.md`, each service's `README.md`, `.github/skills/init-project/SKILL.md`)
   - architecture and authorization notes (`docs/milestone-3/authentication.md`, including the endpoint authorization matrix)
   - threat model (`docs/milestone-4/threat-model.md` and the area files it links)
   - picture contract (`docs/milestone-4/profile-picture-contract.md`)
   - Milestone 4 evidence: PR #78 and the PRs it links
2. Inspected the implementation and tests against the Milestone 3 layering rules and the Milestone 4
   security requirements:
   - JWT validation and policies (`src/ChargeGrid.Auth`)
   - the profile-picture controller, form reader, validator and SQL store in UserService
   - owner-scoped repository lookups in every service
   - service-to-service clients and their contract tests
   - committed configuration, `.env.example` and `.gitignore`
   - the React client's token handling, picture fetch and sign-out
3. Reviewed every file in ChargeGrid's `.github/agents/`, and the `code-review`, `code-review-fix`
   and `init-project` skills. For each agent, checked its tool list, its edit-scope rule, and whether
   its instructions match the code.
4. The manual review was done with Claude Code. Afterwards, ChargeGrid's own read-only Code Reviewer
   agent (`.github/agents/code-review.agent.md`, tools `read` and `search`) was run by Aiden in VS Code
   Copilot Chat on 2026-11-30, on their checkout at `f8c58b3`. It was given six security files and an
   instruction to report in chat only. It reported 1 P1 and 1 P2. Each was checked in the code before
   use (see "Code Reviewer agent results"). The course's Project Review skill
   (`.github/skills/project-review/SKILL.md`) is not in either repository, so it was not used.
5. Confirmed each candidate in a file, a test or a command, and discarded anything that could not be
   grounded. Each work item links the exact lines at `f8c58b3`.
6. The review was read-only. No file in ChargeGrid's repository was changed, and no commit, push or
   pull request was made there.

## Startup and commands

Run on 2026-11-30 by Aiden on Windows (PowerShell 5.1), .NET 10.0.11 test runtime, Node v24.14.1
and npm 11.11.0. Their repository was cloned fresh outside Team 5's repository and checked out at
`f8c58b3`. Nothing in it was changed.

| Command | Result |
|---|---|
| `dotnet build charge-grid.slnx` | **Passed.** All 33 projects built in 20 s, with no warnings or errors shown |
| `dotnet test charge-grid.slnx` | **Passed. 1,128 tests: 981 passed, 0 failed, 147 skipped** (9.1 s) |
| `npm ci` (in `src/ChargeGrid.Client`) | **Passed.** 241 packages added, `found 0 vulnerabilities`. Four `EBADENGINE` warnings: `jsdom` and three of its dependencies want Node `^24.15.0`, and the reviewer had 24.14.1 |
| `npm test` | **Passed. 21 test files, 319 tests passed** |
| `npm run lint` | **Passed**, no output |
| `npm run build` | **Passed** (`tsc --noEmit && vite build`). One Vite warning: the main chunk is 522.89 kB, over the 500 kB hint |

- **All 147 skips are the SQL Server suites.** Each one prints
  `Set CHARGEGRID_<SERVICE>_TEST_CONNECTION_STRING to run against a local SQL Server test instance`.
  Their docs say these suites need a local SQL Server, so the skips are expected and not a finding.
  The reviewer did not set up SQL Server, so the SQL-backed picture tests (for example
  `SqlPictureJourneyTests`) were not run here.
- **The errors in the test log are expected.** Lines such as `Hosting failed to start ...
  Authority is required`, `IDX10205: Issuer validation failed` and
  `Server=secret-sql.internal;...;Password=hunter2 could not be reached` come from their own negative
  tests: startup validation, rejected tokens, and the fake secrets their leak tests plant to prove
  responses stay generic. Every one of those tests passed.
- **The app itself was not started.** Running it needs a connection string per service, an Auth0
  tenant and the React client. No live sign-in, upload or cross-device check was made by the
  reviewer. The cross-device claim rests on their automated journey tests
  (`PictureUploadedOnDeviceA_IsReadByDeviceBSignedInIndependently`, `CrossDeviceSessionTests`) and
  their written manual check.

## Findings filed

| # | Title | Severity | Area | Work item |
|---|---|---|---|---|
| 1 | Add provider contract tests for ChargingSessionService's Vehicle and Station calls | P2 | tests | [metergames/charge-grid#80](https://github.com/metergames/charge-grid/issues/80) |
| 2 | Run the build, tests and lint in CI on every pull request | P2 | tests | [metergames/charge-grid#81](https://github.com/metergames/charge-grid/issues/81) |
| 3 | Make picture download errors problem details with the client's real Accept header | P3 | profile picture | [metergames/charge-grid#82](https://github.com/metergames/charge-grid/issues/82) |
| 4 | Avoid the extra full-size bitmap copies when validating a picture, and correct the memory estimate | P3 | profile picture | [metergames/charge-grid#83](https://github.com/metergames/charge-grid/issues/83) |
| 5 | Mark the profile picture contract as agreed | P3 | agent guidance (documented guidance) | [metergames/charge-grid#84](https://github.com/metergames/charge-grid/issues/84) |

Each item names Team 5 as the reviewing team, gives severity, description, evidence links to exact
lines and acceptance criteria, and has no assignee.

Differences from the course format, recorded honestly:
- **Area names.** The issues used "Contract tests", "Process", "Profile picture" and "Documentation".
  The table above maps them to the course's areas.
- **Evidence.** Evidence is given as line links inside the description, not under a separate
  "Evidence" heading.
- **Milestone link.** The issues are not linked to ChargeGrid's Milestone 4 milestone, because Team 5
  has no permission to set milestones on their repository.
- **Guidance recommendation.** The original issue text did not recommend an update to ChargeGrid's
  own agents. It was added afterwards as a comment on #80 and #82, which suggests the matching check for
  their `code-review.agent.md` (see "Their skills and agents"). Their guidance was not changed by Team 5.

### Summary of each

1. **ChargingSession's copies of the provider contracts were untested.**
   - `ChargingSessionService.Api/Clients/ServiceClients.cs` keeps its own `VehicleSummary` and
     `ConnectorSummary` records, and hard-coded lists of connector type and status names
     (`SharedValues`). A value outside those lists makes the call "unavailable" (503).
   - The client tests (`ServiceClientTests.cs`) only used hand-written JSON. Neither ChargingSession
     test project referenced VehicleService or StationService.
   - Impact: a new value in StationService's `ConnectorStatusDto`, or a renamed field, would break
     starting a session with no failing test. Reservation already had this check
     (`ReservationProviderContractTests`).
2. **No CI.**
   - There was no `.github/workflows` folder. Every test result in their PRs was a local run, and the
     approval on #78 says the .NET suite was not re-run at the final head.
3. **Picture download errors weren't problem details for the real client.**
   - The client fetched the picture with `Accept: image/jpeg, image/png, image/webp` (`apiClient.ts`).
   - The 401 and 403 on that route come from `UseStatusCodePages`
     (`ChargeGridErrorResponseExtensions.cs`). ASP.NET's default problem-details writer only writes
     when `Accept` allows JSON, so those responses fell back to `text/plain`. Their contract says
     every error is problem details.
   - Their test `ErrorOnTheImageRoute_IsAProblemEvenWhenTheClientAcceptsImages` added
     `application/problem+json;q=0.5`, which the client didn't send, and only checked a 404 from the
     controller, which goes through MVC content negotiation instead.
   - Raised as non-blocking in their own #54 review and not fixed. Low impact: the UI reads the
     status, and nothing leaks.
4. **Picture validation made extra full-size copies, and the threat model understated memory.**
   - `SkiaPictureValidator.Validate` always called `Orient`, which allocates a second full-size bitmap
     even when no rotation is needed. `SKImage.FromBitmap` on the mutable decoded bitmap makes a
     third copy.
   - Threat model I3 said a 4096 × 4096 image "takes about 64 MiB to decode". With three copies it is
     about 192 MiB, with no rate limit.
5. **The picture contract still said "proposed".**
   - `profile-picture-contract.md` said "Status: proposed on 2026-11-10" on the final branch, so a
     reader could not tell that D9 to D14 were agreed before the parallel work, as Milestone 4
     requires.

## Code Reviewer agent results

ChargeGrid's Code Reviewer agent reported two findings. Each was checked in the code at `f8c58b3`:

| Agent finding (its severity) | Check | Outcome |
|---|---|---|
| Service addresses accept `http` as well as `https`, and outgoing clients forward the caller's token, so a misconfigured `http` dependency would send the token in plaintext (P1) | Confirmed that the validation accepts both schemes. That's in `ChargingSessionService.Api/Clients/ServiceClientRegistration.cs` (lines 54 to 57), and the same rule is in `ReservationClientExtensions.cs` and the shared `ChargeGridCurrentUserExtensions.cs`. But every documented address is a `localhost` development URL, and their threat model says "the services run locally for this course". Token forwarding between services is a documented decision (TB3) | **Not filed.** The services are only run locally, so there is no deployment where the token crosses a network in plaintext. Team 5's client also calls its API over `http://localhost` in Development. It's recorded here as a requirement for any real deployment: require `https` for service addresses outside Development |
| `sendRequest` in `apiClient.ts` doesn't check that `path` is relative or starts with `/api/`, so a future absolute or `//host` path would send the bearer token to another origin (P2) | Checked every caller (`profileApi`, `pictureApi`, `reservationsApi`, `invoicesApi`, `stationsApi`, `sessionsApi`, `vehiclesApi`). Each one passes a constant `/api/...` path, and ids are wrapped in `encodeURIComponent`. No user input or server value becomes the path | **Not filed.** No current path can reach another origin, and the agent itself describes a *future* risk. That's a hardening suggestion, not a defect |

The agent marked authentication, authorization and ownership, picture limits and privacy, error
responses, secrets, layering and client privacy as clean. That matches the manual review. It did not
report items 1 to 5 above. Items 1 and 3 are exactly the gaps the checks Team 5 added below are
meant to catch.

## Existing-item search

Before filing (2026-11-25), listed every issue on `metergames/charge-grid`, open and closed, with
`gh api "repos/metergames/charge-grid/issues?state=all"`. The closest existing items were #71 and
#73 (error responses must hide internal details) and #58 (validate and store profile pictures). None
covers a consumer contract test, CI, the client's Accept header, decode memory or the contract
status, so no evidence was added to an existing item and no duplicate was filed.

## Candidates considered but not filed

- **Milestone PR #78 merged with open to-dos and no board link.** Its description still asked to add
  the Projects board link and the final validation results. This is submission evidence, not
  behavior, security, tests or guidance, so it was raised in the review notes only.
- **Four issues without an assignee (#58, #60, #65, #69), as noted in the #78 review.** A process gap
  on their board, and the course says the owning team assigns owners. Not filed.
- **One member never reviews a PR.** In the PRs sampled (#54 to #78), every review is by two of the
  three members. The rule that a different member reviews each PR is met, so this is not a finding.
- **Branch name.** They used `milestone-4`, not `feature/milestone-4-security`, and squash merges.
  A naming and process choice, not a finding.
- **Shared audience across six APIs.** Every service accepts the same audience and forwards the
  caller's token, so any ChargeGrid token reaches every service, limited by its scopes. It is a
  documented decision (D7, trust boundary TB3), and each service re-checks scopes and ownership.
  Not filed.
- **Missing ChargingSession and Billing rows in `UserProfileContractTests`.** All four consumers
  use the same shared `AddChargeGridCurrentUser`, which is already covered through Vehicle and
  Reservation. Added as an optional criterion to item 1 instead of its own item.
- **Node engine warning during `npm ci`.** Some test dependencies want Node 24.15 or later, and the
  reviewer had 24.14.1. Everything still installed and passed, and their CI uses Node `^24.15.0`
  (`ci.yml`), so this is the reviewer's environment, not a defect.
- **Client bundle over 500 kB.** `npm run build` warns that the main chunk is 522.89 kB. That is a
  performance hint, not behavior, security, tests or guidance. Not filed.
- **Manual verification without screenshots.** Their two-browser check is written step by step but
  has no screenshots. The course asks for documented manual steps, which they have. Not filed.
- **Token validation, policies, identity from `sub`.** Clean.
  - Issuer, audience, lifetime and signing key are validated in `PostConfigure`. Only RS256 is
    accepted, with one audience and a 1-minute clock skew. Startup fails without `Authority` or
    `ValidAudience`, and `MapInboundClaims = false`.
  - Their tests cover unsigned, other-algorithm, shared-secret, ID-token, not-yet-valid, expired,
    wrong-issuer, wrong-audience, malformed and valid tokens.
  - One policy per scope, a deny-by-default fallback, Auth0 RBAC on, and an endpoint authorization
    matrix.
- **Owner checks.** Every repository lookup needs both the id and the owner, and another owner's
  resource returns 404 (`GetByIdAsync_RequiresBothVehicleIdAndOwnerWithoutTracking` and similar).
  Picture routes are `/api/users/me/picture` only.
- **Secrets and configuration.** Clean. No connection string, password or key in `appsettings*.json`.
  `.env` files are gitignored except `.env.example`, which holds only public Auth0 SPA values. Leak
  tests use fake values only.
- **Profile picture rules.** Clean.
  - Format from the file signature, declared type must match, dimensions read from the header
    before decoding, first frame only, re-encoded.
  - The body is counted while streaming, so an oversized file gets 413 before it is buffered.
  - Reads are `private, no-store` and `nosniff`. The client shows the picture through an object URL
    and never puts a token in a URL.
  - Failed replacement keeps the old picture, and every rule has a test.
- **Layering.** Clean.
  - No `*.Domain` project references EF Core or ASP.NET Core: all six use the plain
    `Microsoft.NET.Sdk` with no package references, and no Domain file has a
    `Microsoft.EntityFrameworkCore` or `Microsoft.AspNetCore` using.
  - Controllers are 24 to 102 lines, delegate to services, and none uses a `DbContext`.
  - The client reaches the services only through `fetch` in `src/api/apiClient.ts`, with relative
    `/api/...` routes, and keeps nothing in `localStorage`, `sessionStorage` or IndexedDB.

## Their skills and agents

Reviewed at `f8c58b3`, including the checks they added after their own Part 2 reviews.

| Agent | Tools | Edit scope | Result |
|---|---|---|---|
| `code-review` | read, search | none ("You review; you never edit.") | Read-only. Clean |
| `planner` | read, search | none | Read-only. Clean |
| `system-review` | read, search | none ("do not edit files") | Read-only. Clean |
| `research` | read, search, web | none | No edit tool. Clean |
| `validator` | read, search, execute | none ("never edits files") | Runs build and tests, no edit tool. Clean |
| `domain-dev` | read, edit, search | `src/*.Domain/` only | Clean |
| `api-service` | read, edit, search, execute | `src/*.Api/` only | Clean |
| `frontend-dev` | read, edit, search, execute | `src/*.Client/` only, HTTP only | Clean |
| `testing` | read, edit, search, execute | `tests/` only | Clean |

- **The `code-review` skill** saves a report only when asked, and says reviewing does not authorize
  edits. It agrees with the read-only agent. Clean.
- **The `code-review-fix` skill** edits code by design, but only for confirmed findings, and does not
  commit or merge. Clean.
- **Instructions against the code.** The checks they added in `f8c58b3` (clock skew, exception
  messages, upload dimensions before decoding, `UserSecretsId` for user-secrets) all match their
  code. No contradiction was found.
- **Missing checks (recommendation only, their guidance was not changed).** Their `code-review`
  agent has no check that a consumer's contract test uses the provider's real response (finding 1),
  or that a test standing in for the client sends the client's real headers (finding 3). These are
  the same checks Team 5 adds below, and were recommended to ChargeGrid in comments on #80 and #82.
- **No agent owns the `src/*.Data` projects.** Data changes go to the developer. That's a role
  choice, not an agent editing outside its layer, so it is not a finding.

## Our guidance change

Compared each confirmed finding with Team 5's `.github/agents/` and `.github/skills/`.

| Finding | Team 5 check missing? | Change |
|---|---|---|
| 1 (consumer copy of a provider contract tested only with hand-written JSON) | Yes. Our `code-review.agent.md` and testing skill say "API tests for endpoint contracts" but never ask whether a consumer is tested against the provider's real response | Bullet D in the Tests checklist of `code-review.agent.md` |
| 3 (a test stands in for the client with headers the client doesn't send) | Yes. Nothing in our agents or skills checks that the request a test sends matches the real client's | Bullet E in the Tests checklist of `code-review.agent.md` |
| 4 (threat model states a cost the code doesn't match) | Yes, and Team 5 had the same defect: Ryan's review of our project found our contract said 500 where the code returned 503 (our #66, fixed in #67). Chloe's bullet C covers `.github` guidance only, not `docs/` | Bullet F in the Architecture checklist of `code-review.agent.md` |
| 2 (no CI) | No. Team 5 already runs `.github/workflows/Ci.yml` on every PR into `main` and the milestone branch | None |
| 5 (contract still marked "proposed") | Considered. The same defect exists in our own repository: `docs/milestone-4/api-contracts.md` still says "Status: proposed, waiting for sign-off". That is a document to update, not a missing review check, so it is listed under Follow-up instead of a guidance change | None; recorded here |

Proposed diff for `.github/agents/code-review.agent.md` (no ChargeGrid names or routes):

```diff
 2. **Architecture**: layer boundary violations, business logic in the wrong layer.
    - When a change touches middleware order, an auth policy or another rule that a `.github` agent, instruction or skill describes, ...
+   - F. When a change touches a status code, limit, header or resource cost that a contract, decision record or threat model in `docs/` states, check that the documented value still matches the code. Report a mismatch.
 ...
 5. **Tests**: new behavior without tests, missing edge cases, flaky patterns.
+   - D. When a service or client keeps its own copy of another service's response shape or allowed values, a contract test feeds it a response produced by the real provider's types and serializer, for every value the provider can send.
+   - E. A test that stands in for the real client sends the same headers the client sends (such as `Accept` and `Content-Type`), and error-shape tests include the framework's own 401 and 403 responses.
```

(The `D.`/`E.`/`F.` labels are only for this record; they are left out of the agent file.)

## Follow-up

ChargeGrid fixed all five items in PR #85 (commit `0b0333f`). Each fix was checked against its
acceptance criteria:

| Item | Fix | Meets the criteria? |
|---|---|---|
| #80 | `ChargingSessionProviderContractTests` serializes the real `VehicleResponse` and `ConnectorResponse` and runs over every value of the provider enums (`Enum.GetValues`), so a new value adds a failing case | Yes |
| #81 | `.github/workflows/ci.yml` runs on pull requests: `dotnet restore`, `build` and `test`, then `npm ci`, `lint`, `test` and `build` | Yes |
| #82 | The client sends `application/problem+json;q=0.5`. `ReadAuthFailure_WithClientAccept_ReturnsProblemDetails` checks the 401 and 403 with the client's exact header | Yes |
| #83 | `Orient` is skipped for `TopLeft`, and the decoded bitmap is made immutable before `SKImage.FromBitmap`. The threat model's I3 and accepted risk 5 now give the higher figure | Yes |
| #84 | The status is "agreed and implemented", with links to the approvals and section 10 updated | Yes |

Team 5 follow-up: update the "proposed" status and the unticked sign-off table in our own
`docs/milestone-4/api-contracts.md` (same defect as item 5).

## Confirmation

Findings confirmed before filing by: Aiden Yaseri, Team 5, on 2026-11-25.

## Submission status

- Branch: `feature/milestone-4-part-2-review` in Team 5's repository.
- Contents: this record and the guidance change above.
- PR: [AidinYaseri/Team-5-Web-Programming#72](https://github.com/AidinYaseri/Team-5-Web-Programming/pull/72), targeting `main`. Keep the branch after merge. (Team 5's repository is hosted on
  GitHub, so the PR is a GitHub pull request; the course page describes an Azure DevOps PR.)
