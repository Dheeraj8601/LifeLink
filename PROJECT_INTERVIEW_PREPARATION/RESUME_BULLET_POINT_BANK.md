# LifeLink ATS-Friendly Resume Bullet Point Bank

107 distinct achievement bullets across 23 categories and 20 alternative versions. The role-specific selections reuse bullets from the bank. Counts describe implementation scope unless explicitly identified as prior audit observations.

## A. PROJECT OVERVIEW AND PROBLEM SOLVING
- Built LifeLink, a full-stack blood donation coordination platform that connects requesters with nearby donors and tracks requests through confirmed fulfillment.
- Translated donor discovery, verification, participation, and fulfillment requirements into connected workflows for Requester, Donor, and Admin roles.
- Designed a location-based coordination workflow that lets requesters publish a blood need and reach eligible donors through open responses or targeted invitations.

## B. REQUIREMENTS AND BUSINESS LOGIC
- Implemented separate donor and requester onboarding, creating a donor profile for donor accounts and routing new profiles into admin review.
- Built an admin verification and rejection workflow with a pending-donor queue and a reviewed-donor history.
- Centralized blood-group compatibility rules in C# for donor matching and participation eligibility.
- Applied a configurable 90-day donor cooldown default based on the last confirmed donation to govern eligibility and availability.

## C. SYSTEM ARCHITECTURE AND DESIGN
- Architected LifeLink around four Clean Architecture layers: ASP.NET Core API, Application, Domain, and Infrastructure.
- Applied dependency inversion through application-owned interfaces for repositories, notifications, security, email, and AI providers.
- Encapsulated blood request, response, invitation, and donation state transitions in C# domain entities.
- Separated persistence and domain models through explicit mappers, keeping EF Core data representations out of workflow rules.

## D. FRONTEND DEVELOPMENT
- Developed a React.js and Vite SPA with eight routed pages, seven feature directories, and 31 JSX files under component directories.
- Implemented React Router guest and protected routes with role-based navigation and Context-based session restoration.
- Built requester dashboard views for request progress, donor responses, targeted invitations, and donation confirmation.
- Developed donor dashboard views for availability changes, open requests, response history, invitations, and donation submission.
- Built an admin dashboard with summary statistics, donor review queues, and city catalog management.
- Created request form and status components for matching inputs, fulfillment progress, and expiration feedback.
- Centralized credentialed API calls in Axios and organized frontend integrations into feature-level service modules.

## E. BACKEND DEVELOPMENT
- Implemented ASP.NET Core application services to validate commands, enforce workflow rules, and coordinate SQL Server persistence.
- Developed city catalog operations that support registration and matching while giving administrators control over selectable cities.
- Built admin dashboard reporting by mapping stored-procedure results to typed C# statistics responses.
- Reused application query services across HTTP endpoints and donor assistant tools to keep workflow data access consistent.

## F. REST API DEVELOPMENT
- Developed 46 controller HTTP actions across 12 ASP.NET Core controllers covering identity, donor management, requests, notifications, and assistants.
- Defined typed REST API request and response DTOs for registration, matching, donor participation, and donation confirmation.
- Implemented paginated API contracts for nearby donors and reviewed-donor listings, with input validation and result metadata.
- Added a reviewed-donor endpoint with status filtering and a four-field item projection for admin workflows.
- Configured OpenAPI and Swagger for interactive API inspection in the development environment.

## G. DATABASE AND SQL SERVER
- Designed an EF Core SQL Server model with nine mapped application entities and 13 explicit relationships for identity, donation workflows, and notifications.
- Defined 18 explicit index mappings, including six unique mappings, to support lookups and enforce identity and workflow constraints.
- Enforced unique user emails, one profile per donor account, and one response per request-donor pair through database mappings.
- Integrated four SQL Server stored procedures for the pending-donor queue, verification, rejection, and dashboard statistics.

## H. ENTITY FRAMEWORK CORE
- Configured EF Core with the SQL Server provider and NetTopologySuite to translate spatial LINQ queries against geography data.
- Implemented asynchronous EF Core repositories with no-tracking reads and DTO projections for read-heavy lists.
- Used EF Core set-based updates to persist workflow status changes and apply password resets with conditional database predicates.
- Versioned an EF Core baseline migration and model snapshot on the Azure/Vercel deployment branch.

## I. AUTHENTICATION AND SECURITY
- Implemented signed JWT authentication with HttpOnly cookie transport and secure cookie settings for sessions.
- Secured APIs with three ASP.NET Core role policies and resource-ownership checks for donor and requester operations.
- Integrated ASP.NET Core password hashing for credential storage and login verification.
- Built password recovery with generic responses, hashed expiring tokens, and conditional token clearing when the password is reset.
- Configured one global and four named fixed-window rate limiters, with targeted policies for login, registration, and password recovery.
- Restricted Hangfire dashboard access to authenticated administrators through a dashboard authorization filter.

## J. GEO-SPATIAL DONOR DISCOVERY
- Engineered SQL Server geospatial donor discovery that applies eligibility filters, ranks donors by distance, and returns paginated results within a 20 km default search radius.
- Modeled donor and request locations as SQL Server geography points and converted search radii to meters for database-side distance comparisons.
- Applied verification, availability, cooldown, and blood-group compatibility filters before projecting nearby donor results.
- Stabilized spatial pagination with donor ID as a distance tie-breaker and bounded radius and page inputs.

## K. DONATION REQUEST AND CONFIRMATION WORKFLOWS
- Implemented blood request creation with urgency, required units, location, and time-based lifecycle rules.
- Built an open-request workflow that lets eligible donors respond, withdraw pending responses, and receive requester decisions.
- Developed targeted invitations with requester ownership checks, donor acceptance or decline, and requester cancellation.
- Implemented two-party donation confirmation with donor submission, requester confirmation or dispute, and a participation prerequisite.
- Calculated fulfillment from confirmed donations and updated request progress and donor cooldown when a donation was confirmed.
- Implemented request cancellation and reopening with ownership and lifecycle guards for stale or closed requests.

## L. TRANSACTION MANAGEMENT AND CONCURRENCY
- Prevented competing donor commitments across response and invitation acceptance with a shared SQL Server donor lock and active-commitment check.
- Serialized competing updates to a blood request so acceptance, withdrawal, and lifecycle operations evaluate current request state.
- Wrapped donation finalization, confirmed-unit recounting, request updates, and donor cooldown changes in an EF Core transaction.
- Centralized commit and rollback behavior behind a unit-of-work interface so application services can coordinate changes across repositories.

## M. HANGFIRE AND BACKGROUND JOBS
- Configured SQL Server-backed Hangfire storage and worker execution for two background job classes.
- Queued eligible-donor notification fan-out after request persistence to keep recipient discovery and delivery off the creation path.
- Scheduled one recurring Hangfire job to scan for upcoming expirations, send reminders, and expire overdue requests.
- Made expiration, reminder lead time, and scan frequency configurable through typed ASP.NET Core options.

## N. SIGNALR AND REAL-TIME NOTIFICATIONS
- Integrated authenticated SignalR user delivery with a SQL Server-backed inbox so users can retrieve notifications after the live event.
- Implemented inbox retrieval, unread counts, and read-state updates scoped to the authenticated user.
- Built a React notification bell and shared notification context to display inbox entries and unread counts.
- Configured SignalR reconnect behavior and used notification events to trigger targeted dashboard refreshes in React.

## O. AI, LLM AND GENERATIVE AI
- Integrated Ollama through two typed HTTP clients for structured blood-request extraction and donor assistant decisions.
- Engineered an extraction prompt that converts free text into a typed request draft, using the current date and leaving missing information for user review.
- Normalized LLM output and produced a missing-fields list before presenting suggested values in the request form.
- Built a requester-facing AI drafting interface that prefills editable fields and keeps submission under user control.
- Developed a separate rule-based FAQ chatbot using normalized input, keyword matching, and suggested questions.

## P. AI ASSISTANT, TOOL CALLING AND AGENTIC FEATURES
- Built a donor-facing AI assistant that answers questions about availability, invitations, responses, and active commitments.
- Implemented application-managed tool calling with six allowlisted read-only functions, structured JSON decisions, and a five-iteration orchestration cap.
- Grounded donor answers in live application data by supplying tool results to the model and requiring specific lookups for recognized intents.
- Secured assistant tool execution with donor-role authorization and server-derived identity, scoping application data access to the signed-in donor.
- Limited assistant capabilities to read-only operations and assembled model context per request, keeping workflow mutations in standard application endpoints.
- Validated model decision payloads and returned a bounded fallback when the assistant could not finish within its iteration limit.
- Developed a React donor assistant panel that displays answers, tracks current conversation state in the UI, and handles request errors.
- Projected workflow-specific tool results before sending context to Ollama, keeping password hashes and authentication tokens out of tool payloads.

## Q. EXTERNAL INTEGRATIONS
- Integrated MailKit SMTP for password recovery and eligible-donor alerts through a shared application email interface.
- Generated HTML-encoded donor alert emails containing hospital details, request urgency, required units, and match distance.
- Configured typed options for SMTP and Ollama endpoints, including a configurable model with a Llama 3.2 default and a 120-second default timeout.

## R. TESTING AND QUALITY ASSURANCE
- Built an xUnit suite with 151 declared cases across 11 classes covering domain rules, services, mapping, security components, and HTTP behavior.
- Developed 11 HTTP integration cases for the reviewed-donor endpoint using ASP.NET Core test hosting, EF Core SQLite, and synthetic authentication.
- Validated matching and distance logic with parameterized tests for compatibility, radius and paging boundaries, and Haversine coordinate behavior.
- Used Moq to isolate C# application services and exercise lifecycle, ownership, eligibility, and conflicting-commitment rules.
- Added mapper and password-hasher tests to verify state conversion and credential verification behavior.

## S. ERROR HANDLING AND LOGGING
- Mapped application validation, ownership, missing-resource, and state-conflict failures to HTTP responses at controller boundaries.
- Normalized Axios errors and propagated session-expiry events while preserving invalid-credentials feedback on login.
- Added structured Hangfire logs for request IDs, eligible donor counts, and delivery outcomes by channel.
- Mapped Ollama failures and timeouts to user-facing HTTP errors and logged provider exceptions at the API boundary.
- Exposed separate API liveness and SQL Server readiness probes to distinguish host availability from database connectivity.

## T. DEVOPS AND CI/CD
- Structured Git development around feature branches, pull-request merges, and four milestone branches spanning the pre-AI baseline through the donor assistant.
- Configured a six-step GitHub Actions workflow to check out code, install .NET 10, restore dependencies, test, publish, and deploy the API.
- Placed Release-mode .NET tests before artifact publishing and Azure deployment in the API workflow.
- Scoped automatic workflow triggers to relevant deployment-branch paths and added a manual dispatch option.

## U. AZURE AND VERCEL DEPLOYMENT
- Configured Azure App Service deployment with a published ASP.NET Core artifact and a GitHub Secrets-backed publish profile.
- Configured three Vercel rewrite rules for API routing, SignalR hub routing, and React SPA deep-link fallback.
- Routed credentialed Axios calls and SignalR traffic through same-origin frontend paths on the deployment branch.
- Prepared Azure SQL schema artifacts and documented application settings for a Vercel, Azure App Service, and Azure SQL topology.
- Configured production CORS origins and Azure forwarded headers before HTTPS redirection to support reverse-proxied requests.

## V. PERFORMANCE, SCALABILITY AND RELIABILITY
- Cached donor profile and filtered donor-list reads for 30 seconds and used versioned keys to invalidate results after donor changes.
- Cached city catalog reads for 10 minutes and invalidated cached data when cities were added.
- Applied atomic database claims to expiration reminders and conditional transitions to overdue requests to prevent duplicate processing by overlapping workers.
- Isolated email and dashboard delivery failures per recipient so a failed send could be logged while remaining fan-out continued.
- Implemented a 50 km donor alert radius separately from interactive search settings to support different notification and discovery scopes.

## W. TECHNICAL CHALLENGES AND ENGINEERING ACHIEVEMENTS
- Rechecked request status, expiration, and coordinates in the background worker before notifying eligible donors, accounting for changes after enqueue.
- Protected password reset against replay by requiring an unexpired matching token hash in the update that clears the recovery fields.
- Decoupled accepted participation from completed donation so tentative commitments and disputed submissions do not inflate fulfilled units.
- Reduced reviewed-donor response exposure by projecting review-relevant fields from SQL Server and asserting the HTTP payload shape in integration tests.

## Alternative versions

### SQL Server donor discovery

- **A — Concise.** Built paginated SQL Server geospatial search for nearby eligible blood donors.
- **B — Technical.** Translated NetTopologySuite distance expressions through EF Core to filter SQL Server geography points in meters and sort by distance and donor ID.
- **C — Achievement-focused.** Gave requesters a distance-ranked shortlist of compatible, verified, available donors within a configurable radius.
- **D — Architecture-focused.** Kept spatial filtering, ordering, and pagination in SQL Server and separated eligibility policy from query execution.

### Donation confirmation

- **A — Concise.** Implemented transactional two-party donation confirmation and donor cooldown updates.
- **B — Technical.** Locked the request during EF Core transaction processing and recalculated confirmed units before persisting fulfillment and cooldown changes.
- **C — Achievement-focused.** Enabled requesters to confirm or dispute donor submissions while keeping fulfillment tied to confirmed units.
- **D — Architecture-focused.** Modeled participation, donation verification, and request fulfillment as separate state transitions with a shared transaction for finalization.

### Donor commitment concurrency

- **A — Concise.** Prevented conflicting donor commitments across open responses and targeted invitations.
- **B — Technical.** Used SQL Server UPDLOCK and HOLDLOCK on the donor profile before checking active commitments in both acceptance paths.
- **C — Achievement-focused.** Unified commitment validation so competing response and invitation decisions check the same donor availability invariant.
- **D — Architecture-focused.** Coordinated cross-workflow acceptance through a shared persistence lock while retaining separate response and invitation state models.

### Donor AI assistant

- **A — Concise.** Built an authenticated Ollama assistant with read-only access to donor workflow data.
- **B — Technical.** Validated JSON model decisions, dispatched allowlisted C# tools with the caller’s donor identity, and returned results within a capped loop.
- **C — Achievement-focused.** Enabled donors to ask about their own invitations, responses, and commitments using answers grounded in application data.
- **D — Architecture-focused.** Kept identity resolution, tool permissions, and workflow state changes under application control while using the model for tool selection and answer generation.

### Cloud delivery

- **A — Concise.** Configured GitHub Actions for Azure App Service and Vercel routing for the React SPA.
- **B — Technical.** Configured the API workflow to publish a .NET 10 Release artifact after the xUnit test step and added Vercel rewrites for API, SignalR, and SPA routes.
- **C — Achievement-focused.** Established a repeatable API release path and frontend routing for authenticated requests, live notifications, and deep links.
- **D — Architecture-focused.** Defined separate frontend and API delivery configurations with a same-origin browser entry point and versioned Azure SQL schema artifacts.

## Curated resume selections

### Top 10 strongest achievements

- Engineered SQL Server geospatial donor discovery that applies eligibility filters, ranks donors by distance, and returns paginated results within a 20 km default search radius.
- Implemented two-party donation confirmation with donor submission, requester confirmation or dispute, and a participation prerequisite.
- Prevented competing donor commitments across response and invitation acceptance with a shared SQL Server donor lock and active-commitment check.
- Wrapped donation finalization, confirmed-unit recounting, request updates, and donor cooldown changes in an EF Core transaction.
- Queued eligible-donor notification fan-out after request persistence to keep recipient discovery and delivery off the creation path.
- Integrated authenticated SignalR user delivery with a SQL Server-backed inbox so users can retrieve notifications after the live event.
- Implemented application-managed tool calling with six allowlisted read-only functions, structured JSON decisions, and a five-iteration orchestration cap.
- Developed 46 controller HTTP actions across 12 ASP.NET Core controllers covering identity, donor management, requests, notifications, and assistants.
- Built an xUnit suite with 151 declared cases across 11 classes covering domain rules, services, mapping, security components, and HTTP behavior.
- Configured a six-step GitHub Actions workflow to check out code, install .NET 10, restore dependencies, test, publish, and deploy the API.

### Top 15 for a Full Stack Developer resume

- Built LifeLink, a full-stack blood donation coordination platform that connects requesters with nearby donors and tracks requests through confirmed fulfillment.
- Architected LifeLink around four Clean Architecture layers: ASP.NET Core API, Application, Domain, and Infrastructure.
- Developed a React.js and Vite SPA with eight routed pages, seven feature directories, and 31 JSX files under component directories.
- Implemented React Router guest and protected routes with role-based navigation and Context-based session restoration.
- Built requester dashboard views for request progress, donor responses, targeted invitations, and donation confirmation.
- Developed donor dashboard views for availability changes, open requests, response history, invitations, and donation submission.
- Built an admin dashboard with summary statistics, donor review queues, and city catalog management.
- Centralized credentialed API calls in Axios and organized frontend integrations into feature-level service modules.
- Implemented paginated API contracts for nearby donors and reviewed-donor listings, with input validation and result metadata.
- Secured APIs with three ASP.NET Core role policies and resource-ownership checks for donor and requester operations.
- Engineered SQL Server geospatial donor discovery that applies eligibility filters, ranks donors by distance, and returns paginated results within a 20 km default search radius.
- Calculated fulfillment from confirmed donations and updated request progress and donor cooldown when a donation was confirmed.
- Configured SignalR reconnect behavior and used notification events to trigger targeted dashboard refreshes in React.
- Built a requester-facing AI drafting interface that prefills editable fields and keeps submission under user control.
- Built a donor-facing AI assistant that answers questions about availability, invitations, responses, and active commitments.

### Top 10 for an ASP.NET Core Backend Developer resume

- Architected LifeLink around four Clean Architecture layers: ASP.NET Core API, Application, Domain, and Infrastructure.
- Applied dependency inversion through application-owned interfaces for repositories, notifications, security, email, and AI providers.
- Developed 46 controller HTTP actions across 12 ASP.NET Core controllers covering identity, donor management, requests, notifications, and assistants.
- Designed an EF Core SQL Server model with nine mapped application entities and 13 explicit relationships for identity, donation workflows, and notifications.
- Implemented asynchronous EF Core repositories with no-tracking reads and DTO projections for read-heavy lists.
- Secured APIs with three ASP.NET Core role policies and resource-ownership checks for donor and requester operations.
- Engineered SQL Server geospatial donor discovery that applies eligibility filters, ranks donors by distance, and returns paginated results within a 20 km default search radius.
- Implemented two-party donation confirmation with donor submission, requester confirmation or dispute, and a participation prerequisite.
- Prevented competing donor commitments across response and invitation acceptance with a shared SQL Server donor lock and active-commitment check.
- Wrapped donation finalization, confirmed-unit recounting, request updates, and donor cooldown changes in an EF Core transaction.

### Top 10 for an AI-enabled Full Stack Developer resume

- Integrated Ollama through two typed HTTP clients for structured blood-request extraction and donor assistant decisions.
- Engineered an extraction prompt that converts free text into a typed request draft, using the current date and leaving missing information for user review.
- Normalized LLM output and produced a missing-fields list before presenting suggested values in the request form.
- Built a requester-facing AI drafting interface that prefills editable fields and keeps submission under user control.
- Built a donor-facing AI assistant that answers questions about availability, invitations, responses, and active commitments.
- Implemented application-managed tool calling with six allowlisted read-only functions, structured JSON decisions, and a five-iteration orchestration cap.
- Grounded donor answers in live application data by supplying tool results to the model and requiring specific lookups for recognized intents.
- Secured assistant tool execution with donor-role authorization and server-derived identity, scoping application data access to the signed-in donor.
- Validated model decision payloads and returned a bounded fallback when the assistant could not finish within its iteration limit.
- Developed a React donor assistant panel that displays answers, tracks current conversation state in the UI, and handles request errors.

### Top 10 for a Cloud and DevOps-oriented resume

- Structured Git development around feature branches, pull-request merges, and four milestone branches spanning the pre-AI baseline through the donor assistant.
- Configured a six-step GitHub Actions workflow to check out code, install .NET 10, restore dependencies, test, publish, and deploy the API.
- Placed Release-mode .NET tests before artifact publishing and Azure deployment in the API workflow.
- Scoped automatic workflow triggers to relevant deployment-branch paths and added a manual dispatch option.
- Configured Azure App Service deployment with a published ASP.NET Core artifact and a GitHub Secrets-backed publish profile.
- Configured three Vercel rewrite rules for API routing, SignalR hub routing, and React SPA deep-link fallback.
- Routed credentialed Axios calls and SignalR traffic through same-origin frontend paths on the deployment branch.
- Prepared Azure SQL schema artifacts and documented application settings for a Vercel, Azure App Service, and Azure SQL topology.
- Exposed separate API liveness and SQL Server readiness probes to distinguish host availability from database connectivity.
- Configured SQL Server-backed Hangfire storage and worker execution for two background job classes.

## Project descriptions

### Short
LifeLink is a React and ASP.NET Core platform for coordinating blood requests and nearby donor participation.\
It combines SQL Server geospatial matching, donation confirmation, and real-time notifications.

### Medium
LifeLink is a full-stack blood donation coordination platform for requesters, donors, and administrators.\
It combines React dashboards and ASP.NET Core REST APIs with SQL Server geospatial donor discovery.\
C# workflows handle donor responses, invitations, two-party confirmation, and eligibility cooldowns.\
Hangfire and SignalR support background alerts, request expiration, and a persisted notification inbox.

### Detailed
LifeLink coordinates blood requests, nearby donor discovery, and the tracking of confirmed donations.\
The React SPA provides role-specific dashboards backed by a four-layer ASP.NET Core and C# API.\
EF Core and SQL Server handle geospatial filtering, paginated results, and transactional workflow changes.\
Hangfire processes donor alerts and expiration, while SignalR delivers events backed by a persisted inbox.\
Ollama supports editable request drafts and a bounded, authenticated donor assistant with read-only tools.\
The deployment branch configures GitHub Actions for Azure App Service, Vercel routing, and an Azure SQL schema baseline.

## LinkedIn project description

Built LifeLink, a full-stack project that helps requesters find nearby donors and coordinate blood requests through confirmed donations. I developed role-based React dashboards and ASP.NET Core APIs, with SQL Server geospatial matching, transactional confirmation, and real-time notifications backed by a persisted inbox. I also integrated Ollama for editable request drafts and a donor assistant that can retrieve the signed-in donor’s workflow data through read-only tools. The deployment branch contains GitHub Actions automation for Azure App Service and Vercel routing for API, SignalR, and SPA traffic.

## Technical project summary

LifeLink uses a React/Vite client, an ASP.NET Core API, C# application and domain layers, and EF Core repositories backed by SQL Server. NetTopologySuite supports geography queries, and SQL transactions and donor locks coordinate changes across workflows. Hangfire jobs, MailKit SMTP, and SignalR support notification delivery. Ollama adapters handle request drafting and bounded read-only assistant orchestration.

## Professional summary

Full Stack Developer with hands-on project experience building React and ASP.NET Core applications with C#, SQL Server, and Entity Framework Core. Implemented geospatial search, role-based REST APIs, transactional business workflows, asynchronous jobs, real-time messaging, and LLM tool calling. Configured test-before-deploy automation targeting Azure App Service and Vercel.

## ATS-friendly project title

**LifeLink | Full-Stack Blood Donation Coordination Platform**

## Short resume project description

Full-stack blood donation coordination platform built with React, ASP.NET Core, and SQL Server, featuring geospatial donor matching, transactional donation confirmation, and real-time notifications.

## ATS skills and keywords

C#, .NET 10, ASP.NET Core Web API, REST APIs, React.js, JavaScript, Vite, React Router, Context API, Axios, SQL Server, Azure SQL, Entity Framework Core, LINQ, NetTopologySuite, SQL Server geography, geospatial queries, stored procedures, indexing, database migrations, SQL transactions, concurrency control, Clean Architecture, dependency injection, repository pattern, unit of work, JWT, RBAC, HttpOnly cookies, rate limiting, Hangfire, SignalR, MailKit, SMTP, Ollama, LLM integration, prompt design, tool calling, xUnit, Moq, SQLite, OpenAPI, Swagger, Git, GitHub Actions, CI/CD, Azure App Service, Vercel, health checks, structured logging.

## Verified metrics and evidence limits

- **Application source.** 46 controller HTTP actions across 12 controllers, excluding health probes, the hub, and the Hangfire dashboard. Four backend layers, three role policies, one global and four named rate limiters, eight routed frontend pages, seven feature directories, and 31 JSX component files.
- **Persistence source.** Nine mapped EF Core entities, 13 explicit relationships, 18 explicit index mappings, six unique mappings, and four admin stored-procedure calls. The model count describes source mappings. Live database inventory was outside the audit.
- **Processing and AI source.** Two Hangfire job classes, one recurring schedule, two health probes, two Ollama client bindings, six allowlisted read-only donor tools, and a five-iteration orchestration cap.
- **Test source.** 151 declared xUnit cases across 11 classes and 88 methods, calculated from 62 Facts and 89 InlineData rows on 26 Theories. Eleven cases belong to one reviewed-donor HTTP fixture.
- **Deployment source.** One six-step GitHub Actions API workflow, three Vercel rewrite rules, and one EF Core baseline migration on the deployment branch.
- **Prior audit results.** The local Vite production build passed and transformed 176 modules. ESLint reported 14 errors. The testhost attempt timed out with zero executed cases, and the isolated backend build produced no final result.
- **Unverified outcomes.** Test pass rates, code coverage, production latency, availability, delivery rates, deployment success, user counts, completed donations, and business impact remain unverified.
- **AI controls and future validation.** The AI endpoints inherit the API-wide rate limiter. The prior action plan proposes synthetic evaluation of field accuracy, draft completeness, latency, and tool-scope behavior. Persistent assistant memory and retrieval-based features appear as future discussion topics.

## Evidence references

Application baseline: `develop` at `09c5fd5`. The documentation branch began at `49be0dd`. Deployment configuration: `deployment/azure-vercel` at `68fbf55`. Use bullets that match your individual contribution. The Git history records multiple author labels.

- **A–E | Requirements, architecture, and UI.** [Project knowledge base](00_PROJECT_KNOWLEDGE_BASE.md), [solution](../LifeLink.slnx), [API startup](../LifeLink.Api/Program.cs), [domain entities](../LifeLink.Domain/Entities/), [React routes](../LifeLink.Client/src/routes/AppRoutes.jsx), and [frontend feature source](../LifeLink.Client/src/features/).
- **F–H | APIs and persistence.** [Controllers](../LifeLink.Api/Controllers/), [DbContext](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs), [admin stored-procedure calls](../LifeLink.Infrastructure/Repositories/AdminRepository.cs), and [repository implementations](../LifeLink.Infrastructure/Repositories/).
- **I | Security and recovery.** [Auth controller](../LifeLink.Api/Controllers/AuthController.cs), [auth service](../LifeLink.Application/Services/AuthService.cs), [conditional token reset](../LifeLink.Infrastructure/Repositories/AuthRepository.cs), and [Hangfire authorization](../LifeLink.Api/Authorization/HangfireDashboardAuthorizationFilter.cs).
- **J–L | Spatial search and business workflows.** [Spatial query](../LifeLink.Infrastructure/Repositories/DonorRepository.cs), [request lifecycle](../LifeLink.Application/Services/BloodRequestService.cs), [open responses](../LifeLink.Application/Services/RequestResponseService.cs), [invitations](../LifeLink.Application/Services/DonorInvitationService.cs), [donations](../LifeLink.Application/Services/DonationService.cs), [donor lock](../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs), and [unit of work](../LifeLink.Infrastructure/Repositories/UnitOfWork.cs).
- **M–N | Jobs and notifications.** [Hangfire jobs](../LifeLink.Api/BackgroundJobs/), [notification service](../LifeLink.Api/Services/SignalRNotificationService.cs), [SignalR browser client](../LifeLink.Client/src/core/signalr/notificationService.js), and [React notification context](../LifeLink.Client/src/features/notifications/context/NotificationContext.jsx).
- **O–Q | AI and integrations.** [Ollama adapters and model configuration](../LifeLink.Infrastructure/AI/), [draft UI](../LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx), [FAQ service](../LifeLink.Application/Services/ChatbotService.cs), [assistant orchestration](../LifeLink.Application/Services/DonorAgentService.cs), [tool dispatcher](../LifeLink.Application/Services/DonorAgentToolService.cs), [donor AI endpoint](../LifeLink.Api/Controllers/DonorAIController.cs), and [MailKit SMTP](../LifeLink.Infrastructure/Email/MailKitEmailService.cs).
- **R–S | Quality and diagnostics.** [Test inventory and prior execution evidence](archive/TESTING_AND_QUALITY.md), [test sources](../LifeLink.Tests/), [health probes](../LifeLink.Api/Health/), and [Axios error handling](../LifeLink.Client/src/core/api/apiClient.js).
- **T–U | Git and deployment.** [Deployment and contribution audit](archive/DEVOPS_AND_DEPLOYMENT.md). Inspect branch-only artifacts using `git show deployment/azure-vercel:<path>` for `.github/workflows/deploy-api.yml`, `LifeLink.Client/vercel.json`, `LifeLink.Api/Program.cs`, `miscellaneous/LifeLink-Deployment-Process.md`, and `LifeLink.Infrastructure/Data/Migrations/20261215121019_InitialCreate.cs`.
- **V–W | Reliability and trade-offs.** [Donor cache](../LifeLink.Application/Services/DonorService.cs), [city cache](../LifeLink.Application/Services/CityService.cs), [conditional expiration updates](../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs), and [reviewed-donor projection](../LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs).
- **Evidence limits and follow-up.** [Metrics ledger](archive/METRICS_AND_EVIDENCE.md), [prior resume bullets](archive/RESUME_BULLETS.md), [missing metrics action plan](archive/MISSING_METRICS_ACTION_PLAN.md), and [implemented versus unverified features](26_IMPLEMENTED_VS_NOT_IMPLEMENTED.md).
