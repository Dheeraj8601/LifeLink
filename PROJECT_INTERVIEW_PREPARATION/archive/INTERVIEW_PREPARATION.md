# Interview preparation

## Two-minute explanation

LifeLink coordinates blood requests across requester, donor and administrator experiences. A React SPA calls an ASP.NET Core API, which coordinates domain rules and SQL Server persistence through EF Core repositories. When a requester searches for donors, SQL applies eligibility and geographic filters, orders by distance and returns a page. Donors can respond to an open request or accept a targeted invitation. Both paths check conflicting commitments. A donation contributes to fulfillment after two-party confirmation, and the same transaction updates completion state and the donor's cooldown. Hangfire handles donor fan-out and recurring expiration, and SignalR pushes user-specific events backed by a persisted inbox.

The main design decision was to keep participation, donation confirmation and request fulfillment as separate states. That prevented an accepted response alone from counting toward the requested units. The main scaling considerations are request-to-job handoff reliability, query plans at realistic data sizes, and SignalR and cache behavior across multiple instances. The deployment configuration lives on a separate branch, so I can discuss the pipeline and infrastructure settings at the source level and only claim live results with run evidence.

## Likely questions

| Question | Answer outline and source |
|---|---|
| Why four layers? | API owns transport/composition, Application orchestrates, Domain owns rules, Infrastructure implements persistence/integrations. Repositories and fakes let service tests isolate branching. [Projects](../../LifeLink.slnx), [startup](../../LifeLink.Api/Program.cs) |
| How do you avoid two simultaneous commitments? | Explain the donor lock and active-commitment check shared across response and invitation acceptance. Explain transaction scope and SQL Server locking. Real SQL contention behavior still needs independent measurement. [Responses](../../LifeLink.Application/Services/RequestResponseService.cs#L257), [invitations](../../LifeLink.Application/Services/DonorInvitationService.cs#L253) |
| What is your most important state invariant? | Accepted intent and completed donation differ. Confirm/dispute handling and confirmed counts drive fulfillment, with cooldown updated after completion. [DonationService](../../LifeLink.Application/Services/DonationService.cs#L163) |
| Why filter distance in SQL? | SQL Server `geography` and NetTopologySuite let the query constrain and order candidates before paging. Explain coordinates, SRID, metres versus kilometres and deterministic tie-breaking. Validate actual index use via execution plan. [DonorRepository](../../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L314) |
| How do notifications survive missed events? | Persist inbox state and publish via a user-scoped hub. React fetches inbox history and attaches live callbacks. A durable outbox or delivery ledger is an improvement discussion for gaps and retries. [adapter](../../LifeLink.Api/Services/SignalRNotificationService.cs), [client context](../../LifeLink.Client/src/features/notifications/context/NotificationContext.jsx) |
| Where does authentication end and authorization begin? | Validate the JWT, then enforce role policy and resource ownership. Explain local cookie behavior versus the deployment proxy and why the public donor DTO merits review. [startup](../../LifeLink.Api/Program.cs), [controllers](../../LifeLink.Api/Controllers) |
| How do you trust AI output? | Treat extraction as a form draft. Explain model response parsing and application-level validation, authenticated user-scoped donor reads and where the human continues in normal UI. [requester provider](../../LifeLink.Infrastructure/AI/OllamaAIProvider.cs), [donor tools](../../LifeLink.Application/Services/DonorAgentToolService.cs) |
| What did you actually test? | Discuss xUnit data-driven domain/service assertions and the SQLite hosted reviewed-donor endpoint fixture. Explain why the fixture establishes access/filter/paging behavior and leaves production SQL Server, cookies and geospatial plan behavior open. [Tests](TESTING_AND_QUALITY.md) |
| How did you prepare deployment? | Compare local TLS and localhost origins with Vercel SPA rewrites/API routing, Azure App Service configuration, a GitHub Actions workflow, and versioned SQL artifacts on the deployment branch. Discuss who can verify live runs. [Deployment](DEVOPS_AND_DEPLOYMENT.md) |

## Ownership prompt

Choose a commit you authored, state the original defect or requirement, explain the decision and trade-off, then show the change and its validation. Pair the feature with its exact commit from [deployment and contribution history](DEVOPS_AND_DEPLOYMENT.md). Use the [measurement plan](MISSING_METRICS_ACTION_PLAN.md) to add observed outcomes when evidence exists.
