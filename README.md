# LifeLink

LifeLink coordinates blood requests, donor discovery, response and invitation workflows, donation confirmation, and notifications. It provides separate donor, requester, and administrator experiences. It supports discovery and coordination; it is not medical advice or a substitute for blood-bank procedures, laboratory testing, or professional compatibility/eligibility decisions.

## Live application

- Frontend: [life-link-sepia-tau.vercel.app](https://life-link-sepia-tau.vercel.app/)
- Production API host: [Azure App Service](https://lifelink-api-dheeraj-feg5dvbvb9b9ahhm.centralindia-01.azurewebsites.net)
- Repository: [Dheeraj8601/LifeLink](https://github.com/Dheeraj8601/LifeLink)
- API base: https://lifelink-api-dheeraj-feg5dvbvb9b9ahhm.centralindia-01.azurewebsites.net/api

## Contents

- [Features and workflows](#features-and-workflows)
- [Architecture](#architecture)
- [Technology stack](#technology-stack)
- [Repository layout](#repository-layout)
- [Database](#database)
- [API reference](#api-reference)
- [Security and notifications](#security-and-notifications)
- [AI integration](#ai-integration)
- [Local development](#local-development)
- [Build and tests](#build-and-tests)
- [Production deployment and CI/CD](#production-deployment-and-cicd)
- [Development notes](#development-notes)

## Features and workflows

### Implemented

- **Accounts:** Public requester and donor registration, unique normalized emails, hashed passwords, login/logout, current-user lookup, role-aware routes, and expiring single-use password reset tokens delivered by email. Reset responses do not reveal whether an account exists.
- **Donor profiles:** Profile and city/blood group/location details, availability management, admin verification (Pending, Verified, Rejected), and cooldown after requester-confirmed donation. Donors cannot become available while still in cooldown.
- **Blood requests:** Requesters create requests with blood group, hospital, city, units, urgency, optional coordinates/description. Owners can inspect, cancel, and reopen eligible requests. Reopening is tracked. The configured default expiry is 48 hours.
- **Discovery:** Donors browse paginated open requests. Requesters can search paginated nearby donors (default 20 km, maximum 100 km) and invite a donor. Matching uses SQL geography/location, blood group compatibility, availability, and verified status. Background notifications use a 50 km radius.
- **Responses and invitations:** Donors submit one response per request; requesters accept or reject; donors may withdraw pending responses. Requesters invite donors; donors accept/decline and requesters cancel pending invitations. Invitations and responses are separate records.
- **Donation tracking:** A donor reports a donation after accepted participation. The requester confirms or disputes it. Only confirmed donations count toward fulfillment and trigger cooldown. The request becomes partially fulfilled when confirmed units are above zero but below the requested number, and fulfilled once confirmed units meet or exceed it.
- **Notifications:** Persisted user notifications, read-one/read-all operations, and live SignalR events.
- **Administration:** Pending donor review and verify/reject actions, dashboard statistics, city management, and an admin-only Hangfire dashboard.
- **Dashboards:** Donor/requester workflows, requester fulfillment progress and expiration information.
- **FAQ chatbot:** Public deterministic phrase matching, independent from LLM features.
- **Safeguards:** DTO/model and business validation, ownership/state checks, transactions/locking for sensitive updates, rate limiting, origin validation, CORS, health checks, and logging.

The domain includes ABO/Rh compatibility rules as a software aid only. Email and Ollama integrations are implemented but need reachable configured services. No formal roadmap is defined in the checked-in source/docs; planned items are not inferred here.

## Architecture

### Deployment

```mermaid
    flowchart LR
        Browser[Browser] -->|assets| Vercel[Vercel React + Vite]
        Browser -->|same-origin /api/* and /hubs/*| Vercel
        Vercel -->|rewrites| API[Azure App Service ASP.NET Core API]
        API --> SQL[(Azure SQL)]
        API --> SMTP[SMTP provider]
        API --> Ollama[Ollama when configured]
```

Direct browser calls from Vercel to the Azure hostname failed in browsers restricting third-party cookies. The browser now calls /api/... and /hubs/... on the Vercel origin; Vercel forwards those requests server-side to Azure. This keeps the auth cookie first-party from the browser's perspective while the API validates the cookie JWT and request origin.

### Backend Clean Architecture

```mermaid
    flowchart BT
        Domain[LifeLink.Domain]
        Application[LifeLink.Application]
        Infrastructure[LifeLink.Infrastructure]
        Api[LifeLink.Api]
        Tests[LifeLink.Tests]
        Application --> Domain
        Infrastructure --> Application
        Infrastructure --> Domain
        Api --> Application
        Api --> Infrastructure
        Tests --> Application
        Tests --> Domain
        Tests --> Infrastructure
```

- **Domain:** Entities, enums, and core rules such as blood-group compatibility.
- **Application:** Use cases, services, DTOs, contracts, options, and business validation; depends on Domain.
- **Infrastructure:** EF Core repositories/context, password hashing, JWT, SMTP, and Ollama HTTP providers.
- **API:** Controllers, dependency injection, auth, middleware, health checks, SignalR, and Hangfire hosting.
- **Tests:** xUnit unit tests for domain/service behavior, mapping, utilities, and password hashing. No separate integration or end-to-end test project exists.

### Authentication

```mermaid
    sequenceDiagram
        participant UI as React
        participant V as Vercel proxy
        participant API as API
        participant DB as SQL Server
        UI->>V: POST /api/Auth/login
        V->>API: Forward credentials
        API->>DB: Find active user and verify password
        API-->>UI: 200 and HttpOnly LifeLinkAuth JWT cookie
        UI->>V: GET /api/Auth/me with credentials
        V->>API: Forward cookie-authenticated request
        API-->>UI: User ID, email, role
```

### Request and donation workflow

```mermaid
    flowchart TD
        A[Requester creates Open request] --> B[Donor responds or requester invites]
        B --> C{Participation path}
        C -->|accepted response| D[Accepted response]
        C -->|accepted invitation| E[Accepted invitation]
        D --> F[Donor reports donation]
        E --> F
        F --> G[Awaiting requester confirmation]
        G -->|confirm| H[Confirmed units update fulfillment and cooldown]
        G -->|dispute| I[Disputed donation]
```

Accepted participation is a commitment, not proof of completed donation. SignalR notifications are persisted, published to the authenticated user's hub connection, and cause the client to refresh notification history.

## Technology stack

| Area | Verified technology |
|---|---|
| Backend | .NET/ASP.NET Core net10.0; SDK 10.0.404 with latest-patch roll-forward |
| Language | C#; nullable references and implicit usings |
| Persistence | EF Core SQL Server and NetTopologySuite 10.0.4; SQL Server/Azure SQL |
| Background jobs | Hangfire ASP.NET Core + SQL Server 1.8.25 |
| Auth/API | JWT Bearer 10.0.4, Microsoft OpenAPI 10.0.15, Swashbuckle 10.0.1 |
| Email | MailKit 5.0.0, SMTP/STARTTLS |
| Real time | ASP.NET Core SignalR; JS client @microsoft/signalr ^11.0.0 |
| AI | Ollama HTTP API, default model llama3.2:latest |
| Frontend | React ^19.3.1, JavaScript, Vite ^8.3.6 |
| Client libraries | React Router ^7.18.6, Axios ^1.21.1 |
| UI/testing | Bootstrap ^5.3.9, custom CSS; xUnit 2.9.3, Moq 4.21.0, Test SDK 17.14.1; ESLint ^10.14.0 |
| Hosting/CI | Vercel, Azure App Service Linux, GitHub Actions |

Versions come from global.json, project files, and package.json; npm versions retain their declared ranges.

## Repository layout

    .
    ├── .github/workflows/deploy-api.yml
    ├── LifeLink.Api/                 HTTP API, auth, middleware, SignalR, jobs
    ├── LifeLink.Application/         Services, DTOs, contracts, options
    ├── LifeLink.Domain/              Entities, enums, domain rules
    ├── LifeLink.Infrastructure/      EF Core, repositories, integrations
    ├── LifeLink.Tests/               xUnit unit tests
    ├── LifeLink.Client/              React + Vite frontend
    ├── LifeLink.PasswordGenerator/   Standalone password utility
    ├── miscellaneous/                Deployment guide, schema notes, SQL
    ├── global.json
├── LifeLink.slnx
└── Program.cs                     Standalone password-hash utility source

Client code is grouped into feature folders for admin, authentication, blood requests, dashboard, donor agent, home, and notifications. Shared layout/common components, API/SignalR clients, route guards, and auth/notification contexts are separate.

## Database

LifeLinkDbContext maps these application tables. Hangfire also creates job-storage tables in the configured database.

| Table | Purpose, relationships, constraints |
|---|---|
| Users | Unique email; parent of donor profile, requests, notifications, AI log rows; includes reset-token hash/expiry. |
| DonorProfiles | One-to-one user, city FK, blood group, availability/verification, coordinates/geography, last donation. Unique user ID; verification check constraint. |
| Cities | Referenced by donor profiles and requests; unique name/state. |
| BloodRequests | Requester/city FKs, blood group, hospital, units, urgency, status, coordinates/geography, expiry and reopen metadata. Status/city and status/expiry indexes. |
| RequestResponses | Request and donor-profile FKs; unique request/donor pair. |
| DonorInvitations | Request and donor-profile FKs; unique request/donor pair. |
| Donations | Request and donor-profile FKs; unique request/donor pair; confirmation timestamps. Deletes restricted. |
| Notifications | User FK, optional request FK, read state, type, response ID, JSON payload. |
| AIInteractionLogs | User-linked feature/model/status/duration schema; existence does not prove every AI call writes logs. |

```mermaid
    erDiagram
        Users ||--o| DonorProfiles : has
        Cities ||--o{ DonorProfiles : locates
        Users ||--o{ BloodRequests : requests
        Cities ||--o{ BloodRequests : locates
        BloodRequests ||--o{ RequestResponses : receives
        DonorProfiles ||--o{ RequestResponses : submits
        BloodRequests ||--o{ DonorInvitations : has
        DonorProfiles ||--o{ DonorInvitations : receives
        BloodRequests ||--o{ Donations : records
        DonorProfiles ||--o{ Donations : makes
        Users ||--o{ Notifications : receives
        BloodRequests o|--o{ Notifications : relates_to
        Users ||--o{ AIInteractionLogs : owns
```

Migration 20261215121019_InitialCreate reports EF Core product version 10.0.4. The model has no HasData seeding. The deployment guide reports city rows in production, but the migration does not seed them. The production schema already existed and was reviewed/aligned before this migration was recorded in __EFMigrationsHistory. This is a baseline, not an instruction to blindly apply an initial migration to production. Review schema/migration SQL and verify a backup before changes. SQL scripts in miscellaneous/ may be environment-specific.

## API reference

Paths are relative to /api; authenticated calls use the LifeLinkAuth cookie. Role and ownership checks are enforced in controllers/services.

### Authentication and registration

| Method | Route | Purpose / access |
|---|---|---|
| POST | /Auth/login | Public; email/password, returns user summary and cookie; 5 attempts/5 min/IP |
| POST | /Auth/logout | Authenticated; deletes cookie |
| GET | /Auth/me | Authenticated; current identity |
| GET | /Auth/donor-access | Donor |
| POST | /Auth/register/requester | Public requester registration; 5/hour/IP |
| POST | /donors | Public donor registration |
| POST | /Auth/forgot-password | Public reset request; 3/hour/IP |
| POST | /Auth/reset-password | Public token/new password; 10/15 min/IP |

### Donors, cities, and requests

| Method | Route | Purpose / access |
|---|---|---|
| GET | /donors/{id} | Public donor lookup |
| GET | /donors/me | Donor profile and cooldown |
| PATCH | /donors/me/availability | Donor availability |
| GET | /cities | Public city list |
| POST | /admin/cities | Admin city creation |
| POST | /blood-requests | Requester creates request |
| GET | /blood-requests/{id} | Authenticated details; service applies visibility |
| GET | /blood-requests/my-requests | Requester's requests |
| GET | /blood-requests/open | Donor paginated open requests |
| GET | /blood-requests/{id}/nearby-donors | Requester; radius default 20 km, page 1, size 10; owner checked |
| POST | /blood-requests/{id}/responses | Donor submits pending response |
| GET | /blood-requests/{id}/responses | Requester own request responses |
| PUT | /blood-requests/responses/{responseId}/status | Requester accepts/rejects |
| GET | /blood-requests/my-responses | Donor responses |
| DELETE | /blood-requests/responses/{responseId} | Donor withdraws pending response |
| POST | /blood-requests/{id}/reopen | Requester reopens eligible own request |
| PUT | /blood-requests/{id}/cancel | Requester cancels own request |

### Invitations, donations, and notifications

| Method | Route | Purpose / access |
|---|---|---|
| POST | /blood-requests/{id}/invitations/{donorProfileId} | Requester invitation; optional radius default 20 km |
| GET | /blood-requests/{id}/invitations | Requester's own request invitations |
| GET | /donor-invitations/my-invitations | Donor received invitations |
| PATCH | /donor-invitations/{id}/respond | Donor accepts/declines |
| DELETE | /donor-invitations/{id} | Requester cancels pending invitation |
| POST | /donations/blood-requests/{bloodRequestId}/confirm | Donor reports donation after accepted participation |
| GET | /donations/mine | Donor donation history |
| GET | /donations/blood-requests/{bloodRequestId} | Requester's request donations |
| PATCH | /donations/{donationId}/confirm | Requester confirms |
| PATCH | /donations/{donationId}/dispute | Requester disputes |
| GET | /notifications | Authenticated user's notifications; pageNumber defaults to 1, pageSize to 20 |
| PATCH | /notifications/{id}/read | Mark one read; recipient checked |
| PATCH | /notifications/read-all | Mark all current-user notifications read |

### Admin, AI, and operations

| Method | Route | Purpose / access |
|---|---|---|
| GET | /admin/donors/pending | Admin verification queue |
| PUT | /admin/donors/{donorId}/verify | Admin verifies donor |
| PUT | /admin/donors/{donorId}/reject | Admin rejects with reason |
| GET | /admin/dashboard/statistics | Admin dashboard statistics |
| POST | /ai/blood-requests/extract | Requester; Ollama |
| POST | /ai/donor-agent/message | Donor; Ollama |
| POST | /chatbot/message | Public deterministic chatbot |
| GET | /health | Public readiness including SQL |
| GET | /health/live | Public liveness |

SignalR is at /hubs/notifications; Hangfire dashboard is at /hangfire and admin-only. Swagger/OpenAPI is enabled only in Development, so production /swagger is expected to be unavailable.

## Security and notifications

JWT validates issuer, audience, signing key, and lifetime. The API reads it from LifeLinkAuth, not browser storage. Cookie flags are HttpOnly, Secure, SameSite=None, path /. Axios/SignalR include credentials. Role policies cover Donor, Requester, and Admin; services also check ownership and workflow states.

Production requires configured Cors:AllowedOrigins. Unsafe methods validate Origin/Referer against trusted origins; missing headers are rejected in Production. Credentialed CORS is limited to configured origins. Global IP rate limit is 300 requests/minute, with tighter auth/reset limits; rejections return 429. The Axios interceptor normalizes errors and clears client auth state on non-login 401 responses.

Hangfire persists jobs in SQL Server:

- Request creation queues a nearby-donor job. It matches available, verified donors within 50 km, then attempts email and in-app/SignalR notifications independently with Hangfire retries.
- A recurring expiration job uses BloodRequestExpiration:ProcessingIntervalMinutes (5 minutes by default), sends reminders in the configured window (6 hours by default), expires overdue active requests, and notifies requesters. Atomic updates reduce duplicate processing.
- Dashboard access requires an authenticated Admin.

## AI integration

Two Ollama-backed endpoints are implemented: requester text extraction (POST /api/ai/blood-requests/extract) and a donor workflow assistant (POST /api/ai/donor-agent/message). The donor agent has read-only tools scoped to the current donor's invitations, responses, availability/cooldown, and commitments; it does not mutate workflows.

Configure Ollama:BaseUrl, Ollama:Model, and Ollama:TimeoutSeconds; defaults are http://localhost:11434, llama3.2:latest, and 120 seconds. There is no fallback provider: unavailable, timed-out, or invalid Ollama responses become service/gateway errors. Local AI use requires Ollama and the model. Azure needs a reachable Ollama-compatible endpoint; localhost in App Service means the app container. The FAQ chatbot is deterministic and separate.

## Local development

### Prerequisites

- Git; .NET SDK 10.0.404 or compatible later patch; Node.js/npm compatible with Vite 8.
- SQL Server local, containerized, or development instance (LocalDB only on Windows).
- Optional Ollama/model for AI and SMTP server/account for email workflows.

### Clone and configure

    git clone https://github.com/Dheeraj8601/LifeLink.git
    cd LifeLink
    dotnet restore LifeLink.slnx
    dotnet user-secrets init --project LifeLink.Api
    dotnet user-secrets set "ConnectionStrings:LifeLinkDb" "Server=<server>;Database=LifeLinkDb;User Id=<user>;Password=<password>;Encrypt=True;TrustServerCertificate=True" --project LifeLink.Api
    dotnet user-secrets set "JwtSettings:SecretKey" "<long-random-local-key>" --project LifeLink.Api
    dotnet user-secrets set "JwtSettings:Issuer" "LifeLink" --project LifeLink.Api
    dotnet user-secrets set "JwtSettings:Audience" "LifeLink" --project LifeLink.Api
    dotnet user-secrets set "JwtSettings:ExpirationMinutes" "15" --project LifeLink.Api
    dotnet user-secrets set "Cors:AllowedOrigins:0" "https://localhost:5173" --project LifeLink.Api

Replace placeholders; keep secrets in user-secrets/environment settings. SMTP keys are shown below. Development frontend/API origins are https://localhost:5173 and https://localhost:7269.

For reference, an untracked local configuration file can use this placeholder-only shape:

```json
{
  "ConnectionStrings": {
    "LifeLinkDb": "Server=<server>;Database=LifeLinkDb;User Id=<user>;Password=<password>;Encrypt=True"
  },
  "JwtSettings": {
    "SecretKey": "<long-random-local-key>",
    "Issuer": "LifeLink",
    "Audience": "LifeLink",
    "ExpirationMinutes": 15
  },
  "EmailSettings": {
    "Host": "<smtp-host>",
    "Port": 587,
    "Username": "<smtp-user>",
    "Password": "<smtp-password>",
    "FromName": "LifeLink",
    "FromEmail": "<sender-address>",
    "UseStartTls": true
  },
  "Cors": {
    "AllowedOrigins": ["https://localhost:5173"]
  }
}
```

Keep a real local file containing these settings out of source control.

The initial EF migration is in LifeLink.Infrastructure. Install EF CLI if needed, inspect the migration for the development database, then apply:

    dotnet tool install --global dotnet-ef --version 10.0.4
    dotnet ef database update --project LifeLink.Infrastructure --startup-project LifeLink.Api

The model does not seed rows. Add development Cities using reviewed SQL or the admin flow before creating profiles/requests. SQL files in miscellaneous/ may be environment-specific.

Vite reads LifeLink.Client/localhost.pfx for HTTPS; it is not checked in. Provide a local development PFX at that path or adjust local Vite HTTPS configuration. Do not commit private certificates.

    dotnet run --project LifeLink.Api

In another terminal:

    cd LifeLink.Client
    npm ci
    npm run dev

Swagger UI and OpenAPI are mapped in Development at /swagger and /openapi/v1.json on the API origin.

### Configuration reference

| Key | Use |
|---|---|
| ConnectionStrings:LifeLinkDb | SQL Server and Hangfire |
| JwtSettings:SecretKey/Issuer/Audience/ExpirationMinutes | JWT |
| Cors:AllowedOrigins | Trusted browser origins; required in Production |
| EmailSettings:Host/Port/Username/Password/FromName/FromEmail/UseStartTls | SMTP |
| DonorCooldown:CooldownDays | Post-confirmation cooldown |
| BloodRequestExpiration:ExpirationHours/ReminderHoursBeforeExpiration/ProcessingIntervalMinutes | Expiry schedule |
| PasswordReset:TokenLifetimeMinutes/FrontendBaseUrl | Reset links |
| Ollama:BaseUrl/Model/TimeoutSeconds | AI provider |
| ASPNETCORE_FORWARDEDHEADERS_ENABLED | Set true for Azure forwarded headers |

Use double underscores in environment variable names, e.g. EmailSettings__Host. Production client URLs are relative /api and /hubs/notifications; development URLs are fixed in source. No Vite API URL environment variable is required.

## Build and tests

    dotnet build LifeLink.slnx --configuration Release
    dotnet test LifeLink.slnx --configuration Release

    cd LifeLink.Client
    npm ci
    npm run lint
    npm run build
    npm run preview

The xUnit suite covers domain behavior, services, matching, mapping, distance calculation, and password hashing. There is no integration/E2E project. ESLint is the frontend check; package.json defines no frontend test script. Preview serves built assets; it does not replace the API/proxy.

## Production deployment and CI/CD

### Vercel frontend

Project life-link; root directory LifeLink.Client; Vite; install npm install; build npm run build; output dist; production branch deployment/azure-vercel; URL [https://life-link-sepia-tau.vercel.app/](https://life-link-sepia-tau.vercel.app/). Vercel deploys automatically through Git integration.

LifeLink.Client/vercel.json rewrites /api/:path* and /hubs/:path* to Azure, then /(.*) to /index.html for client routes. Axios uses /api and SignalR /hubs/notifications, both with credentials. This is the same-origin browser route that avoids the third-party-cookie problem.

### Azure API and SQL

Backend: Azure App Service lifelink-api-dheeraj, Linux, .NET 10, Central India. Azure SQL database LifeLinkDb on lifelink-sql-001.database.windows.net. Configure SQL connection, JWT, SMTP, cooldown/expiration/reset options, Vercel CORS origin, ASPNETCORE_FORWARDEDHEADERS_ENABLED=true, and a reachable Ollama endpoint only if AI is needed. Set GitHub secret AZURE_WEBAPP_PUBLISH_PROFILE; never commit or disclose its value.

The deployment guide records that the production schema existed and was reviewed/aligned before migration 20261215121019_InitialCreate was recorded in __EFMigrationsHistory (EF Core 10.0.4). This baseline does not mean the migration should be blindly applied to an existing database. Review schema/SQL and verify a backup before migration changes.

### GitHub Actions

.github/workflows/deploy-api.yml runs on pushes to deployment/azure-vercel when backend, tests, solution, or workflow paths change, and supports manual dispatch. It installs .NET 10.0.x, restores, runs Release tests, publishes LifeLink.Api, and deploys using azure/webapps-deploy@v3 and AZURE_WEBAPP_PUBLISH_PROFILE. Vercel deploys the frontend independently; no Vercel workflow is checked into GitHub Actions.

See [miscellaneous/LifeLink-Deployment-Process.md](miscellaneous/LifeLink-Deployment-Process.md) for complete resource setup, secrets, deployment, and verification.

## Development notes

- Keep HTTP concerns in API, use cases in Application, invariants in Domain, and external/persistence implementations in Infrastructure.
- Update unit tests with business-rule changes; add separate integration coverage when appropriate.
- Never commit database/SMTP credentials, JWT keys, publish profiles, production data, or private certificates.
- Inspect EF migration SQL and deployment diffs before schema changes.
