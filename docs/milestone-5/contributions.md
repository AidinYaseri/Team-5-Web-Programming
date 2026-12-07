# Individual contributions (WI-10, #83)

One short paragraph per member, each written by that member about their own work and experience. The matching slides are 11 to 13 in `docs/presentation/milestone-5.pptx`.

## Aidin Yaseri

I owned the platform side of Milestone 5. I wrote the decisions (D1 to D13) and the ten work items (#74), built the Aspire AppHost, the Keycloak image with the realm baked in and the shared projects for security and contracts (#75), and deployed everything to Azure Container Apps with the CI, the deployment guide and the evidence (#80). Darcy started the Catalog service and I finished it and removed the old API (#76, PR #91). I also merged and wired Darcy's Users service into the AppHost (#88). The hardest part was Azure for Students: it blocked Azure SQL in three regions and gave us an express environment with no dashboard and no internal HTTPS, so I moved each service to SQLite on Azure and made the APIs public while keeping every endpoint token-protected. I learned that production is its own configuration, since settings that only lived in the Development files broke on Azure. Next time I would deploy a hello-world AppHost in the first week to find the platform limits early, and I would open a PR for every change instead of pushing some of mine directly. I used an AI assistant to help write, debug and document the code; I reviewed, tested, committed and deployed all of it myself.

## Darcy Dilio

_To be written by Darcy._

## Chloe Copping

_To be written by Chloe._
