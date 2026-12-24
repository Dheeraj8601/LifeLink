# Technical architecture

## System and dependency boundaries

```mermaid
flowchart LR
    SPA["React SPA"] -->|Axios HTTPS and auth cookie| API["ASP.NET Core API"]
    SPA <-->|Authenticated SignalR events| HUB["Notification hub"]
    API --> APP["Application services"]
    APP --> DOMAIN["Domain state and rules"]
    APP --> PORTS["Application contracts"]
    PORTS --> INF["Infrastructure adapters"]
    INF -->|EF Core + NetTopologySuite| SQL["SQL Server"]
    INF -->|MailKit SMTP| MAIL["Mail relay"]
    INF -->|Typed HTTP clients| AI["Ollama"]
    APP -->|Enqueue| JOBS["Hangfire workers"]
    JOBS -->|Persistent jobs| SQL
    JOBS --> APP
    APP -->|Inbox persistence and live events| HUB
```

This is one API process with layered projects. [Solution](../../LifeLink.slnx) and project references establish the build dependency direction. API composes Application and Infrastructure. Infrastructure implements application interfaces and maps EF entities back to domain and DTO shapes. `LifeLink.Domain` models request, response, invitation and donation states and blood-group rules. Scoped repositories and services share a scoped DbContext. Hangfire workers are hosted by the API and use the same configured SQL connection. [Composition root](../../LifeLink.Api/Program.cs)

## Verified stack

| Stack | Runtime evidence |
|---|---|
| .NET 10, C#, ASP.NET Core Web API | `global.json` pins SDK `10.0.404` with latest patch roll-forward. `LifeLink.Api.csproj` targets `net10.0`. API controllers are mapped in startup. |
| React, JavaScript, Vite, React Router, Axios, Bootstrap | Client manifest plus actual imports in `main.jsx`, `AppRoutes.jsx` and `core/api/apiClient.js`. Bootstrap supplies UI styles. |
| EF Core SQL Server and NetTopologySuite | `UseSqlServer(...UseNetTopologySuite())`, mapped SQL `geography` and translated spatial LINQ queries. |
| SignalR | Server hub, credentialed client with automatic reconnect, user groups and notification adapter. |
| Hangfire with SQL Server storage | Background server registration, queued notification job and one registered recurring expiration job. |
| MailKit and Ollama | SMTP send adapter and two DI-registered typed HTTP clients. Live credentials, models and service availability depend on the deployment environment. |
| OpenAPI and Swagger | Registered and mapped in Development. |
| RabbitMQ, Application Insights | No active runtime registration established in the audited source. |

## API surface on develop

The table uses controller base paths and action suffixes. See the corresponding controller in [LifeLink.Api/Controllers](../../LifeLink.Api/Controllers) for HTTP verbs, DTO validations and response mappings. There are 46 verb/path pairs, plus a hub, a job dashboard and two operational probe routes.

| Prefix | Actions | Scope |
|---|---:|---|
| `/api/auth` | 7 | POST login, logout, register/requester, forgot-password, reset-password. GET me and donor-access. |
| `/api/donors` | 4 | GET donor by ID, POST registration, GET me, PATCH me/availability. |
| `/api/blood-requests` | 12 | POST create, GET by ID, GET my-requests, GET open, POST/GET request responses, PUT response status, GET nearby donors, GET my-responses, DELETE response, POST reopen, PUT cancel. |
| `/api` invitation routes | 5 | POST and GET request-scoped invitations, GET donor's invitations, PATCH respond and DELETE invitation. |
| `/api/donations` | 5 | POST donor confirmation, GET mine, GET request donations, PATCH confirm and PATCH dispute. |
| `/api/notifications` | 3 | GET inbox, PATCH one read and PATCH read-all. |
| `/api/admin` | 5 | GET pending donors, PUT verify/reject, GET dashboard statistics, POST city. |
| `/api/admin/donors/reviewed` | 1 | GET paged reviewed donor queue. |
| `/api/cities` | 1 | GET catalog. |
| `/api/chatbot` | 1 | POST message, deterministic intents. |
| `/api/ai/blood-requests` | 1 | POST extract for Requester. |
| `/api/ai/donor-agent` | 1 | POST message for Donor. |

## Persistence model

[LifeLinkDbContext](../../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs) maps nine application entities and 13 explicit relationships:

- **Users and Cities** anchor identity and location. A user has at most one DonorProfile, and cities relate to donor profiles and blood requests.
- **BloodRequests** reference requester and city. Requests own responses, invitations, donations and optional notification links.
- **RequestResponses, DonorInvitations and Donations** connect a request to a donor profile. Unique request/donor keys on all three capture distinct workflow invariants.
- **Notifications** reference a user and optionally a request. **AIInteractionLogs** can reference a user. Mapping presence does not establish runtime writes to the AI log.
- The model declares 18 explicit index mappings, six marked unique. Examples include email, city name/state, donor user ID, request/donor pairs, donor search filters, request expiry and inbox read state. The deployment-branch Azure schema export explicitly defines a GEOGRAPHY_AUTO_GRID spatial index on donor location. Develop's EF location mapping and the spatial definition are separate artifacts. Live index existence and usage need catalog and plan evidence.
- Develop follows the scaffolded/database-first model and checked-in SQL. A versioned EF initial migration and model snapshot exist on `deployment/azure-vercel`. The deployment guide describes importing an existing schema and baselining the EF history entry. The workflow does not apply migrations. [SQL artifacts](../../miscellaneous/Tables)

## Request and event flow

Startup registers the recurring expiration job through Hangfire before the HTTP host starts serving. Because Hangfire uses SQL storage, database unavailability at startup can prevent the liveness endpoint from becoming reachable. Once the application is running, the liveness route checks the process while readiness also checks SQL connectivity. The Haversine utility is covered by unit tests, while the production nearby route delegates distance evaluation to SQL Server.

Synchronous requests pass through routing, CORS, rate limiting, authentication and authorization into controller/service/repository calls. SQL filters, transactions and guarded updates protect write invariants. Mail delivery and both Ollama calls are awaited. The browser uses Auth and Notification Context plus feature-local state. Axios sends cookies and normalizes failure responses. The notification context fetches persisted state and publishes revision changes to dashboard views.

For request creation/reopen, enqueue follows persistence. The queued job queries eligible donors and sends notifications. Expiration runs periodically, identifies windows for reminders and processes expiry. SignalR publication follows inbox persistence. Same-process workers simplify operation but share API resources. Multiple instances require evidence around SignalR routing/backplane, cache invalidation, shared rate limiting and scheduling, with load and resilience benchmarks described in the [measurement plan](MISSING_METRICS_ACTION_PLAN.md). [Jobs](../../LifeLink.Api/BackgroundJobs), [notification adapter](../../LifeLink.Api/Services/SignalRNotificationService.cs)
