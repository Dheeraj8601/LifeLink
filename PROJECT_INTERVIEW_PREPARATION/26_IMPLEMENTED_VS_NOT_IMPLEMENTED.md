# Implemented versus unverified

| Capability | Evidence and status |
|---|---|
| React requester, donor and admin workflow | Implemented. Router, auth state, dashboard and form components in [client source](../LifeLink.Client/src). |
| ASP.NET Core layered Web API | Implemented. [Startup](../LifeLink.Api/Program.cs) and [solution](../LifeLink.slnx). |
| SQL Server geo search | Implemented, including eligibility, radius and deterministic paging. Physical index and execution plans are environment-specific. [Donor query](../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L308) |
| Transactions and two-party confirmation | Implemented. SQL Server concurrency behavior under load remains unmeasured. [Donations](../LifeLink.Application/Services/DonationService.cs#L163) |
| Auth and recovery | Implemented with cookie JWT, role/ownership checks, rate limits and SMTP recovery. Hosted mail delivery, server-side token revocation and full browser security tests are unverified. [Auth](../LifeLink.Api/Controllers/AuthController.cs) |
| RabbitMQ | Mentioned as planned in README. Active background processing uses Hangfire SQL storage. [Startup](../LifeLink.Api/Program.cs) |
| SignalR and durable inbox | Implemented. Reconnect and multi-instance delivery guarantees remain unverified. [Notification service](../LifeLink.Api/Services/SignalRNotificationService.cs) |
| Rule chatbot, LLM extraction, donor assistant | Implemented. Production model reachability, quality metrics and provider retention are unverified. [FAQ](../LifeLink.Application/Services/ChatbotService.cs), [AI adapters](../LifeLink.Infrastructure/AI), [agent](../LifeLink.Application/Services/DonorAgentService.cs) |
| Agent autonomous writes and persistent memory | No implementation observed. Read-only tools execute using the authenticated donor ID. Agent messages are request-scoped in the server workflow. [Agent tools](../LifeLink.Application/Services/DonorAgentToolService.cs) |
| RAG, vector DB, embeddings, document ingestion | No implementation observed. Proposed concept questions are in [RAG Q&A](12_RAG_AND_VECTOR_DATABASE_QA.md). |
| AI interaction log | Mapped in EF. An application-side writer was not evidenced. [DbContext](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs#L33) |
| Reviewed donor tab and HTTP fixture | Implemented on develop. Absent from the audited release ref. [Controller](../LifeLink.Api/Controllers/ReviewedDonorsController.cs), [fixture](../LifeLink.Tests/Api/ReviewedDonorsTests.cs) |
| EF migration and release pipeline | Configured on the deployment ref, with one baseline migration, one Azure API workflow and Vercel rewrites. Current deployment success remains unverified. [Release evidence](archive/DEVOPS_AND_DEPLOYMENT.md) |
| Docker, Compose, infrastructure as code, ADR catalog | No checked-in artifact observed on the reviewed source and release refs. The repository has SQL scripts, deployment docs and provider workflow settings. [Release evidence](archive/DEVOPS_AND_DEPLOYMENT.md) |
| Logging and health | Implemented application/job logging and readiness/liveness. Centralized Application Insights, SLOs and production alerting were not established. [Health](../LifeLink.Api/Health) |
| Test pass rate, coverage and production benchmarks | Unmeasured. Source and local build observations are in the [quality audit](archive/TESTING_AND_QUALITY.md). |
