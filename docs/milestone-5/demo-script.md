# Milestone 5 demo script (WI-9, #82)

The live demo of the Azure deployment. **Target 6:00, hard stop 7:00.** It runs right after the slides (8 to 10 minutes, `docs/presentation/milestone-5.pptx`). Every member drives one part. Nothing in this file is a secret: the `adopter1` and `staff1` passwords are shared privately between members and are never typed where the screen is shared with the address bar or a password field visible (see §6).

## 1. Who drives what

| Part | Driver | Time | What the audience sees |
|---|---|---|---|
| A. The deployment is live | **Aidin** (WI-7) | 0:00 to 1:15 | Public HTTPS client, the three services healthy, protected endpoints refuse a request without a token |
| B. The adopter journey | **Chloe** (WI-5, WI-6) | 1:15 to 3:30 | Sign in through Keycloak, browse, apply, the notification written by Adoptions |
| C. Staff, cross-service rules and an edge case | **Darcy** (WI-3, WI-4, WI-8) | 3:30 to 5:30 | Approve: Adoptions tells Catalog and the pet turns **Adopted**; deleting a pet with a pending application is refused (409) |
| D. Close | **Chloe** | 5:30 to 6:00 | What was shown, the fallback recording, the teardown |

### Slides and talking time

Slide timings are in each slide's speaker notes. The split keeps everyone at about five minutes in total.

| Member | Slides | Slides time | Demo time | Total |
|---|---|---|---|---|
| Aidin | 3 Architecture, 5 Aspire composition, 6 Delivery, 10 Lessons learned, 11 own contribution | 3:45 | 1:15 (part A) | 5:00 |
| Darcy | 4 Service boundaries (catalog and users), 7 Security, 8 Quality, 12 own contribution | 2:45 | 2:00 (part C) | 4:45 |
| Chloe | 1 Title, 2 Problem and scope, 4 Service boundaries (adoptions), 9 Demo script, 13 own contribution, 14 Questions | 2:25 | 2:45 (parts B and D) | 5:10 |
| **Team** | 14 slides | **8:55** (target 8 to 10) | **6:00** (target 5 to 7) | 14:55 |

One laptop drives the whole demo (the demo machine). Drivers swap seats at each part, or one person types while the driver narrates, as long as the narrator is the listed driver.

## 2. URLs

The live deployment from WI-7 (`deployment.md`) and WI-8 (`verification.md`). Check them again the morning of the demo: a redeploy keeps the domain, but if the environment was recreated the `mangobay-e19b5e46` part changes.

| Resource | URL |
|---|---|
| `client` (entry point) | https://client.mangobay-e19b5e46.canadacentral.azurecontainerapps.io |
| `keycloak` | https://keycloak.mangobay-e19b5e46.canadacentral.azurecontainerapps.io |
| `catalog` health | https://catalog.mangobay-e19b5e46.canadacentral.azurecontainerapps.io/health |
| `users` health | https://users.mangobay-e19b5e46.canadacentral.azurecontainerapps.io/health |
| `adoptions` health | https://adoptions.mangobay-e19b5e46.canadacentral.azurecontainerapps.io/health |
| `users` without a token | https://users.mangobay-e19b5e46.canadacentral.azurecontainerapps.io/api/users/me |
| `adoptions` without a token | https://adoptions.mangobay-e19b5e46.canadacentral.azurecontainerapps.io/api/notifications |
| Azure resource list (no subscription id) | https://github.com/AidinYaseri/Team-5-Web-Programming/blob/feature/milestone-5-aspire-azure/docs/milestone-5/evidence/azure-resources.txt |

Open them as tabs in this order before the demo starts (§3), so nobody types a URL live.

## 3. Pre-flight (T-30 minutes, Aidin and Darcy)

| # | Check | Expected |
|---|---|---|
| P1 | Every URL in §2 opens in a **private** window | client pets page; `Healthy` three times; 401 twice; the resource list |
| P2 | Demo data (Catalog, `GET catalog/api/pets`) | **Biscuit** is Available and has no application. **Pepper** has a pending application (needed for part C's 409). See §7 if not |
| P3 | Sign in as `adopter1`, open **My profile** | The profile is saved (the Users database is empty after a restart; if it is, save the display name once). Sign out again |
| P4 | Sign in as `staff1`, open **Review applications** | Only the expected pending applications (Pepper, Luna); none for Biscuit. Sign out again |
| P5 | Browser | Private window, zoom 125 %, bookmarks bar hidden, password manager prompts off, no other tabs, notifications muted |
| P6 | Fallback | The fallback recording (§8) opens from the team's shared drive on a **second** device |
| P7 | Do **not** redeploy | A redeploy resets every SQLite database to the seed data and signs everyone out (`deployment.md`, Known limitations) |

## 4. Steps

### A. The deployment is live (Aidin, 0:00 to 1:15)

| Clock | Action | Expected result | Say |
|---|---|---|---|
| 0:00 | Show the `client` tab, point at the padlock and the `azurecontainerapps.io` address | Pets page over HTTPS, five pets, nav shows **Sign in** | "Everything you see runs from the same AppHost we use locally, deployed with one `aspire deploy`." |
| 0:20 | Switch to the three `/health` tabs | `Healthy` on `catalog`, `users`, `adoptions` | "Three services, each with its own database and its own health check from ServiceDefaults." |
| 0:40 | Switch to the two no-token tabs | Blank page, status **401** (show it with F12 → Network if asked) | "The APIs are reachable because Azure for Students only gives us an express environment, but every protected endpoint still refuses a request without a valid Keycloak token." |
| 0:55 | Switch to the resource list tab (`evidence/azure-resources.txt` on GitHub) | `rg-team5-animal` in canadacentral: five container apps, the `aca-env` environment, its container registry, managed identity and log workspace | "This is everything in our resource group, collected with the subscription id removed. Deleting the group after the demo removes all of it." |
| 1:10 | Back to the `client` tab, hand over | | "Chloe will use it as an adopter." |

### B. The adopter journey (Chloe, 1:15 to 3:30)

| Clock | Action | Expected result | Say |
|---|---|---|---|
| 1:15 | Click **Sign in** | Browser goes to `keycloak.<domain>`, realm `animal`, "Sign in to your account" | "Sign-in is authorization code with PKCE. The token stays on the client's server; the browser only gets a session cookie." |
| 1:30 | Sign in as `adopter1` (password typed with the screen share paused, or the window moved off the projector, §6) | Back on `/pets`, nav shows **Sign out**, **My applications**, **Notifications** | |
| 1:50 | Open **Biscuit** (`/pets/1`) | Dog / Beagle / 3 / **Available** / Shelter 1, with **Book a visit** and **Apply to adopt** | "This page is Catalog's data." |
| 2:10 | Click **Apply to adopt** | "Your application for Biscuit was sent." | "Adoptions checked the pet with Catalog and who I am with Users, forwarding my own token, before saving anything." |
| 2:35 | Open **Notifications** | "We received your application to adopt Biscuit." at the top | "Notifications are written by the adoption workflow, so they live in the Adoptions database." |
| 3:00 | Open **My applications** | Biscuit, **Pending** | |
| 3:15 | Click **Sign out**, hand over | Back on `/`, nav shows **Sign in** | "Darcy will review it as staff." |

### C. Staff, cross-service rules and an edge case (Darcy, 3:30 to 5:30)

| Clock | Action | Expected result | Say |
|---|---|---|---|
| 3:30 | **Sign in** as `staff1` (§6) | Signed in, nav shows **Review applications** | "Staff tokens carry the `staff` role and the review scope; every service checks both itself." |
| 3:50 | Open **Review applications** | Biscuit's application from `adopter1` is listed (Pepper and Luna too) | |
| 4:05 | Click **Approve** on Biscuit | The application leaves the pending list | "Approving calls Catalog first, with my staff token, to mark the pet unavailable, and only then saves the approval." |
| 4:25 | Open **Pets** | Biscuit now shows **Adopted** | "That status change crossed two services and two databases." |
| 4:45 | Open **Pepper** (`/pets/4`), click **Delete**, then **Confirm delete** | Refused: "Pet 4 can't be deleted because it has an open adoption application." (or "This action conflicts with the current information."), Pepper is still listed | "Catalog asks Adoptions before deleting a pet. A pending application blocks it, a 409, so nothing is lost." |
| 5:15 | Click **Sign out**, hand over | Back on `/` | |

### D. Close (Chloe, 5:30 to 6:00)

| Clock | Action | Say |
|---|---|---|
| 5:30 | Back to the slides, Questions slide | "Two services wrote to two databases for one approval, every request carried a token, and nothing on screen was a secret. The resource group is deleted after the demo with one command. Questions?" |

## 5. Cut list (if behind)

Cut in this order and keep going:

1. Part A's no-token tabs (0:40): say it instead, the evidence is in `evidence/http-checks.txt`. Saves 20 s.
2. Part B's **My applications** (3:00). Saves 15 s.
3. Part C's Pepper delete (4:45): point at `verification.md` §3 and `deployment.md` "Check it" step 5. Saves 30 s.

At 6:45, whatever is left, go straight to part D.

## 6. Secrets on screen

- Never show a password field being typed in on the projector. Either pause the screen share or move the browser window to the laptop screen while typing, then bring it back.
- Never open the Azure portal on the projector during the demo: the resource group overview shows the subscription id. Show the resource list from `evidence/azure-resources.txt` instead (part A, 0:55): it was collected with the id removed.
- Never open `dotnet user-secrets list`, the AppHost's user-secrets folder, or a Container App's **Secrets** blade.
- F12 → Network is fine for showing a status code. Don't open a request's headers: the client's server keeps the token, but a cookie value is still a session key.

## 7. If something goes wrong

| Problem | Do this |
|---|---|
| A page doesn't load, 503 or a spinner over 10 s | Say "this is what the fallback is for", play the recording (§8) on the second device from the same part, keep narrating |
| Signed out unexpectedly (Keycloak or the client restarted, sessions are in memory) | Sign in again; if the data is gone too, switch to the recording |
| Biscuit is already Adopted or already has an application (the demo was rehearsed against Azure) | Before the demo, `staff1` adds a pet with **Add a pet** (`/pets/new`; name **Clover**, Rabbit, Available, Shelter 1) and part B uses Clover instead |
| Pepper has no pending application any more | Before the demo, `adopter1` applies for Pepper, so part C's 409 still has something to refuse |
| Approve fails with a service error | Say why it is safe (Catalog is called first, nothing is saved on failure, `decisions.md` D4), then play part C of the recording |

## 8. Fallback recording

A short screen recording (about 2 to 3 minutes, no sound needed) of parts B and C against the live Azure deployment, recorded by Chloe after a successful rehearsal.

- Record with the Xbox Game Bar (Win + Alt + R) or OBS, browser window only, at 1280×720 or more.
- Before recording: private window, no bookmarks bar, password manager off. Pause recording while typing each password, so no password field with typing is captured.
- Watch the whole file once before sharing it: no password, token, cookie value, subscription id or Azure portal page.
- **Keep it off the demo machine and out of the repository:** upload it to the team's shared drive and download it to a second device (a phone or another laptop) before the demo. Write where it is in §9.

## 9. Rehearsal log

Rehearse once with a stopwatch, slides then demo, every member driving their own part. Fill this in afterwards.

| Date | Slides time (target 8 to 10 min) | Demo time (target 5 to 7 min) | Part A | Part B | Part C | Part D | Notes / what was cut |
|---|---|---|---|---|---|---|---|
| 2026-12-07| 8:55 | 6:00 | 1:15 Aidin | 2:15 Chloe | 2:00 Darcy | 0:30 Chloe | Cut list in section 5 if behind |
| | | | | | | | |

| Fallback recording | |
|---|---|
| Recorded on |Chloe's laptop |
| Length |1:58min|
| Stored at (shared drive, not the demo machine) | Google Drive|
| Checked for secrets by |Aidin|
