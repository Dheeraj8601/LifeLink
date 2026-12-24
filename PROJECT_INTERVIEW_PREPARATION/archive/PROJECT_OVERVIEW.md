# LifeLink project overview

LifeLink is a full-stack blood-donor discovery and request coordination application. A requester can post a need by blood group, unit count, urgency and location, find nearby candidates, and track progress. Donors can manage availability, respond to open requests or invitations, and confirm participation. Administrators review donors and maintain the city catalog. This is a portfolio project according to [README.md](../../README.md). User adoption, donation volume and clinical outcomes are **NOT MEASURED**.

## Audit scope

The implementation baseline is local `develop` at `09c5fd5f8e9cd4cd8a907f743f3e5012e23e2084`. Deployment evidence comes from the separate local `deployment/azure-vercel` ref at `68fbf55`. Worktree-only files, historical files and deployment-branch files are identified separately. Code inspection establishes what is implemented. Hosting, operational reliability and business impact require observations from the running system. The audit did not deploy, run a load test, or connect to a production database.

## Product requirements and implementation

| Requirement | Status and scope |
|---|---|
| Register, sign in, recover access | Implemented in API and React. Two registration flows, role-directed navigation, JWT cookie session, and SMTP-backed password recovery. Mail delivery is environment-dependent. |
| Find eligible nearby donors | Implemented using request ownership, compatible donor blood groups, verified and available status, cooldown eligibility, coordinates, radius and distance-ordered paging. Matching aids coordination. The application does not establish clinical eligibility or suitability. |
| Coordinate donor participation | Implemented with a public-to-eligible-donors response workflow and requester-to-donor invitations. Acceptance checks existing commitments. |
| Track fulfillment | Implemented with two-party confirmation, disputes, confirmed-donation progress, expiry, reopen and cancellation. |
| Administration | Implemented with verification and rejection, pending and reviewed queues, statistics and city creation. Reviewed queue is newer than the deployment ref. |
| Keep users informed | Implemented with SignalR and persisted notifications, plus Hangfire donor notifications and recurring expiry. Runtime delivery guarantees are unverified. |
| Assist users with forms and workflows | Implemented with a rule-based FAQ, an Ollama-assisted request form and a donor assistant. Hosted model availability is unverified. |
| RabbitMQ | Planned in README. No runtime integration found in baseline. |

## Non-functional requirements visible in code

Ownership and role checks, bounded requests, password hashing, transactional updates and uniqueness constraints address data integrity and access. SQL-side filtering, paging and in-process caching address query cost. Health probes, structured application logging and durable SQL-backed jobs support operability. Throughput, availability, accessibility, browser support and privacy-retention targets are **NOT MEASURED**.

## Top-level organization

| Location | Responsibility |
|---|---|
| `LifeLink.Api/` | ASP.NET Core controllers, DI, authentication, jobs, SignalR hub and health endpoints |
| `LifeLink.Application/` | Use cases, DTOs, interfaces, workflow policies and adapters' contracts |
| `LifeLink.Domain/` | Domain entities, state transitions, enums and compatibility rules |
| `LifeLink.Infrastructure/` | EF Core/SQL Server models, repositories, mapping, security, SMTP and Ollama adapters |
| `LifeLink.Client/` | React/Vite SPA organized by features, routes and shared API/SignalR infrastructure |
| `LifeLink.Tests/` | xUnit unit tests and a reviewed-donor HTTP integration fixture |
| `LifeLink.PasswordGenerator/` | Standalone administrative utility outside the five-project solution |
| `miscellaneous/` | Database scripts and implementation notes. Script presence does not establish execution order or deployment. |
| `Program.cs` at root | Outside the web application's project directory. Use `LifeLink.Api/Program.cs` to trace runtime composition. |

See [architecture](TECHNICAL_ARCHITECTURE.md), [development analysis](DEVELOPMENT_ANALYSIS.md), and [evidence ledger](METRICS_AND_EVIDENCE.md).
