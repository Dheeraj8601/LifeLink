# LifeLink project knowledge base

## Project and runtime boundaries

LifeLink coordinates blood requests. A requester posts a need, discovers nearby verified and available donors, and tracks progress. Donors manage their availability, respond to open requests or receive invitations, and participate in donation confirmation. Admins review donors, maintain the city catalog and view aggregates. Medical screening and professional compatibility decisions are outside this coordination workflow. The [repository README](../README.md) establishes the stated problem. User research, product adoption and verified business outcomes are unavailable.

Develop `09c5fd5` contains the React/Vite SPA, .NET 10 API, application/domain layers, EF Core SQL Server provider with NetTopologySuite, MailKit SMTP, SignalR, Hangfire SQL storage, the Ollama draft and donor workflows, and the newest reviewed-donor queue. There are 46 controller actions, nine explicitly mapped application entities and 151 declared xUnit cases. Release ref `68fbf55` adds one GitHub Actions deployment workflow, Vercel rewrites and an EF migration baseline. It predates the reviewed-donor feature. See [architecture evidence](archive/TECHNICAL_ARCHITECTURE.md) and [metrics](archive/METRICS_AND_EVIDENCE.md).

```mermaid
flowchart LR
    SPA["React SPA"] -->|Axios and JWT cookie| API["ASP.NET Core controllers"]
    API --> APP["Application services"]
    APP --> DOMAIN["Domain state"]
    APP --> SQL["EF Core and SQL Server"]
    APP --> JOBS["SQL-backed Hangfire"]
    JOBS --> SQL
    APP --> SMTP["MailKit SMTP"]
    APP --> OLLAMA["Ollama HTTP adapters"]
    JOBS --> HUB["SignalR and persisted inbox"]
    HUB --> SPA
```

## Development-to-deployment walkthrough

| Stage | Source-backed account | Interview prompt |
|---|---|---|
| 1. Problem identification | The README describes coordinating requests and nearby donors. The initial commits establish the portfolio origin. Discovery interviews and field research are unverified. | [Explain the project](01_PROJECT_OVERVIEW_QA.md#q01-1) |
| 2. Requirements | The README documents verification, radius, roles and request progress. Controllers, domain and services extend the scope beyond the README's old planned list. | [Scope and business need](02_PROBLEM_STATEMENT_AND_REQUIREMENTS_QA.md#q02-1) |
| 3. Architecture | API composition wires Application interfaces and Infrastructure adapters. Domain objects model state and compatibility. One API host runs workers and the hub. | [Dependency inversion](04_ARCHITECTURE_AND_DESIGN_QA.md#q04-1) |
| 4. Data model | Scaffolded EF mappings provide identity, requests, donor participation and inbox records. SQL scripts define procedures. The explicit EF baseline is on the release ref. | [Database relationships](07_DATABASE_AND_SQL_QA.md#q07-1) |
| 5. Backend APIs | Controllers expose HTTP, bind models and apply policies. Application services enforce ownership and transitions, then use repository and unit of work contracts. | [ASP.NET request path](06_BACKEND_ENGINEERING_QA.md#q06-1) |
| 6. Frontend integration | React feature pages use Router, Auth/Notification Context and Axios. SignalR versions trigger selected dashboard refreshes. | [Live events and UI](05_FRONTEND_ENGINEERING_QA.md#q05-2) |
| 7. Authentication | Password verification precedes JWT issuance. Cookie transport, role policies and resource ownership checks apply at different layers. Reset uses hashed expiring recovery data. | [Session and recovery](08_AUTHENTICATION_AND_SECURITY_QA.md) |
| 8. Integrations | MailKit sends recovery email. Hangfire schedules work, SignalR pushes scoped inbox events and SQL backs state. Each external failure has a separate boundary. | [External dependencies](09_API_AND_INTEGRATION_QA.md#q09-2) |
| 9. AI development | Git records a rule-based FAQ, then Ollama draft extraction and finally the bounded donor assistant. Application tools own authenticated access. | [Agent boundary](11_AI_AGENTS_QA.md#q11-1) |
| 10. Testing | Unit and mapper tests cover selected domain/service rules. One HTTP fixture uses SQLite and a synthetic principal. The audit records a passing Vite build, ESLint errors and an aborted testhost attempt. | [Test evidence](14_TESTING_AND_QUALITY_ASSURANCE_QA.md#q14-1) |
| 11. Bugs and fixes | Git records a bug-fix branch and a later Vercel SPA routing fix and same-origin proxy. The deployment guide reports cookie behavior, with live results unverified here. | [Login 401 diagnosis](20_TROUBLESHOOTING_AND_PRODUCTION_SCENARIOS_QA.md#q20-1) |
| 12. Git branching | Feature and milestone refs feed development. Deployment uses a separate ref with different contents. Author names require identity confirmation before personal attribution. | [Interpret the history](15_GIT_AND_VERSION_CONTROL_QA.md#q15-1) |
| 13. CI/CD | Azure API workflow checks out, sets up .NET, restores, tests, publishes and deploys. Vercel Git integration is documented separately. | [What CI automates](16_DEVOPS_AND_CICD_QA.md#q16-1) |
| 14. Deployment | The guide describes Vercel, Azure App Service and Azure SQL with relative browser URLs and rewrite routing. No current remote deployment logs were verified. | [Deployment topology](17_CLOUD_AND_DEPLOYMENT_QA.md#q17-1) |
| 15. Production settings | Confirm the effective branch config for SQL connection name, JWT, CORS, forwarded headers, SMTP, expiration and Ollama. Publish-profile and runtime values belong in authorized secret settings. | [Release gate](16_DEVOPS_AND_CICD_QA.md#q16-2) |
| 16. Monitoring and troubleshooting | Liveness, SQL readiness, structured application logging and the Hangfire dashboard give starting points. Production telemetry and SLO records remain unverified. | [Health and logs](19_LOGGING_AND_MONITORING_QA.md) |

## Code reading examples

### C# — a simplified view of the donation transaction

The illustration preserves operation order for discussion. It abbreviates application guards and DTO mapping. Use [DonationService](../LifeLink.Application/Services/DonationService.cs#L163) for the actual implementation.

```csharp
await unitOfWork.ExecuteInTransactionAsync(async ct =>
{
    // Load and lock the request, then validate the actor and donation state.
    // Persist the confirmation or dispute.
    // Recount the confirmed donations and update request progress.
    // Update the donor's cooldown if this action completes the donation.
}, cancellationToken);
```

### SQL — a safe query-shape illustration for synthetic spatial fixtures

The production query is expressed as EF LINQ in [DonorRepository](../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L308). Parameter values are supplied by the caller. The illustration omits eligibility predicates to focus on distance, deterministic ordering and page boundaries.

```sql
SELECT d.Id, d.Location.STDistance(@requestPoint) AS DistanceMetres
FROM dbo.DonorProfiles AS d
WHERE d.Location IS NOT NULL
  AND d.Location.STDistance(@requestPoint) <= @radiusMetres
ORDER BY DistanceMetres, d.Id
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;
```

### JavaScript — credentials and same-origin on the documented deployment branch

This abbreviated example describes a deployment setting. Develop uses the localhost API URL. See [Axios client](../LifeLink.Client/src/core/api/apiClient.js) and [deployment branch notes](archive/DEVOPS_AND_DEPLOYMENT.md).

```javascript
const api = axios.create({
  baseURL: '/api',
  withCredentials: true,
})

const session = await api.get('/auth/me')
```

### Git — audit branch contents without checking out application changes

```bash
git diff --name-status develop deployment/azure-vercel
git show deployment/azure-vercel:.github/workflows/deploy-api.yml
git show deployment/azure-vercel:LifeLink.Client/vercel.json
```

## Key interview trade-offs

Prefer showing one implemented invariant with a failure case. The strongest examples are a shared donor lock across invitation and response acceptance, confirmed-only fulfillment, SQL spatial projection and pagination, and the commit-to-enqueue window. For AI answers, distinguish user-scoped tools and form drafting from RAG or write autonomy. For deployment, distinguish repository configuration and historical notes from a current verified run.
