# Project code reference

Use links for the audited develop source. Branch-only paths are written as `git show <ref>:<path>` references so a missing file in the working tree does not look like a dead link.

| Read this first | Class or area | Trace to |
|---|---|---|
| [API startup](../LifeLink.Api/Program.cs) | Composition root | DI, SQL Server, Hangfire, JWT bearer, rate limiter, CORS, health and middleware order |
| [App routes](../LifeLink.Client/src/routes/AppRoutes.jsx) | React route tree | [ProtectedRoute](../LifeLink.Client/src/routes/ProtectedRoute.jsx), [AuthContext](../LifeLink.Client/src/features/authentication/context/AuthContext.jsx), [Axios](../LifeLink.Client/src/core/api/apiClient.js) |
| [Blood requests controller](../LifeLink.Api/Controllers/BloodRequestsController.cs) | Create, responses, nearby, reopen, cancel | [request service](../LifeLink.Application/Services/BloodRequestService.cs), [request entity](../LifeLink.Domain/Entities/BloodRequest.cs), [repository](../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs) |
| [Donor service](../LifeLink.Application/Services/DonorService.cs#L215) | Nearby matching and availability | [donor query](../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L308), [compatibility](../LifeLink.Domain/Services/BloodGroupCompatibility.cs), [cooldown](../LifeLink.Application/Services/DonorCooldownPolicy.cs) |
| [Response acceptance](../LifeLink.Application/Services/RequestResponseService.cs#L170) | Workflow acceptance | [invitation responses](../LifeLink.Application/Services/DonorInvitationService.cs#L191), [shared donor lock](../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs#L197) |
| [Donation service](../LifeLink.Application/Services/DonationService.cs#L163) | Confirmation and dispute | [Donation](../LifeLink.Domain/Entities/Donation.cs), [repository](../LifeLink.Infrastructure/Repositories/DonationRepository.cs), [UnitOfWork](../LifeLink.Infrastructure/Repositories/UnitOfWork.cs) |
| [Data model](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs) | Entities, relationships and indexes | [admin repository](../LifeLink.Infrastructure/Repositories/AdminRepository.cs), [SQL scripts](../miscellaneous/Tables) |
| [Auth controller](../LifeLink.Api/Controllers/AuthController.cs) | Cookie/session and recovery endpoints | [JWT](../LifeLink.Infrastructure/Security/JwtTokenService.cs), [reset service](../LifeLink.Application/Services/AuthService.cs#L65), [reset update](../LifeLink.Infrastructure/Repositories/AuthRepository.cs#L69) |
| [Persistence and push](../LifeLink.Api/Services/SignalRNotificationService.cs) | Inbox persistence and user events | [hub](../LifeLink.Api/Hubs/NotificationHub.cs), [client connection](../LifeLink.Client/src/core/signalr/notificationService.js), [context](../LifeLink.Client/src/features/notifications/context/NotificationContext.jsx) |
| [Jobs](../LifeLink.Api/BackgroundJobs) | Queued fan-out and recurring expiry | [scheduler](../LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs), [health mapping](../LifeLink.Api/Health/HealthCheckEndpointExtensions.cs) |
| [Request model adapter](../LifeLink.Infrastructure/AI/OllamaAIProvider.cs) | Request-draft extraction | [AI endpoint](../LifeLink.Api/Controllers/BloodRequestAIController.cs), [draft form](../LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx) |
| [Donor agent service](../LifeLink.Application/Services/DonorAgentService.cs) | Bounded decision orchestration | [tools](../LifeLink.Application/Services/DonorAgentToolService.cs), [provider](../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs), [donor role policy](../LifeLink.Api/Controllers/DonorAIController.cs) |
| [Reviewed donor contract](../LifeLink.Api/Controllers/ReviewedDonorsController.cs) | Admin-protected listing | [projection](../LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs), [HTTP fixture](../LifeLink.Tests/Api/ReviewedDonorsTests.cs) |
| [Test project](../LifeLink.Tests/LifeLink.Tests.csproj) | xUnit, Moq, SQLite and coverlet references | [matching tests](../LifeLink.Tests/Services/DonorServiceNearbyMatchingTests.cs), [response tests](../LifeLink.Tests/Services/RequestResponseServiceTests.cs) |

## Deployment-ref sources

- `deployment/azure-vercel:.github/workflows/deploy-api.yml` — triggers and API pipeline.
- `deployment/azure-vercel:LifeLink.Client/vercel.json` — API, hub and SPA routing.
- `deployment/azure-vercel:miscellaneous/LifeLink-Deployment-Process.md` — documented provider configuration, schema baseline and smoke observations.
- `deployment/azure-vercel:miscellaneous/LifeLinkDb_AzureSchema.sql` — schema export including spatial index.
- `deployment/azure-vercel:LifeLink.Infrastructure/Data/Migrations/20261215121019_InitialCreate.cs` — EF baseline.

See [implementation comparison](26_IMPLEMENTED_VS_NOT_IMPLEMENTED.md) and [release evidence](archive/DEVOPS_AND_DEPLOYMENT.md).
