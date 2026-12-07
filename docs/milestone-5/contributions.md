# Milestone 5 individual contributions (WI-10, #83)

One short paragraph per member, as the Milestone 5 spec asks, to go with each member's contribution slide (slides 11 to 13 of `docs/presentation/milestone-5.pptx`). The same paragraphs are submitted on Léa. Each member writes or confirms their own paragraph.

## Aidin Yaseri

> **Draft written from Aidin's slide and commits. Aidin: change anything that isn't how you'd say it, then delete this line.**

In Milestone 5 I set up the team's names and work items (WI-1), the Aspire AppHost with Keycloak, SQL and the shared projects (WI-2), and the Azure deployment, CI and deployment guide (WI-7). I also split out the Catalog service (PR #91) and redrew the diagrams. The hardest part was Azure for Students: it blocked Azure SQL and only gave us an express environment, so I moved Azure to SQLite and public ingress and wrote down every fix. Next time I'd deploy a simple AppHost to Azure in the first week.

## Darcy Dilio

> **Draft written from Darcy's slide and commits. Darcy: change anything that isn't how you'd say it, then delete this line.**

In Milestone 5 I split out the Users service (WI-4, PR #88), with profiles and pictures on its own SQLite database. I also did the post-deployment smoke check and test evidence on Azure (WI-8) and ran the system a second time from the docs. The hardest part was proving no tests were lost: 364 tests became 451 across six projects, and I had to trace every moved or removed test. Next time I'd hide staff-only buttons behind the staff role from the start, since the smoke check showed adopters can still see them.

## Chloe Copping

In Milestone 5 I split out the Adoptions service (WI-5, PR #89), with its own database, the clients that call Catalog and Users, and its tests. I also moved the client onto service discovery (WI-6, PR #90) and made the deck and demo script (WI-9). The hardest part was approving an adoption across two databases. I made Adoptions update Catalog first and save only if that worked. Next time I'd write the contract tests earlier and try the demo on Azure sooner.
