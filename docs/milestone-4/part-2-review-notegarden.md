# Milestone 4 Part 2: NoteGarden review — Chloe Copping

Date: 2026-11-29. Reviewing team: Team 5. Reviewed team: NoteGarden.

Repository: https://dev.azure.com/2477548/2477548/_git/NoteGarden

Reviewed branch: `feature/milestone-4-security` at
`555c9cbf9d36b2b0e5d13f5dfea64a0548ffdaa3`. That branch is merged into NoteGarden's `master`. The
three guidance-only commits added on `master` afterwards (`f074c89`, `a6e50d4`, `f65c92a`, up to
`master` at `f65c92a0a91b047a658ebaefaa9ba0c4824b4bb3`) were also reviewed, because they change the
team's skills and agents. The code is identical on both.

Status: [N] findings confirmed by [your name] and filed (or handed to NoteGarden to file) as listed
below. Code tracing and command runs were done with an AI assistant; [your name] reviewed each
finding's evidence and made the filing decision.

## Method

1. Before reading code, read NoteGarden's:
   - startup guide (`Docs/RunningLocally.md`)
   - architecture notes (`Docs/Milestone3/README.md`)
   - threat model (`Docs/Milestone4/Security.md`)
   - Milestone 4 evidence pack (`Docs/Milestone4/README.md`)
   - configuration audit (`Docs/Milestone4/ConfigurationAudit.md`)
2. Inspected the implementation and tests against the Milestone 3 layering rules and the Milestone 4
   security requirements:
   - JWT setup and scope policies in all eight APIs
   - the rate limiter and token forwarding in ServiceDefaults
   - User profile and profile-picture controllers, services and image validation
   - owner checks in every service
   - Domain project references
   - committed configuration and the Keycloak realm file
   - the React client's token storage and sign-in return path
3. Reviewed every file in NoteGarden's `.github/agents/`, the new `security-surface-parity` skill,
   and the API instructions and pipeline template in `.github/instructions/api.instructions.md`.
   For each agent, checked its tool list, its edit-scope constraint, and whether its instructions
   match the code.
4. Ran NoteGarden's own read-only **Code Reviewer** agent (`.github/agents/code-review.agent.md`)
   in VS Code Copilot Chat on [date], on `feature/milestone-4-security`, with the security files
   listed in the prompt and an instruction to report in chat only. It reported 2 P1, 3 P2 and 1 P3.
   Each one was checked in the code before use (see "Code Reviewer agent results" below). The
   course's Project Review skill (`.github/skills/project-review/SKILL.md`) is not present in either
   repository, so it was not used.
5. Confirmed each candidate in a file, a test or a command, and discarded anything that could not be
   grounded.
6. The review was read-only. A clean copy of the reviewed code was exported with `git archive` outside
   NoteGarden's checkout and built there. No file in NoteGarden's repository was changed, and no
   commit, push or pull request was made there.

## Startup and commands

Run on Windows 11 with .NET SDK 10.0.401 and Node 24.19.0, from the exported copy.

| Command | Result |
|---|---|
| `dotnet build NoteGarden.slnx --nologo` | **Passed, 0 warnings, 0 errors** (matches their evidence) |
| `dotnet test NoteGarden.slnx --nologo --no-build` | 12 test assemblies passed (2 skips: the opt-in SQL Server migration tests their docs describe). `NoteGarden.GardenPlant.IntegrationTests` failed 34/34, and some assemblies reported no result |
| `dotnet test tests/NoteGarden.GardenPlant.IntegrationTests --no-build` | Every failure is `FileLoadException: … NoteGarden.GardenPlant.Domain.dll. An Application Control policy has blocked this file. (0x800711C7)` |
| Reproduction program for Finding 1 (`dotnet run`) | Blocked by the same Windows Application Control policy before it ran |

- **Test failures are environmental.** Windows Application Control on the reviewer's machine blocks
  newly built unsigned assemblies. These failures are not NoteGarden defects and are not filed. The
  control was left on deliberately rather than weakened to make the project run.
- **Their test run was not fully reproduced.** NoteGarden records 793 passed, 0 failed, 3 skipped;
  for the reason above, that could not be fully reproduced here.
- **The app itself was not started.** The startup guide runs the AppHost (Aspire with Keycloak and
  SQL Server containers) plus the Vite client. Those steps were not attempted, so no live sign-in,
  upload or cross-device check was made by the reviewer.
- **Client checks were not rerun.** That covers `npm ci`, `npm test`, typecheck, lint and build.

## Findings filed

| # | Title | Severity | Area | Work item |
|---|---|---|---|---|
| 1 | Refuse WebP files whose extended header or animation frames exceed the documented limits | P2 | profile picture | [link or "draft handed to NoteGarden"] |
| 2 | Align the API agent and API instructions with the per-user rate limiter, and test the partition | P2 | agent guidance | [link or "draft handed to NoteGarden"] |
| 3 | Make every code-review agent and skill read-only and consistent | P2 | agent guidance | [link or "draft handed to NoteGarden"] |
| 4 | Answer a completion of another owner's task or schedule exactly like an unknown id | P3 | authorization | [link or "draft handed to NoteGarden"] |
| 5 | Rename the security-surface-parity skill file so Copilot loads it | P3 | agent guidance | [link or "draft handed to NoteGarden"] |
| 6 | Cover the local password-grant client in the threat model and the realm test | P3 | authentication | [link or "draft handed to NoteGarden"] |
| — | Evidence added to existing AB#64 (framework `InvalidOperationException` messages returned as `409`) | P3 | secrets | [AB#64 comment link, or new item link if AB#64 covered guidance only] |

The full work-item text (description, evidence, acceptance criteria) is in the drafts given to
NoteGarden. Each item names Team 5 as the reviewing team, links Milestone 4: Security, and has no
assignee.

### Summary of each

1. **WebP structure check skips extended and animation chunks.**
   - `ImageSignature.IsWellFormedWebP` validates only `VP8 `/`VP8L` chunks. A file with a `VP8X`
     header (animation flag, or a canvas up to 16,777,216² pixels) plus one valid `VP8 ` chunk passes.
   - Security.md U1 says animated WebP is refused, and §4 says an accepted picture declares at most
     40 Mpx. (U4 lists the PNG, JPEG, VP8 and VP8L headers it caps and does not name `VP8X`.)
   - The only related test is a `VP8X`-only file (`ImageSignatureTests.cs:146`), and no test uses a
     lossy `VP8 ` chunk, so U4's VP8 cap is untested.
   - Confirmed by code trace and reported independently by NoteGarden's Code Reviewer agent; the
     runtime check was blocked as described above.
2. **Guidance contradicts the rate-limiter order.**
   - The code runs authentication before the limiter so the limit is per `sub`.
   - `api-service.agent.md:36` and `api.instructions.md:189–199` say the opposite and describe a named
     policy the code does not use.
   - Following them would put every browser user in one IP bucket, behind the Vite proxy.
   - No test checks that one user's throttle leaves another user unaffected.
3. **A second review agent and the code-review skill are not read-only and skip security.**
   - `code-reviewer.agent.md` has malformed frontmatter, no tool restriction, and writes a report file.
     It requires FluentAssertions/Moq, and has no security checks.
   - The `code-review` skill (`SKILL.md:84–90`) runs tests and saves a report file, and its security
     list omits authorization and ownership.
   - Both contradict the read-only `code-review.agent.md`.
4. **Completion routes reveal another owner's record.**
   - `CompleteCareTaskAsync` and `CompleteWateringScheduleAsync` return
     `Garden plant {id} was not found.` for another owner's existing record, but
     `… {taskId} was not found.` for an unknown id.
   - Security.md Z1/Z4 require the same answer, and the ownership tests assert the status only.
   - Low impact, because the ids are GUIDs.
5. **Skill file misnamed.**
   - `.github/skills/security-surface-parity/SKILLS.md` should be `SKILL.md`.
   - Every other skill uses that name, and Copilot loads only that name.
   - Filed because the skill does not load, not as a naming preference.
6. **Local password-grant client is outside the threat model and the realm test.**
   - `notegarden-dev` allows the password grant with every API scope.
   - Security.md A4 covers only `notegarden-spa`, and `realm.test.ts` checks only that client.
   - Kept at P3 because `RunningLocally.md` documents the dev client as local-only.

## Code Reviewer agent results

NoteGarden's Code Reviewer agent reported six items. Each was checked in the code:

| Agent finding (its severity) | Check | Outcome |
|---|---|---|
| WebP parser accepts animation and ignores `VP8X` canvas (P1) | Confirmed in `ImageSignature.cs:212–239` and `ImageSignatureTests.cs:146`. The agent's statement that Security.md bounds "container/extended headers" came from the prompt wording: U4 lists PNG IHDR, JPEG frame, VP8 and VP8L only, while §4 ("at most 40 Mpx declared") and U1 ("animated WebP refused") are what the code breaks | Finding 1, kept at P2: the picture is owner-only and never decoded on the server |
| Committed realm enables the password grant (P1) | Confirmed for `notegarden-dev` (`notegarden-realm.json:320`). Security.md A4 claims "password grants are disabled" for `notegarden-spa` only, and RunningLocally.md documents the dev client as local-only | Finding 6 at P3, not P1 |
| Ownership tests don't compare denied and missing bodies (P2) | Confirmed: e.g. `UserOwnershipTests.cs:33–40` checks status and content type only. The read bodies currently match (each echoes the requested id); the completion routes are where they actually differ | Added to Finding 4's acceptance criteria |
| Not every declared image dimension is tested (P2) | Confirmed in part: no test uses a lossy `VP8 ` chunk, so U4's VP8 cap is untested. PNG, JPEG and VP8L over-cap tests exist | Added to Finding 1's acceptance criteria |
| `code-review` skill contradicts the read-only review agent (P2) | Confirmed in `.github/skills/code-review/SKILL.md:84–90` | Merged into Finding 3 |
| Dev client's password grant not clearly local-only (P3) | Same issue as the realm item | Merged into Finding 6 |

The agent marked middleware order clean. That is true for the code, but it did not check the API
agent and instructions that contradict it (Finding 2). It did not report Findings 4 or 5, or the
AB#64 evidence; those stand from the manual review.

## Existing-item search

[Fill in after checking NoteGarden's board: the query you used, the date, and what you found.]

AB#64 and AB#65 already exist (referenced in commit `f65c92a`). The error-message evidence above was
attached to AB#64 rather than filed as a duplicate.

## Candidates considered but not filed

- **Open redirect through the sign-in return path.**
  - `takeReturnTo` (`src/auth/session.ts:93–103`) accepts any value starting with `/`, including a
    protocol-relative `//host/...`, and `CallbackPage` passes it to React Router's `navigate`.
  - Not confirmed: in a browser, `history.replaceState` with a cross-origin URL throws rather than
    navigating, so the likely result is an error state, not a redirect.
  - Recorded as a hardening suggestion only.
- **Password grant as a P1 vulnerability.** The Code Reviewer agent rated `notegarden-dev` P1.
  Not filed at that level: the dev client is documented as local-only, the realm has no users or
  passwords, and A5 already accepts the local realm's weaker settings. The documentation and test
  gap is filed as Finding 6 (P3).
- **Agent edit scopes.** Clean.
  - Domain, Data, API, Frontend and Testing agents each restrict edits to their own folders.
  - `system-reviewer` is read-only.
  - `research-agent` has shell and web tools but no edit tool, and is not a layer agent.
- **Stale Milestone 3 gap list.** `Docs/Milestone3/README.md` §7 still says User endpoints are
  scope-only. Security.md §12 records that AB#53 closed this. The Milestone 3 page is historical, so
  this is not filed.
- **JWT validation, scope policies, identity from `sub`.** Clean.
  - Every API sets Authority, Audience and `MapInboundClaims = false`.
  - Every action names a `.read`/`.write` policy.
  - No route takes a client-supplied user id.
- **Owner checks across services.** Reads, lists and writes in Garden, GardenPlant, Weather,
  CarePlan, CareTask and WateringSchedule all check the parent through the typed client with the
  caller's token.
- **Secrets and configuration.** No password, key or credentialed connection string in
  `appsettings*.json`, launch profiles, the realm file or `.env.example`. This matches their
  configuration audit.
- **Layering.** Clean.
  - No `*.Domain` project references EF Core or ASP.NET Core.
  - Controllers delegate to services.
  - The client calls the APIs over HTTP only.
- **Picture size, headers and ownership.** Clean.
  - Body cap, `maxBytes + 1` read, `private, no-store`, `nosniff` and the sandbox CSP are implemented
    and tested.
  - Picture routes resolve the owner from `sub`.
  - The cross-device claim rests on their automated journey test; it was not live-tested here.
- **APNG accepted.** Animated PNG passes, but no document claims PNG animation is refused, and frame
  sizes are bounded by the capped IHDR. Not a finding.
- **Unverified email provisions a new profile.** Registration is disabled in the realm, so only an
  administrator-created account could claim an email first. Not filed.
- **Accepted risks** (EXIF kept, 403 → 503, shared plant catalog, local Keycloak brute force,
  unencrypted local SQL). Documented with compensating controls in Security.md §11. Not
  re-filed.

## Our guidance change

Compared each confirmed finding with Team 5's `.github/agents/` and `.github/skills/`.

| Finding | Team 5 check missing? | Change |
|---|---|---|
| 1 (WebP container fields not bounded) | Yes. `code-review.agent.md` says "unvalidated input" but has no upload-limit check | Bullet A in the Security checklist of `code-review.agent.md` |
| 4 (denied record answers differently from a missing one) | Yes. No check that tests assert the response body for denied access | Bullet B in the Security checklist of `code-review.agent.md` |
| 2, 3, 5 (guidance contradicts the code, or is not loaded) | Yes. Our review agent never checks that `.github` guidance still matches the code it describes | Bullet C in the Architecture checklist of `code-review.agent.md` |
| 5 (skill file not loadable) | Yes, same class of defect in our own repo: `.github/skills/testing/SKILL.md` has no `name`/`description` frontmatter | Add the frontmatter to our testing skill |
| 3 (review agent and skill not read-only) | No. Team 5 has one review agent, already read-only (`tools: [read, search]`), and no code-review skill | None |
| 2 (rate-limiter order) | No contradiction to fix. Our API agent gives no pipeline order | None beyond bullet C |
| 6 (identity-provider client not in threat model or test) | Considered. Bullet C covers guidance drift, but not identity-provider client settings. A single P3 documentation gap did not justify another checklist item | None; recorded here |
| AB#64 evidence | Not added. Copying NoteGarden's rule wording would mirror their guidance rather than close a gap we demonstrated in our own code | None. Considered and recorded here |

Proposed diff for `.github/agents/code-review.agent.md` (no NoteGarden names or routes):

```diff
 2. **Architecture**: layer boundary violations, business logic in the wrong layer.
+   - C. When a change touches middleware order, an auth policy or another rule that a `.github` agent, instruction or skill describes, check that the guidance still matches the code and that each guidance file has the name and frontmatter Copilot needs to load it. Report a mismatch.
 3. **Security**: missing authorization, injection risks, secrets in code, unvalidated input, over-exposed data.
+   - A. Uploads: every size or dimension field the format can declare, including container, extended-header and animation-frame fields, is bounded before the file is accepted, and each format the threat model says is refused has a test proving it is refused.
+   - B. A resource the caller may not access answers with the same status and body as one that does not exist; tests assert the response body, not only the status.
```

(The `A.`/`B.`/`C.` labels are only for this record; leave them out of the agent file.)

Proposed diff for `.github/skills/testing/SKILL.md`:

```diff
+---
+name: testing
+description: "Consistent testing approach for domain, persistence, API and Blazor UI changes. Use when adding or changing behavior that needs unit, integration, API or UI tests."
+---
+
 # Testing Skill
```

## Confirmation

Findings confirmed before filing by: [your name], Team 5, on [date].

## Submission status

- Branch: `feature/milestone-4-part-2-review` in Team 5's repository, created from `main` at
  `f56395b`.
- Contents: this record and the guidance changes above.
- PR: [PR link], targeting `main`. Keep the branch after merge. (Team 5's repository is hosted on
  GitHub, so the PR is a GitHub pull request; the course page describes an Azure DevOps PR.)
