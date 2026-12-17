# LifeLink

LifeLink coordinates blood requests, donor discovery, response and invitation workflows, donation confirmation, and notifications. It provides separate donor, requester, and administrator experiences. It supports discovery and coordination; it is not medical advice or a substitute for blood-bank procedures, laboratory testing, or professional compatibility/eligibility decisions.

## Live Application Links

- Frontend: [life-link-sepia-tau.vercel.app](https://life-link-sepia-tau.vercel.app/)
- Production API host: [Azure App Service](https://lifelink-api-dheeraj-feg5dvbvb9b9ahhm.centralindia-01.azurewebsites.net)
- Repository: [Dheeraj8601/LifeLink](https://github.com/Dheeraj8601/LifeLink)
- API base: https://lifelink-api-dheeraj-feg5dvbvb9b9ahhm.centralindia-01.azurewebsites.net/api

## Contents

- [Live Application Links](#live-application-links)
- [Current Architecture](#current-architecture)
- [Problem Statement](#problem-statement)
- [Implemented Features](#implemented-features)
- [Technology Stack](#technology-stack)
- [CI/CD and Deployment](#cicd-and-deployment)
- [API Reference](#api-reference)
- [Security and Notifications](#security-and-notifications)
- [AI and Ollama Integration](#ai-and-ollama-integration)
- [Production Deployment Architecture](#production-deployment-architecture)
- [Project File Structure](#project-file-structure)
- [Database Design](#database-design)
- [Local Development](#local-development)
- [Build and Tests](#build-and-tests)
- [Development notes](#development-notes)

## Current Architecture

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

### Runtime components

- **Frontend:** React and Vite provide the single-page client. React Router applies guest and role-protected route guards; React contexts hold authentication and notification state. Axios sends API calls, and the SignalR client connects to the notification hub.
- **API:** ASP.NET Core 10 hosts the HTTP controllers, authentication/authorization, request validation, CORS/origin checks, rate limiting, health endpoints, SignalR hub, and Hangfire server.
- **Database:** EF Core SQL Server persists application entities in Azure SQL. NetTopologySuite supports geography-based donor search. Hangfire uses SQL Server storage for recurring and queued jobs.
- **External services:** MailKit sends email over configured SMTP. The AI providers use Ollama's HTTP chat endpoint when configured. These services are accessed from the backend, not directly by the browser.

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

## Problem Statement

During a medical emergency, patients and their families may struggle to find suitable blood donors quickly. The search often relies on personal contacts, social media groups, phone calls, and manual coordination. Requesters may have difficulty identifying donors by blood group, geographic proximity, availability, and verification status. Donor responses and direct invitations can also be hard to track across separate conversations.

An accepted request does not necessarily mean that a donation took place. Manual follow-up makes it difficult to confirm donations, understand how much of a request has been fulfilled, and update donor availability after a donation. Updates and communication may be fragmented across several channels.

### Proposed solution

LifeLink is a centralized platform connecting blood requesters, donors, and administrators. It supports:

1. Creating, viewing, cancelling, and reopening blood requests.
2. Discovering nearby donors with location-aware search.
3. Filtering by the application's ABO/Rh donor-to-recipient compatibility rules.
4. Considering donor availability and admin verification status in matching.
5. Tracking donor responses and requester-created invitations as distinct workflows.
6. Recording a donor's donation report and the requester's confirmation or dispute.
7. Tracking partial and full request fulfillment from requester-confirmed donations.
8. Managing donor availability and a post-confirmation cooldown.
9. Persisting notifications and delivering real-time SignalR events.
10. Supporting AI-assisted request text extraction and read-only donor workflow assistance, plus a deterministic FAQ chatbot.
11. Letting administrators verify/reject donors, manage cities, and view dashboard statistics.

| Problem | LifeLink solution |
|---|---|
| Difficult to find nearby donors | Location-based donor discovery and proximity sorting |
| Incompatible donor selection | Blood-group compatibility filtering in matching |
| Unverified donor information | Admin donor verification workflow; matching requires verified donors |
| Manual communication | Request responses and direct donor invitations |
| Unclear donation completion | Donor donation report followed by requester confirmation or dispute |
| Difficult fulfillment tracking | Request status and confirmed-unit tracking for partial/full fulfillment |
| Donor availability confusion | Availability controls and cooldown after confirmed donation |
| Delayed updates | Persisted notifications and authenticated SignalR updates |

LifeLink supports donor discovery and coordination. It does not replace hospitals, blood banks, laboratory testing, or professional medical compatibility and eligibility decisions.

## Implemented Features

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

## Technology Stack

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

## CI/CD and Deployment

CI/CD means that source changes can automatically pass through repeatable integration steps and be delivered to hosting platforms. In LifeLink, GitHub Actions handles backend validation and deployment. Vercel independently handles frontend builds and deployment from its connected Git branch.

### Backend CI/CD — GitHub Actions

The workflow is .github/workflows/deploy-api.yml. On pushes to deployment/azure-vercel, it runs only when at least one configured path changes: LifeLink.Api, LifeLink.Application, LifeLink.Domain, LifeLink.Infrastructure, LifeLink.Tests, LifeLink.slnx, or the workflow file itself. It also supports manual dispatch. A frontend-only or README-only change does not match these path filters and therefore does not necessarily start an Azure API deployment.

```mermaid
flowchart TD
A[Developer pushes changes]
B[GitHub sees deployment branch push]
C[Check configured path filters]
D[GitHub Actions starts]
E[Checkout repository]
F[Setup .NET 10]
G[Restore dependencies]
H[Run tests]
I[Publish LifeLink.Api]
J[Deploy to Azure App Service]
K[New API version available]

A --> B --> C --> D --> E --> F --> G --> H --> I --> J --> K
```

For qualifying pushes, the actual workflow steps are:

1. A developer pushes changes to deployment/azure-vercel.
2. GitHub evaluates the workflow's branch and path filters; a manual run can also be started with workflow_dispatch.
3. GitHub Actions checks out the repository and configures .NET 10.0.x on an Ubuntu runner.
4. It restores NuGet dependencies for LifeLink.slnx.
5. It runs dotnet test LifeLink.slnx --configuration Release --no-restore.
6. It publishes LifeLink.Api in Release configuration to a publish directory.
7. azure/webapps-deploy@v3 deploys that output to the lifelink-api-dheeraj App Service.
8. After a successful deployment, the new API build is available on Azure; the GitHub Actions run provides the job result to inspect.

The API workflow authenticates through the GitHub repository secret AZURE_WEBAPP_PUBLISH_PROFILE, which contains the App Service publish profile. The workflow reads it only for deployment. The secret value must not be added to source code, logs, or documentation.

### Frontend CI/CD — Vercel

The GitHub repository is connected to the Vercel project with these settings:

| Setting | Value |
|---|---|
| Project | life-link |
| Root directory | LifeLink.Client |
| Framework | Vite |
| Install command | npm install |
| Build command | npm run build |
| Output directory | dist |
| Production branch | deployment/azure-vercel |

When a commit reaches the connected production branch, Vercel detects it, installs frontend dependencies, runs the Vite production build, and serves the generated dist output at the frontend URL. This deployment is managed by Vercel Git integration; it does not use GitHub Actions.

### Backend and frontend deployment comparison

| Activity | Backend | Frontend |
|---|---|---|
| Source repository | GitHub | GitHub |
| Trigger | Matching push to deployment branch or manual dispatch | Connected production branch push |
| Build tool | .NET SDK 10 | Vite |
| Tests/checks | dotnet test in workflow | No frontend test script; npm run lint is available locally but is not part of the configured Vercel build command |
| Deployment platform | Azure App Service | Vercel |
| Deployment mechanism | GitHub Actions | Vercel Git integration |

### Example development-to-production workflow

1. Implement a feature locally and run appropriate builds, tests, and lint checks.
2. Create a feature branch and commit the changes.
3. Merge the feature branch into deployment/azure-vercel and push to GitHub.
4. GitHub Actions runs for changes matching its backend path filters; documentation-only and frontend-only changes do not necessarily trigger an API deployment.
5. Vercel independently builds/deploys changes from the connected production branch.
6. Check the GitHub Actions run and Vercel deployment status, then verify the deployed application and workflows.

For the full operational procedure—including Azure resource creation, SQL setup, App Service configuration, GitHub Actions secrets, Vercel setup, same-origin proxy verification, commands, and troubleshooting—see the [LifeLink Deployment Guide](miscellaneous/LifeLink-Deployment-Process.md).

## API Reference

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

### Donors and cities

| Method | Route | Purpose / access |
|---|---|---|
| GET | /donors/{id} | Public donor lookup |
| GET | /donors/me | Donor profile and cooldown |
| PATCH | /donors/me/availability | Donor availability |
| GET | /cities | Public city list |

### Blood requests

| Method | Route | Purpose / access |
|---|---|---|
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

### Donor invitations

| Method | Route | Purpose / access |
|---|---|---|
| POST | /blood-requests/{id}/invitations/{donorProfileId} | Requester invitation; optional radius default 20 km |
| GET | /blood-requests/{id}/invitations | Requester's own request invitations |
| GET | /donor-invitations/my-invitations | Donor received invitations |
| PATCH | /donor-invitations/{id}/respond | Donor accepts/declines |
| DELETE | /donor-invitations/{id} | Requester cancels pending invitation |

### Donation tracking

| Method | Route | Purpose / access |
|---|---|---|
| POST | /donations/blood-requests/{bloodRequestId}/confirm | Donor reports donation after accepted participation |
| GET | /donations/mine | Donor donation history |
| GET | /donations/blood-requests/{bloodRequestId} | Requester's request donations |
| PATCH | /donations/{donationId}/confirm | Requester confirms |
| PATCH | /donations/{donationId}/dispute | Requester disputes |

### Notifications

| Method | Route | Purpose / access |
|---|---|---|
| GET | /notifications | Authenticated user's notifications; pageNumber defaults to 1, pageSize to 20 |
| PATCH | /notifications/{id}/read | Mark one read; recipient checked |
| PATCH | /notifications/read-all | Mark all current-user notifications read |

### Administration

| Method | Route | Purpose / access |
|---|---|---|
| GET | /admin/donors/pending | Admin verification queue |
| PUT | /admin/donors/{donorId}/verify | Admin verifies donor |
| PUT | /admin/donors/{donorId}/reject | Admin rejects with reason |
| GET | /admin/dashboard/statistics | Admin dashboard statistics |
| POST | /admin/cities | Admin city creation |

### AI assistants

| Method | Route | Purpose / access |
|---|---|---|
| POST | /ai/blood-requests/extract | Requester; Ollama |
| POST | /ai/donor-agent/message | Donor; Ollama |
| POST | /chatbot/message | Public deterministic chatbot |

### Health checks

| Method | Route | Purpose / access |
|---|---|---|
| GET | /health | Public readiness including SQL |
| GET | /health/live | Public liveness |

SignalR is at /hubs/notifications; Hangfire dashboard is at /hangfire and admin-only. Swagger/OpenAPI is enabled only in Development, so production /swagger is expected to be unavailable.

## Security and Notifications

JWT validates issuer, audience, signing key, and lifetime. The API reads it from LifeLinkAuth, not browser storage. Cookie flags are HttpOnly, Secure, SameSite=None, path /. Axios/SignalR include credentials. Role policies cover Donor, Requester, and Admin; services also check ownership and workflow states.

Password reset generates a random token, stores only its SHA-256 hash with a configurable expiry, and emails the raw token in a frontend link. Reset tokens are single-use. Unknown or inactive accounts receive the same response as eligible accounts, preventing account enumeration. Login, registration, forgot-password, and reset-password endpoints have their own IP-based limits.

Production requires configured Cors:AllowedOrigins. Unsafe methods validate Origin/Referer against trusted origins; missing headers are rejected in Production. Credentialed CORS is limited to configured origins. Global IP rate limit is 300 requests/minute, with tighter auth/reset limits; rejections return 429. The Axios interceptor normalizes errors and clears client auth state on non-login 401 responses.

Hangfire persists jobs in SQL Server:

- Request creation queues a nearby-donor job. It matches available, verified donors within 50 km, then attempts email and in-app/SignalR notifications independently with Hangfire retries.
- A recurring expiration job uses BloodRequestExpiration:ProcessingIntervalMinutes (5 minutes by default), sends reminders in the configured window (6 hours by default), expires overdue active requests, and notifies requesters. Atomic updates reduce duplicate processing.
- Dashboard access requires an authenticated Admin.

## AI and Ollama Integration

LifeLink has three assistant-style capabilities. The first two call the configured Ollama provider; the third is a deterministic FAQ service:

| Capability | Implementation | Access and behavior |
|---|---|---|
| Blood request extraction | Ollama-backed POST /api/ai/blood-requests/extract | Requester supplies free-form request text; the provider returns structured request fields. It does not itself create the blood request. |
| Donor workflow assistant | Ollama-backed POST /api/ai/donor-agent/message | Donor asks about their own workflow. The agent may use bounded read-only tools for invitations, responses, availability/cooldown, active commitments, and workflow consequences; it does not mutate application state. |
| FAQ chatbot | Deterministic phrase matching in ChatbotService; POST /api/chatbot/message | Public, canned guidance for common LifeLink workflows; it does not call an LLM. |

Configure Ollama:BaseUrl, Ollama:Model, and Ollama:TimeoutSeconds; defaults are http://localhost:11434, llama3.2:latest, and 120 seconds. There is no fallback provider: unavailable, timed-out, or invalid Ollama responses become service/gateway errors. Local AI use requires Ollama and the model. Azure needs a reachable Ollama-compatible endpoint; localhost in App Service means the app container. The FAQ chatbot is deterministic and separate.

### How the .NET application calls Ollama

Ollama communication is implemented in the two Infrastructure provider classes, not through a separate AI SDK:

| Concern | Implemented .NET capability |
|---|---|
| HTTP client creation | ASP.NET Core dependency injection registers typed clients with AddHttpClient for IBloodRequestAIService/OllamaAIProvider and IDonorAgentProvider/OllamaDonorAgentProvider. HttpClientFactory creates and manages these clients. |
| Configuration | Program.cs binds the Ollama configuration section to OllamaSettings; providers receive IOptions<OllamaSettings> through constructor injection. |
| HTTP/JSON | System.Net.Http.Json methods PostAsJsonAsync and ReadFromJsonAsync send and receive JSON over HTTP. System.Text.Json deserializes the model's message content into application DTOs. |
| Async and cancellation | Calls use async/await and pass the request CancellationToken to HTTP send and response-reading operations. HttpClient.Timeout is set from TimeoutSeconds. |

Each provider validates that BaseUrl is an absolute HTTP or HTTPS URL, Model is non-empty, and TimeoutSeconds is positive. It sets HttpClient.BaseAddress and timeout, then posts to Ollama's /api/chat endpoint with stream disabled and JSON output requested. The HTTP response envelope contains message content; the providers deserialize that content into the feature-specific response type. The caller handles provider/network failures, timeouts, empty content, and invalid JSON as API errors. No fallback provider or local heuristic substitutes for a failed Ollama call.

### Blood Request Extraction

The requester enters a free-form description on the blood-request creation page. The frontend posts it to POST /api/ai/blood-requests/extract. BloodRequestAIController enforces the Requester role and delegates to IBloodRequestAIService. OllamaAIProvider sends system/user messages to Ollama, asks for structured JSON, parses and normalizes fields (including blood group and urgency), reports missing fields, and sets RequiresConfirmation. The API returns the extraction DTO for the requester to review; this endpoint does not create a blood request.

### Donor Workflow Assistant

The donor assistant UI posts a donor message to POST /api/ai/donor-agent/message. DonorAIController requires the Donor role and passes the authenticated donor's user ID to DonorAgentService. The service sends the conversation to IDonorAgentProvider/OllamaDonorAgentProvider, which asks Ollama for a JSON decision: either a final answer or a tool call. The application executes only its allow-listed, read-only tools against that donor's invitations, responses, availability/cooldown, and active commitments, then supplies results to the model for its answer. The agent loop is capped at five model/tool iterations and does not mutate workflows.

### FAQ Chatbot

The public chatbot UI posts to POST /api/chatbot/message. ChatbotController calls ChatbotService, which normalizes the message and matches known phrases to predefined guidance and suggested questions. It uses deterministic application code and does not send HTTP requests to Ollama or any other LLM.

## Production Deployment Architecture

The production deployment separates the browser frontend, API, and database. GitHub holds the source and deployment branch; GitHub Actions deploys the backend, while Vercel's Git integration handles frontend builds and deployment.

**Live frontend:** [https://life-link-sepia-tau.vercel.app/](https://life-link-sepia-tau.vercel.app/)

**Backend API host:** [https://lifelink-api-dheeraj-feg5dvbvb9b9ahhm.centralindia-01.azurewebsites.net](https://lifelink-api-dheeraj-feg5dvbvb9b9ahhm.centralindia-01.azurewebsites.net)

| Component | Platform | Responsibility |
|---|---|---|
| Frontend | Vercel | Hosts the React application and static assets |
| Backend | Azure App Service | Runs the ASP.NET Core 10 Web API on Linux |
| Database | Azure SQL | Stores application data and Hangfire job storage |
| Source control | GitHub | Stores source code and deployment branch |
| Backend CI/CD | GitHub Actions | Restores, tests, publishes, and deploys the API |
| Frontend CI/CD | Vercel | Builds and deploys the frontend from Git integration |

### Request path

```mermaid
flowchart TD
User[User Browser]
Frontend[Vercel - React Frontend]
Proxy[Vercel Rewrite Proxy]
API[Azure App Service - ASP.NET Core API]
DB[(Azure SQL Database)]

User --> Frontend
Frontend -->|/api and /hubs| Proxy
Proxy --> API
API --> DB
```

In plain language, the flow is:

1. The user opens the frontend URL hosted on Vercel, and React loads in the browser.
2. When the user performs an operation, the frontend sends a request using the frontend's Vercel origin.
3. API calls use relative /api/... URLs. Vercel rewrites these paths to the matching route on Azure App Service.
4. The ASP.NET Core API runs the application logic and reads or writes Azure SQL data.
5. The response travels back through Vercel to the browser.
6. SignalR uses /hubs/notifications through the corresponding Vercel rewrite to Azure.

The checked-in Vercel configuration forwards /api/:path* and /hubs/:path* to the production API host. Its final catch-all rewrite serves /index.html for client-side React routes. The frontend API client uses /api in production and the SignalR client uses /hubs/notifications; both include credentials.

### Why the same-origin proxy was added

Initially, the Vercel frontend called the Azure API directly. Login returned successfully and the browser stored the authentication cookie, but protected API requests from some browsers/devices failed with HTTP 401 because browser third-party-cookie restrictions prevented the cookie from being sent to the different Azure origin. Temporarily allowing third-party cookies made the protected request succeed, identifying the cross-origin cookie restriction as the cause.

The application was then changed to route API and SignalR requests through Vercel same-origin rewrites. The browser addresses the Vercel origin instead of directly calling the Azure hostname, while Vercel forwards traffic server-side. This was the deployment engineering decision used to address the cookie-origin problem. The deployed application was verified in a browser/device with third-party cookies blocked, as called for by the deployment guide's browser verification checklist.

### Production configuration

Azure App Service settings provide the production database connection and backend options:

- **Database:** the LifeLinkDb SQL connection string.
- **Authentication:** JWT signing key, issuer, audience, and lifetime.
- **Email:** SMTP host, port, username/password, sender identity, and STARTTLS setting.
- **Browser origin:** CORS trusted Vercel origin.
- **Password reset:** frontend base URL and token lifetime.
- **Workflow timing:** donor cooldown and blood-request expiry, reminder, and processing interval.
- **AI:** Ollama endpoint, model, and timeout if the Ollama-backed features are enabled.
- **Reverse proxy:** forwarded-header support for Azure App Service.

Vercel serves frontend assets and applies rewrites. GitHub stores the Azure publish profile as a repository secret. Sensitive values belong in the relevant platform's secret/configuration settings, never in Git. See the [configuration reference](#configuration-reference) for the actual key names.

Azure SQL is the LifeLinkDb database on lifelink-sql-001.database.windows.net. The initial EF migration was recorded as a baseline after the existing production schema was reviewed and aligned; it was not blindly applied to an empty database. Review migration SQL and schema and verify a backup before production schema changes. For resource setup and the migration/baseline procedure, see the [LifeLink Deployment Guide](miscellaneous/LifeLink-Deployment-Process.md).

## Project File Structure

    .
    ├── .github/
    │   └── workflows/deploy-api.yml
    ├── LifeLink.Api/
    │   ├── Controllers/             HTTP endpoints
    │   ├── DTOs/                    Request/response models
    │   ├── BackgroundJobs/          Donor notification and expiration jobs
    │   ├── Hubs/                    SignalR notification hub
    │   ├── Health/                  Liveness/readiness checks
    │   ├── Services/                API-level notification implementation
    │   ├── Authorization/           Hangfire dashboard authorization
    │   └── Program.cs               Composition root and HTTP pipeline
    ├── LifeLink.Application/
    │   ├── Commands/, DTOs/, Models/
    │   ├── Interfaces/              Repository, security, and service contracts
    │   ├── Options/                 Bound application settings
    │   ├── Services/                Use cases and business workflows
    │   └── Utilities/               Shared calculations
    ├── LifeLink.Domain/
    │   ├── Entities/
    │   ├── Enums/
    │   └── Services/                Domain rules, including blood compatibility
    ├── LifeLink.Infrastructure/
    │   ├── AI/                      Ollama providers/settings
    │   ├── Data/                    EF Core context, entities, migrations
    │   ├── Email/, Mapping/, Repositories/, Security/
    ├── LifeLink.Tests/              xUnit unit tests by domain/service/area
    ├── LifeLink.Client/
    │   ├── src/features/            Admin, auth, requests, dashboard, AI, home, notifications
    │   ├── src/components/           Shared chatbot, layout, and common UI
    │   ├── src/core/                 Axios API and SignalR clients
    │   ├── src/routes/               Route definitions and guards
    │   └── vercel.json               Production API/hub rewrites and SPA fallback
    ├── LifeLink.PasswordGenerator/   Standalone password-hash utility project
    ├── miscellaneous/                Deployment guide, schema notes, SQL scripts
    ├── global.json                   .NET SDK selection
    ├── LifeLink.slnx                 Main .NET solution
    ├── Program.cs                    Standalone password-hash utility source
    └── README.md

The solution includes LifeLink.Api, Application, Domain, Infrastructure, and Tests. The separate LifeLink.PasswordGenerator project and root Program.cs are utility code rather than application layers in the main solution.

## Database Design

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

## Local Development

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

## Build and Tests

    dotnet build LifeLink.slnx --configuration Release
    dotnet test LifeLink.slnx --configuration Release

    cd LifeLink.Client
    npm ci
    npm run lint
    npm run build
    npm run preview

The xUnit suite covers domain behavior, services, matching, mapping, distance calculation, and password hashing. There is no integration/E2E project. ESLint is the frontend check; package.json defines no frontend test script. Preview serves built assets; it does not replace the API/proxy.

## Development notes

- Keep HTTP concerns in API, use cases in Application, invariants in Domain, and external/persistence implementations in Infrastructure.
- Update unit tests with business-rule changes; add separate integration coverage when appropriate.
- Never commit database/SMTP credentials, JWT keys, publish profiles, production data, or private certificates.
- Inspect EF migration SQL and deployment diffs before schema changes.
