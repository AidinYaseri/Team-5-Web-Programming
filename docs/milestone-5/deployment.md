# Deploying to Azure Container Apps (WI-7, #80)

The same AppHost that runs locally (`aspire run`) deploys everything to Azure with `aspire deploy` (decision D11). Any team member can do it with these steps. Nothing in this file is a secret.

## What gets created

One resource group, `rg-team5-animal`, in `canadacentral` (allowed by the Azure for Students region policy, D5). The region and resource group are in `src/Animal.AppHost/appsettings.json` (`Azure:Location`, `Azure:ResourceGroup`), so everyone deploys to the same place:

| Resource | What it is | Public? |
|---|---|---|
| `aca-env` | Container Apps environment, its container registry and log workspace (no Aspire dashboard, see Known limitations) | no |
| `keycloak` | Keycloak 26 built from `keycloak/Dockerfile`, 1 replica | **yes**, HTTPS: the browser signs in there |
| `client` | Blazor Server client, 1 replica (sessions are in memory) | **yes**, HTTPS: the entry point |
| `api` | The API (split into Catalog, Users and Adoptions by WI-3 to WI-5), 1 replica, with its database in a SQLite file inside the container | **yes**, HTTPS, but every endpoint needs a token and scope except reading pets and shelters (D10, changed: see below) |

**No Azure SQL.** Our Azure for Students subscription refuses to create Azure SQL servers ("ProvisioningDisabled: Provisioning is restricted in this region" in `canadacentral`, `westus` and `northcentralus`), and the express Container Apps environment it gets can't run a SQL Server container (no TCP ingress). So on Azure the API uses SQLite: it builds the tables and the seed data (2 shelters, 5 pets) when it starts. Locally, `aspire run` still uses SQL Server in a container with the real migrations.

Secrets (the Keycloak client secret, admin password and test user passwords) are Aspire parameters. They are stored as Container App secrets, never in the repository or in an image (D9).

## One-time setup (each member who deploys)

1. The .NET 10 SDK, Docker Desktop (running) and the Aspire CLI (`dotnet tool install --global Aspire.Cli --version 17.0.0`).
2. The Azure CLI, signed in to the Azure for Students subscription:
   ```powershell
   winget install Microsoft.AzureCLI
   az login
   az account show --query "{name:name, state:state}" -o table
   ```
3. Register the resource providers the deployment uses (once per subscription):
   ```powershell
   foreach ($ns in "Microsoft.App","Microsoft.ContainerRegistry","Microsoft.OperationalInsights","Microsoft.ManagedIdentity") { az provider register --namespace $ns }
   ```
4. The four secret parameters, in the AppHost's user-secrets (the same ones `aspire run` uses). This generates random values, so nobody types a weak password or leaves a placeholder in:
   ```powershell
   function New-Secret($n) { -join ((48..57)+(65..90)+(97..122) | Get-Random -Count $n | ForEach-Object {[char]$_}) }
   dotnet user-secrets set "Parameters:keycloak-client-secret" (New-Secret 40) --project src/Animal.AppHost
   dotnet user-secrets set "Parameters:keycloak-admin-password" (New-Secret 20) --project src/Animal.AppHost
   dotnet user-secrets set "Parameters:test-adopter-password" (New-Secret 16) --project src/Animal.AppHost
   dotnet user-secrets set "Parameters:test-staff-password" (New-Secret 16) --project src/Animal.AppHost
   ```
   See them with `dotnet user-secrets list --project src/Animal.AppHost`. Give the `adopter1` and `staff1` passwords to the team privately, never in GitHub, a slide or a screenshot.
5. If `aspire deploy` asks for the tenant and subscription, pick John Abbott College and "Azure for Students". If it asks for a resource group or location, use `rg-team5-animal` and Canada Central.

## Deploy

From the repository root, with Docker Desktop running:

```powershell
aspire deploy --clear-cache
```

`--clear-cache` makes Aspire forget the Azure settings it saved on this computer from an earlier attempt (`%USERPROFILE%\.aspire\deployments\`). Without it, a wrong region picked once keeps being reused without asking. The line `Creating resource group rg-team5-animal in canadacentral...` (or "already exists") near the top confirms it is going to the right place.

It builds the container images, pushes them to the environment's registry, creates the Azure resources and starts the apps. The first run takes several minutes. When it finishes, it prints the public URLs of `client` and `keycloak`.

Save the end of the output (from the step summary down) as evidence in `docs/milestone-5/evidence/deploy-output.txt`. Leave out the tenant and subscription lines, and replace any subscription id with `xxxx`.

## Check it

1. Open the `client` URL in a private browser window. The pets page loads.
2. Sign in as `adopter1`: the browser goes to `https://keycloak.<domain>` and comes back signed in.
3. The API answers only what is public anyway: `https://api.<domain>/api/pets` returns the pets, `https://api.<domain>/api/users/me` returns 401 without a token.
4. Sign in as `adopter1`, save the profile once (the Azure database starts empty), apply for a pet and see the notification. Sign in as `staff1` and approve it.
5. Evidence (resources, container apps and URLs, registry images, HTTP checks), written to `docs/milestone-5/evidence/` without any id or secret:
   ```powershell
   powershell -ExecutionPolicy Bypass -File docs/milestone-5/evidence/collect-evidence.ps1
   ```
   Read the files before committing them.

## Known limitations

- Keycloak runs in dev mode with its own in-memory database. A restart re-imports the realm (same client secret and test passwords, because they come from parameters), but signed-in sessions end.
- Client sign-in sessions are in memory, so the client runs exactly one replica.
- No Aspire dashboard on Azure. Azure for Students creates an "express" Container Apps environment, and express environments can't host the dashboard component (`ExpressEnvironmentResourceNotSupported`). Health and logs are checked in the Azure portal (each Container App's Log stream and Revisions) or with `az containerapp logs show -g rg-team5-animal -n <app>`.
- Without the ".NET runtime" option, the client's data protection keys live in its own container, so a restart of the client signs everyone out (the same as its in-memory sessions).
- The API's SQLite file lives in its container. If the API restarts or is redeployed, the data goes back to the seed data (users are created again on their next sign-in). Fine for the demo; don't redeploy between preparing the demo data and presenting it.

## Tear down

After the demo, unless the teacher asks to keep it running:

```powershell
az group delete --name rg-team5-animal --yes --no-wait
```

This deletes every resource in the group. Check afterwards with `az group exists --name rg-team5-animal` (it prints `false` once the deletion has finished).

## Problems we hit (and the fix)

| Error | Cause | Fix |
|---|---|---|
| `RequestDisallowedByAzure ... best available regions` | Deployed to Canada East, which the student policy blocks. Aspire had cached that choice | `aspire deploy --clear-cache`, region from `appsettings.json` |
| `ExpressEnvironmentResourceNotSupported: 'DotNetComponent'` | The Aspire dashboard can't run in an express environment | `.WithDashboard(false)` on `aca-env` |
| `ExpressDotnetRuntimeNotSupported` for `client` | Aspire turns on the ".NET runtime" option (shared data protection keys) for .NET apps; express environments refuse it | `NoDotnetRuntimeSettings` in the AppHost removes it from `api` and `client` |
| Keycloak: `App replicas are not ready` (503) | Keycloak got the default 0.5 CPU / 1 GiB and was too slow to start for the default health checks | 1 CPU / 2 GiB and a 5-minute startup probe on port 8080 |
| (found before it happened) sign-in turned off on Azure | `Authentication:ClientId` was only in the client's `appsettings.Development.json`, and Azure runs in Production | The AppHost sets `Authentication__ClientId` |
| (found before it happened) every API call 401 on Azure | The API's `appsettings.json` has the placeholder audience `api://animal-api` | The AppHost sets `Authentication__Audience=animal-api` |
| `ProvisioningDisabled: Provisioning is restricted in this region` (SQL) in `canadacentral`, `westus`, then `northcentralus` | Our Azure for Students subscription can't create Azure SQL | On Azure the API uses SQLite in its container (see "What gets created") |
| Client: "Can't reach the API" (SSL error in the client log) | In an express environment all apps share one Azure proxy whose certificate covers `*.<domain>` only. The internal address `api.internal.<domain>` is one level deeper, so its certificate doesn't match, and plain HTTP isn't allowed | The API gets public HTTPS ingress and the client calls `https://api.<domain>/`. The API still checks the token and scope on every protected endpoint |
| Bicep download timed out | The Azure CLI downloads Bicep on first use | `az bicep install` once, then `az config set bicep.check_version=False` |

## Deployment log

| Date | Who | What | Result |
|---|---|---|---|
| 2026-12-04 | Aiden | Trial deploy (current API, client, Keycloak) | Success after the fixes in "Problems we hit". Pets, shelters, sign-in, apply, notification and staff approval work on Azure |
| | | Full deploy (Catalog, Users, Adoptions) | |
| | (second member) | Redeploy using only this guide | |
