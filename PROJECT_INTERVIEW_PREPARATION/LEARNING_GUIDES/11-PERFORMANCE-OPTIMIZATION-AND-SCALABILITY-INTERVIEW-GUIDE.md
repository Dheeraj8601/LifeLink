# LifeLink — Performance Optimization and Scalability Interview Guide

*Practical Measurement, Query and Runtime Optimization, Capacity Planning, and 75 Interview Questions with Answers.*

This guide uses LifeLink to practice finding a capacity limit, changing one variable, and proving that the change preserves workflow correctness. **Source-verified** describes the inspected implementation. **Hypothetical** describes a practice workload or symptom. **Proposed** labels an optimization, test, or deployment change that has yet to be demonstrated. Examples use synthetic inputs. This documentation review provides no measured latency, capacity, throughput, or production outcomes.

The application traces refer to the code on `docs/project-interview-preparation` at `b45741e`. Release configuration is separately identified as `deployment/azure-vercel` at `68fbf55`. See the [debugging guide](10-DEBUGGING-AND-TROUBLESHOOTING-INTERVIEW-GUIDE.md) for the broader diagnostic workflow.

## 1. Performance and scalability fundamentals

Performance describes the behavior you observe under specified conditions. Scalability describes how that behavior changes as demand grows or resources change. A faster endpoint at light load may reach saturation earlier if it allocates more memory per request or holds connections longer.

| Measure | What it answers in LifeLink |
| --- | --- |
| Latency distribution | How long do request creation, nearby search, and donor confirmation take at p50, p95, and p99 under the same mix? |
| Throughput and errors | How many outcomes finish per unit time, which fail, and how many were refused or timed out? Separate expected business conflicts from system failures. |
| Saturation | Which resource first runs out of headroom: SQL connections, workers, CPU, lock capacity, sockets, or provider concurrency? |
| Queue age | How long does a saved request wait before outreach starts, and how long before a notification can be read? |
| Scale up / scale out | Does a larger host improve a CPU limit, or could additional replicas take parallel work while sharing the same database? |

In a **synthetic teaching calculation**, a steady 40 completed reads per second with a mean response time of 0.25 seconds implies about 10 reads in the measured system on average. This is Little’s Law, with a stable system boundary and a consistent work unit. Use the mean, not p95, for this calculation. A growing queue means the steady-state assumption may fail.

## 2. A repeatable optimization methodology

1. State the observed user journey and its trade-offs. Nearby search must retain correct eligibility, authorization, ordering, and page boundaries. A faster request creation response does not prove faster donor outreach.
2. Record build SHA, data size and distribution, environment, pool sizes, workload mix, concurrency, and offered load. Establish a control and label warm, cold, and steady-state phases.
3. Count failures and completed outcomes along with latency. Group by route and operation, not user IDs or raw URLs. Record which timeouts never returned.
4. Decompose browser, edge, middleware, SQL, outbound I/O, and queue delay. Compare server timings to overall duration using consistent boundaries.
5. Change one thing. Run multiple comparable trials, inspect noise and tails, and verify data and side effects. Document the workload where the result holds.
6. Choose a release guardrail, rollout cohort, and rollback trigger. Compare live signals with the baseline only after they are collected.

```mermaid
flowchart TD
    A["Choose user journey and correctness constraints"] --> B["Record workload and baseline"]
    B --> C["Locate bottleneck with evidence"]
    C --> D["Change one variable"]
    D --> E{"Correctness and performance verified?"}
    E -->|No| C
    E -->|Yes| F["Roll out with guardrails and watch the same signals"]
```

## 3. Profiling and benchmarking tools

| Tool | Practical control and common mistake |
| --- | --- |
| Browser Network and Performance | Compare transfer size, cache behavior, TTFB, waterfall and main-thread activity. A long TTFB includes more than CPU time on the API. |
| React Profiler | Compare commits for the same interaction and dataset. Development rendering behavior affects counts. Use an appropriate profiling build when drawing production conclusions. |
| dotnet-counters / dotnet-trace | Collect coarse CPU, GC, allocations, thread pool and exceptions first. Sample a narrow window to identify hot stacks or waits. Instrumentation itself has cost. |
| SSMS and Query Store | Compare actual plan, logical reads, row estimates, waits, and plan changes. Verify Query Store configuration before assuming it has history. Run expensive experiments in a controlled SQL Server environment. |
| Load driver and microbenchmark | Use a load driver for mixed endpoints, bursts and tails. Use a microbenchmark for an isolated transform. The latter excludes auth, network, SQL and queues. |

**Illustrative local commands** for an authorized synthetic environment:

```text
dotnet-counters monitor --process-id <pid> --counters System.Runtime
dotnet-trace collect --process-id <pid> --duration 00:00:30
```

Capture counters during the same load phase you use for a trace. If the thread queue grows while CPU stays moderate, inspect blocked threads, waits and dependencies before changing thread settings. If allocations spike without a growing retained heap, inspect buffering and per-request allocations before concluding there is a leak. Restrict capture duration and protect artifacts. [ASP.NET Core performance guidance](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/best-practices?view=aspnetcore-10.0) · [.NET thread-pool diagnosis](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/debug-threadpool-starvation)

## 4. ASP.NET Core throughput and backpressure

Follow an API call from routing and authentication to service and repository. In the baseline, `Program.cs` configures the request pipeline and fixed-window rate limiting. It returns HTTP 429 when the limiter rejects a request, with queue limits of zero in the configured windows. A request rejected at admission consumes less downstream work, but a request arriving just after a window reset can still contribute to a burst. In a multi-replica design, an in-process limiter has instance-local state. If a shared quota is a requirement, measure the existing behavior and evaluate a shared admission boundary. [Startup and limiter](../../LifeLink.Api/Program.cs#L88)

Use async I/O and pass cancellation to provider and EF operations where supported. Look for blocking waits in a measured hot path. Replacing a blocking call with `Task.Run` consumes a pool thread. Avoid running concurrent operations on one scoped DbContext. Add bounded concurrency only when work is independent and the downstream service has budget. Distinguish service time from time waiting for a thread, connection, or permit.

```mermaid
flowchart LR
    A["Browser or client"] --> B["Edge and API admission"]
    B --> C["Authenticated controller"]
    C --> D["Application service"]
    D --> E["EF Core and SQL Server"]
    D --> F["External provider if required"]
    D --> G["Hangfire enqueue if required"]
    G --> H["Worker and delivery channels"]
```

## 5. React performance and network costs

**Verified trace.** `RequesterDonationConfirmations.loadAllDonations` fans out requests with `Promise.all` across the request collection it loads. `DonorDonationConfirmation.loadData` uses `Promise.all` for distinct API resources and memoizes a lookup in `donationsByRequestId`. `ReviewedDonors` aborts superseded page reads with `AbortController`. These techniques address different limits. Parallel requests can shrink a waterfall while increasing concurrent database load. A memoized lookup can reduce repeated work on stable inputs. Cancellation avoids obsolete client work, and may reach the server through the transport and request token. [Requester confirmations](../../LifeLink.Client/src/features/dashboard/components/RequesterDonationConfirmations.jsx#L95) · [Donor confirmation UI](../../LifeLink.Client/src/features/dashboard/components/DonorDonationConfirmation.jsx#L96) · [Reviewed donors](../../LifeLink.Client/src/features/admin/components/ReviewedDonors.jsx#L7)

**Illustrative React example** for an expensive lookup confirmed by profiling:

```jsx
const rowsById = useMemo(
    () => new Map(rows.map(row => [row.id, row])),
    [rows],
);
const selected = rowsById.get(selectedId);
```

Use immutable inputs and verify the component renders correctly if the lookup is recomputed. A producer that allocates a new array every render can erase the benefit. Measure the same interaction before and after under representative list sizes. Use Network to decide whether batching, cancellation or route-level code splitting addresses the actual cost. Measure bundle and interaction changes separately. [React useMemo](https://react.dev/reference/react/useMemo)

## 6. Entity Framework Core and SQL Server

**Verified trace.** `BloodRequestRepository` uses read-only query paths with `AsNoTracking`. The open-request page executes `CountAsync` and a separate ordered `Skip`/`Take` query. In `BloodRequestService`, `GetOpenRequestsAsync` maps the selected requests through `MapToResultAsync`, which obtains a confirmed donation count per request. This is a source-verified pattern that can cause command growth with page size. The relative cost has not been measured. A candidate fix is a grouped count for the page IDs, retaining rows with zero confirmations and the same authorization, filters and count meaning. [Paged repository](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L110) · [Mapping](../../LifeLink.Application/Services/BloodRequestService.cs#L245) · [Confirmed count lookup](../../LifeLink.Application/Services/BloodRequestService.cs#L536)

| Technique | Decide from evidence |
| --- | --- |
| Projection | Select fields needed for the screen and check payload size and SQL materialization. Verify the API still serves existing callers. |
| Tracking | Use read-only queries where entities do not need to be updated. Keep tracking or explicit write semantics on update paths. |
| Index design | Compare actual plans, logical reads, estimates and histogram skew. Index leading keys chosen from the actual predicates and order. Measure write, storage and maintenance costs. |
| Offset vs cursor | Offset supports jump-to-page. Keyset can reduce deep-page work with a stable unique order. It changes navigation and does not automatically provide a snapshot. |
| Set-based writes | `ExecuteUpdateAsync` is useful for conditional transitions. It executes directly, so reread or reconcile tracked state before relying on it. |

**Illustrative EF Core keyset query** for a forward-only feed with synthetic requester and cursor inputs. The ordering columns and tie-breaker match the predicate.

```csharp
var next = await db.BloodRequests.AsNoTracking()
    .Where(row => row.RequesterId == requesterId &&
        (row.CreatedAt < beforeTime ||
         (row.CreatedAt == beforeTime && row.Id < beforeId)))
    .OrderByDescending(row => row.CreatedAt)
    .ThenByDescending(row => row.Id)
    .Select(row => new { row.Id, row.CreatedAt })
    .Take(pageSize)
    .ToListAsync(cancellationToken);
```

Clamp the page size upstream and derive the cursor from the preceding returned row. Data changes between pages can still change what is visible. Inspect generated SQL and a plan with representative data. Verify ties, scope, and first/last page behavior before considering this proposal. [EF Core efficient querying](https://learn.microsoft.com/ef/core/performance/efficient-querying) · [EF Core pagination](https://learn.microsoft.com/ef/core/querying/pagination)

**Illustrative SQL Server diagnostic** for a disposable fixture with a synthetic request ID. Turn on the actual execution plan in SSMS before running the read.

```sql
SET STATISTICS IO, TIME ON;

DECLARE @RequestId int = 42;
SELECT Id, Status
FROM dbo.RequestResponses
WHERE BloodRequestId = @RequestId
ORDER BY Id;

SET STATISTICS IO, TIME OFF;
```

Compare logical reads, plan shape and elapsed time across fixture distributions. To investigate a real EF path, first capture its generated SQL and actual command shape. This standalone read exists to demonstrate the measurement procedure. Run it under the same SQL Server configuration for both sides of any comparison.

```mermaid
flowchart TD
    A["Observe generated SQL and count command calls"] --> B{"Query fan-out or expensive command?"}
    B -->|Fan-out| C["Trace callers and group repeated work"]
    B -->|Expensive command| D["Compare plan estimates, actual rows, reads and waits"]
    C --> E["Verify identical result semantics"]
    D --> F["Test query shape or index against representative data"]
    E --> G["Measure command count, latency and downstream impact"]
    F --> G
```

## 7. SQL Server geography and donor search

**Verified trace.** `BloodRequestsController.GetNearbyDonors` scopes the saved request to the requester. `DonorService.GetNearbyDonorsAsync` supplies search inputs to `DonorRepository.GetNearbyDonorsAsync`. The repository creates a hospital point, constrains available, verified, compatible donors within radius, excludes active commitments, counts matches, and orders the page by distance then donor ID. The outreach query is a separate path with its own eligibility and ordering. Keep the distinction when measuring or refactoring. [Controller](../../LifeLink.Api/Controllers/BloodRequestsController.cs#L293) · [Donor service](../../LifeLink.Application/Services/DonorService.cs) · [Spatial search](../../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L294) · [Outreach selection](../../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L410)

**Proposed investigation.** Capture actual SQL and an execution plan using SQL Server and synthetic coordinates. Vary geographic density, blood group, radius and page depth independently. Check geography SRID 4326, longitude/latitude order in points, meter/kilometer conversion, null location handling and deterministic ties. Inspect the real index catalog and plan. The model declares a Location index; its presence does not establish a deployed spatial index or plan selection. Compare count and page costs separately. If the client can accept a “more results” cursor, measure a bounded page-plus-one query and compare permissions, membership and ordering. [Model](../../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs#L222) · [SQL Server spatial indexes](https://learn.microsoft.com/en-us/sql/relational-databases/spatial/spatial-indexes-overview?view=sql-server-ver17)

## 8. Caching, freshness, and payload design

**Verified trace.** `Program.cs` registers `IMemoryCache` and singleton `DonorCacheVersion`. `CityService.GetAllAsync` caches the city list for ten minutes and `CreateAsync` removes the cache entry after insert. `DonorService` uses thirty-second, versioned keys for donor by ID, donor by user and available donors by city and group. Registration and profile updates invalidate via `DonorCacheVersion`. Nearby search delegates to its repository without that cache path. A version increment applies within a process. Older entries remain eligible for normal cache eviction or expiry even after their keys stop being read. [Cache registration](../../LifeLink.Api/Program.cs#L44) · [City service](../../LifeLink.Application/Services/CityService.cs) · [Donor service](../../LifeLink.Application/Services/DonorService.cs) · [Version implementation](../../LifeLink.Application/Services/DonorCacheVersion.cs)

Cache only after naming the consumer, key, freshness contract, and invalidation event. A public fingerprinted asset can tolerate a long cache lifetime. A requester-scoped result is authorization-sensitive, and donor availability changes with commitments, profile edits, and cooldown. A cached search can support discovery only if the write path still validates current eligibility. A cache hit must never grant permission or bypass a workflow invariant.

| Candidate, proposed | Guardrail and measurement |
| --- | --- |
| Reference data | Measure the existing cache hit rate. Evaluate whether cross-instance freshness requires a shared version or an invalidation signal. |
| Nearby query | Prefer reducing SQL work before caching person-linked results. If evaluated, define tenant/actor scope, request version, parameters, invalidation and rapid eligibility changes. Count stale outcomes as well as hits. |
| React assets | Measure actual cache headers, bundle transfer and code execution. Verify old clients across a deploy and refresh. |
| Large responses | Project fewer fields and paginate first. Assess compression on representative traffic and validate CPU and intermediary behavior. |

```mermaid
flowchart LR
    A["Request uses process-local cache"] --> B{"Entry present for current key?"}
    B -->|Yes| C["Use cached read data within contract"]
    B -->|No| D["Load SQL data and store with expiry"]
    E["Write completes"] --> F["Invalidate locally"]
    F --> G["Other replicas may retain earlier data"]
```

## 9. Transaction scalability and correctness

**Verified trace.** `DonationService.ConfirmDonationByDonorAsync` coordinates on the parent request and validates active donation capacity. `ConfirmDonationByRequesterAsync` updates confirmation, request fulfillment and donor cooldown within the unit-of-work flow. `RequestResponseRepository.LockDonorForCommitmentAsync` is reused across response and invitation acceptance. Capacity contention on one request and commitment contention on one donor are different key spaces. [Donation service](../../LifeLink.Application/Services/DonationService.cs#L31) · [Parent lock](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L56) · [Donor lock](../../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs#L192) · [Unit of work](../../LifeLink.Infrastructure/Repositories/UnitOfWork.cs)

Compare two synthetic workloads: many donors against one near-full request, and the same concurrency across independent requests. Track waits, deadlock victims, lock duration and final invariants. Retain locking and conditional state checks while measuring. Reduce unnecessary round trips inside the transaction or shorten the critical section only after checking ordering and failure semantics. A retry after a lost response can repeat a committed operation. Check existing durable state or use a deliberate idempotency contract before replay. SQLite and mocks can exercise logic, while lock behavior requires SQL Server.

## 10. Hangfire queues and outreach throughput

**Verified trace.** `BloodRequestService.CreateBloodRequestAsync` writes the request before `EnqueueDonorNotification`. Hangfire storage and the application database use the same configured SQL connection string in the baseline. `BloodRequestDonorNotificationJob.ExecuteAsync` checks request state and coordinates, materializes matching donors, then awaits email and notification in a loop. Both jobs configure three retry attempts and log outcomes. Per-channel exceptions can be caught inside the job, so Hangfire success and successful delivery are separate outcomes. `BloodRequestExpirationJob` attempts a conditional claim or transition before sending the corresponding notification. [Request creation](../../LifeLink.Application/Services/BloodRequestService.cs#L52) · [Scheduler](../../LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs#L19) · [Outreach job](../../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs#L35) · [Expiration job](../../LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs#L28) · [Storage registration](../../LifeLink.Api/Program.cs#L205)

Measure enqueue-to-start age separately from job duration, then split donor selection, email, persistence and push. Add worker capacity only when the dependency budget, lock pressure, and completion rate support it. Proposed controls include bounded chunks, separate queues for urgent and bulk work, per-channel rate limits, and stable delivery keys. Revalidate eligibility and request expiry for delayed work. If reliable publication across save/enqueue is required, evaluate a transactional outbox and a replay-safe dispatcher.

```mermaid
flowchart LR
    A["Request row saved"] --> B["Hangfire enqueued"]
    B --> C["Worker starts"]
    C --> D["Eligible donors loaded"]
    D --> E["Email attempt"]
    D --> F["Inbox persistence and live push"]
    E --> G["Measure channel outcome"]
    F --> G
```

The branches represent channel outcomes. The current loop awaits its work sequentially.

## 11. SignalR connection and delivery scaling

**Verified trace.** `NotificationHub.OnConnectedAsync` joins a user group. `SignalRNotificationService.NotifyUserAsync` saves the notification before sending to the group. `NotificationRepository` serves a paged inbox and performs a set-based mark-all update. The client enables automatic reconnect. `NotificationContext` can fetch persisted rows separately from the push handler. [Hub](../../LifeLink.Api/Hubs/NotificationHub.cs) · [Persist then send](../../LifeLink.Api/Services/SignalRNotificationService.cs#L24) · [Inbox repository](../../LifeLink.Infrastructure/Repositories/NotificationRepository.cs) · [SignalR client](../../LifeLink.Client/src/core/signalr/notificationService.js) · [Notification context](../../LifeLink.Client/src/features/notifications/context/NotificationContext.jsx)

Persistent connections add memory and socket demand. Measure active connections, reconnects, fan-out cost, payload size, persistence latency, and delivery delay. Run a synthetic test with the client on instance A and a sender on instance B before accepting an expansion plan. The inspected startup registers `AddSignalR`. A cross-instance delivery layer was not verified. **Proposed** options include Azure SignalR Service or a supported backplane, plus an inbox refresh/reconciliation plan for disconnects. Verify the topology’s affinity and transport behavior. Durable inbox records can make events recoverable even when the client misses a live push. [SignalR hosting and scaling](https://learn.microsoft.com/en-us/aspnet/core/signalr/scale?view=aspnetcore-11.0)

## 12. AI dependency performance and cost

**Verified trace.** `DonorAgentService.ProcessMessageAsync` can call the provider over a loop bounded by `MaxToolCalls = 5`. `OllamaDonorAgentProvider.GetDecisionAsync` makes a non-streaming HTTP call and uses a configured client timeout. Startup registers a typed `HttpClient`. A per-call timeout and a bounded loop constrain separate dimensions. They do not establish one end-to-end turn deadline. Pre-checks or tool reads can add time. [Assistant orchestration](../../LifeLink.Application/Services/DonorAgentService.cs#L37) · [Ollama provider](../../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs#L46) · [HTTP client registration](../../LifeLink.Api/Program.cs#L376)

Test one-call and multi-call turns with a provider stub, then use approved test capacity to measure actual provider latency. Collect elapsed time, call count and error type without logging prompts, tool results or donor data. **Proposed** controls include a turn deadline, bounded concurrency, a shorter context budget and a clear busy/timeout response. Rebudget each downstream call against remaining time. Streaming could improve time to first visible output but changes response handling and must preserve validation and safe tool orchestration.

**Illustrative C# deadline** around an async service boundary:

```csharp
using var deadline = CancellationTokenSource.CreateLinkedTokenSource(requestAborted);
deadline.CancelAfter(turnBudget);
var response = await assistant.SendAsync(message, deadline.Token);
```

Provide a positive configured budget and propagate the token to provider, tools and data access. A token sets a cooperative cancellation boundary. Use a delayed stub to demonstrate downstream cooperation, and distinguish caller abort from the turn’s deadline when choosing the API response.

## 13. Capacity planning, deployment and performance regression

**Verified deployment evidence.** The `deployment/azure-vercel` ref contains `.github/workflows/deploy-api.yml` with build/test/publish/deploy steps and `LifeLink.Client/vercel.json` with API, hub and SPA rewrites. The docs branch uses the application baseline for source traces. The repository’s metric ledger leaves reliability and performance unmeasured. Azure autoscale rules, live sizing, telemetry export and production capacity were not verified. Use `git show deployment/azure-vercel:.github/workflows/deploy-api.yml` and `git show deployment/azure-vercel:LifeLink.Client/vercel.json` to inspect release behavior. [Deployment guide](12-CICD-GITHUB-ACTIONS-AZURE-VERCEL-LEARNING-GUIDE.md) · [Evidence ledger](../archive/METRICS_AND_EVIDENCE.md)

**Proposed rollout plan.** Run baseline, sustained mixed load, spike, soak and dependency-slowdown tests against synthetic data. Use an independently scheduled arrival rate when measuring overload, record offered and completed work, and count errors and refused work. Run a separate workload for realtime connections. Set user-facing objectives and queue-age budgets after collecting evidence. Compare marginal improvement when changing web replicas, workers, or SQL capacity. Measure whether a larger connection pool trades app waits for database saturation. Keep rollback and schema compatibility in the release plan.

```mermaid
flowchart TD
    A["Set a journey objective from measured demand"] --> B["Replay representative synthetic workload"]
    B --> C{"First saturated boundary?"}
    C -->|Web host| D["Evaluate larger host or additional replicas"]
    C -->|SQL| E["Evaluate queries, locks and database capacity"]
    C -->|Queue or provider| F["Evaluate rate limits, isolation and worker budget"]
    D --> G["Check shared dependencies and correctness"]
    E --> G
    F --> G
    G --> H["Canary with measured rollback criteria"]
```

## 14. Practical LifeLink performance case studies

All reports are **hypothetical**. Each diagnosis is a testable hypothesis. Source links identify the implementation to inspect.

### Case 1 — Open requests get slower as the page grows

- **Symptom and expectation.** Larger pages appear disproportionately slow. Requests should display accurate confirmed units including zero.
- **Evidence and isolation.** Compare SQL command counts by page size. Attribute the initial total and page statements separately from confirmed-count queries using sanitized command timings. If count growth matches the mapping loop but count time is small, continue investigating the query plan and serialization.
- **Proposed fix and regression.** Batch confirmed totals for page IDs when they drive the measured cost. Verify page metadata, confirmed-vs-pending treatment, missing count rows, role scope, and command count at two page sizes. Track tail latency and SQL reads alongside any rollout. [Mapping loop](../../LifeLink.Application/Services/BloodRequestService.cs#L245) · [Count implementation](../../LifeLink.Infrastructure/Repositories/DonationRepository.cs#L77)

### Case 2 — Nearby donor search is slow in a dense area

- **Symptom and expectation.** Large-radius requests take longer although response size is bounded. Preserve eligibility and distance ordering.
- **Evidence and isolation.** Use identical actors and controls varying only radius or density. Capture count time, page time, plan, logical reads, and actual index usage. Check that ordering and pagination behavior account for same-distance rows.
- **Proposed fix and regression.** Test one plan or query contract change at a time. Consider fewer exact counts only with a deliberate API/UI contract change. Run SQL Server tests for known points, nonmatching donors, and stable ties. [Nearby SQL path](../../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L294)

### Case 3 — Requester confirmation dashboard sends a burst at startup

- **Symptom and expectation.** The first render stalls when an account has many requests. Relevant confirmations should still be reachable.
- **Evidence and isolation.** Inspect Network initiators and waterfall for `loadAllDonations`. Compare a small account and a large synthetic account. Check the completion time of the last request and server-side errors rather than assuming React itself is slow.
- **Proposed fix and regression.** Prioritize visible requests or propose a paged requester-scoped aggregate. Exercise partial failure and selection changes. Compare requests per screen and time to useful render. Test role and ownership on a new aggregate. [Requester confirmation component](../../LifeLink.Client/src/features/dashboard/components/RequesterDonationConfirmations.jsx#L95)

### Case 4 — Admin table responds late after fast page changes

- **Symptom and expectation.** Late responses arrive after the operator chooses a newer page. Only the newest page should be displayed.
- **Evidence and isolation.** Throttle two requests with distinct response delays, watch cancellation and React commits, and inspect whether work stops in the API and SQL. A canceled browser request can still correspond to work already executed.
- **Proposed fix and regression.** Preserve the current abort and request-identity safeguards. Repair propagation if evidence shows it is lost across a boundary, and bound the query size. Assert the newest result under deterministic overlap. [Reviewed donors UI](../../LifeLink.Client/src/features/admin/components/ReviewedDonors.jsx#L7) · [Reviewed donors query](../../LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs)

### Case 5 — A near-full request becomes a hot row

- **Symptom and expectation.** Simultaneous donor submissions wait or fail. Accepted submissions must respect remaining capacity.
- **Evidence and isolation.** Run same-key and different-key scheduled overlap on SQL Server. Record waits and deadlock graphs if present, inspect lock order and independent committed state. Distinguish expected conflicts from provider deadlocks.
- **Proposed fix and regression.** Shorten a proven expensive read or reduce unnecessary protected work while preserving the check-and-write invariant. Verify capacity, uniqueness and cooldown paths under failure and retry. [Donation service](../../LifeLink.Application/Services/DonationService.cs#L31) · [Parent lock](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L56)

### Case 6 — Outreach queue age rises after several large requests

- **Symptom and expectation.** API creation remains responsive but users see outreach later. Separate publication, queue wait, selection and delivery.
- **Evidence and isolation.** Trace save, enqueue, job start and each channel with fake providers. Compare donor fan-out distribution and shared SQL workload. A caught channel error can make a successful job count misleading.
- **Proposed fix and regression.** Bound batch size and concurrency based on the limiting service. Revalidate eligibility, introduce replay-safe channel identity when needed, and test expiry and partial delivery. Watch backlog age and useful completions. [Scheduler](../../LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs#L19) · [Outreach loop](../../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs#L109)

### Case 7 — Expiry sweep competes with urgent outreach

- **Symptom and expectation.** A large batch of overdue synthetic requests coincides with late outreach. Processing order and timeliness should be explicit.
- **Evidence and isolation.** Compare enqueue-to-start age and per-step durations for both jobs. Capture storage waits and count claimed rows, skipped rows and delivery failures. Check whether reminder work delays the expiry stage.
- **Proposed fix and regression.** Evaluate bounded sweeps or queue isolation while retaining conditional claim and transition semantics. Test overlapping workers and a channel failure after a claim. Track expiry lag and missed reminders separately. [Expiration job](../../LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs#L28) · [Conditional updates](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L184)

### Case 8 — Live delivery becomes inconsistent after adding replicas

- **Symptom and expectation.** Some clients see new inbox rows only on refresh. Live delivery should reach the authorized group across the tested topology.
- **Evidence and isolation.** Put a synthetic client on one instance and send from another. Check hub authentication, group identity, SignalR transport, send result and persisted inbox ID.
- **Proposed fix and regression.** Add a supported cross-instance delivery layer only if the topology test confirms the gap. Verify replay and reconnect reconciliation and enforce user isolation. Test node restart and scale-in. [SignalR hub](../../LifeLink.Api/Hubs/NotificationHub.cs) · [Persistence and push](../../LifeLink.Api/Services/SignalRNotificationService.cs#L24)

### Case 9 — Assistant tail latency grows on multi-tool turns

- **Symptom and expectation.** Some prompts wait substantially longer than others. The application should finish or return an actionable error within its intended budget.
- **Evidence and isolation.** Compare pre-check, each provider call, each tool read, and final serialization using a provider stub. Vary slowdown and iteration count independently. Inspect timeout mapping without logging prompts.
- **Proposed fix and regression.** Enforce an end-to-end deadline, then limit work at the exhausted boundary. Assert client cancellation, deadline error and unaffected core donation workflows. [Assistant loop](../../LifeLink.Application/Services/DonorAgentService.cs#L37) · [Provider timeout](../../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs#L46)

### Case 10 — City or donor results differ across API instances

- **Symptom and expectation.** A read immediately after a verified update differs on two nodes. Results should follow the stated freshness policy.
- **Evidence and isolation.** Prime both process caches with synthetic data, mutate through the authorized path on one node, and compare the same read on both. Observe version, TTL and repository calls. Separate caching from database replication or route differences.
- **Proposed fix and regression.** Remove the stale path if it requires strong freshness, or define a shared invalidation/TTL strategy and acceptable staleness. Test fresh DB fallback, version changes and concurrent misses. [City cache](../../LifeLink.Application/Services/CityService.cs) · [Donor cache](../../LifeLink.Application/Services/DonorService.cs) · [Version source](../../LifeLink.Application/Services/DonorCacheVersion.cs)

### Case 11 — More API replicas fail to improve throughput

- **Symptom and expectation.** Web CPU decreases after adding replicas but tail latency rises and SQL waits grow. The scaled configuration should improve completed work within the error budget.
- **Evidence and isolation.** Hold workload constant. Compare total SQL connection pressure, pool waits, job load, plan changes and browser-to-API timing. Separate rate-limit rejection from SQL timeouts.
- **Proposed fix and regression.** Target the first saturated resource and limit total database concurrency. Canary across a fixed live workload slice only after a representative synthetic run. Define rollback criteria and keep Azure/Vercel release evidence separate from observed telemetry. [API registration](../../LifeLink.Api/Program.cs#L192) · [Deployment guide](12-CICD-GITHUB-ACTIONS-AZURE-VERCEL-LEARNING-GUIDE.md)

## 15. 75 performance and scalability interview questions with answers

Start with measurements, then follow each layer to planning and regression prevention. Scenario answers connect a symptom to an experiment, source evidence, a safe change and a way to verify it.

### Performance fundamentals and methodology

1. **How do performance and scalability differ?** Performance describes latency, throughput and resource consumption at a workload. Scalability describes how those change as demand or available capacity grows. Measure across multiple load points to see where headroom disappears.
2. **Why record both p50 and p99?** The median describes a typical result and p99 exposes delays affecting a smaller fraction of users. Distinct queues or lock waits can push up the tail while the median is unchanged. Report sample count and errors with both.
3. **When is Little’s Law useful for capacity estimates?** In a stable system it links mean number of work items to throughput and mean time for the same boundary. Apply it to completed work under steady conditions. A growing backlog makes the steady-state estimate misleading.
4. **How would you prioritize a fast but frequently called path?** Measure total time or resources across its call volume and check whether that pressure limits an important journey. Optimize the highest impact cost with a clear baseline, even if it is individually faster than a rare endpoint.
5. **What is the difference between service time and response time?** Service time covers execution at the chosen boundary. Response time includes waiting such as queue entry, network, or pool acquisition depending on the measurement. Measure both to avoid tuning computation when waits dominate.
6. **Why must load tests include failures and request rejection?** Successful-only latency may look better as slow requests time out or are shed. Publish offered load, completion throughput, failures and rejection by reason. Compare those with latency and correctness to tell useful service from apparent speed.
7. **What is a meaningful performance regression?** A repeatable change beyond noise that worsens a user objective, saturation threshold, resource budget or queue delay. Define the workload and acceptable variation in advance and check that functional outcomes remain correct.
8. **What should an interview answer include when no benchmark exists?** Describe the source mechanism, a measurable hypothesis, test controls and the expected correctness checks. State which observations would disprove the hypothesis. Keep any numerical examples clearly synthetic.

### Profiling, measurement and load testing

1. **When would you use a microbenchmark in LifeLink?** Use it for a pure mapping or lookup with stable inputs. Profiling a whole request requires a workload with ASP.NET Core, SQL and external waits. An improvement to a microbenchmark is useful only if that work matters in the real path.
2. **How would you test cold start separately from steady state?** Capture startup, first request, dependency initialization and subsequent warm runs across the same build. Use consistent restart behavior and dataset. This keeps one-time compilation and pool initialization from distorting the sustained-load comparison.
3. **How do closed-loop and fixed-arrival load tests differ?** A closed-loop client waits for a completion before issuing another operation, so it may offer less work when the system slows. A fixed-arrival design maintains the intended schedule within driver capacity and exposes queueing. State which arrival model you used.
4. **How do you avoid reading too much into one trace?** Capture a matched healthy and slow interval, confirm the workload and repeat. A CPU sample represents observed stacks in its interval and can underrepresent off-CPU waits. Correlate trace evidence with counters and external timings.
5. **The API is slow with low CPU. What would you check?** Symptom: tail latency rises under load. First: compare thread queue, dependency and pool timings. Tools: counters, traces and SQL waits. Isolate queued work from slow remote I/O. Fix the demonstrated wait, then repeat at the same arrival rate to verify recovery.
6. **Why run a soak test after passing a spike test?** A spike tests admission and burst recovery. A soak can reveal growing memory, stale connections and accumulating queue age over time. Compare stable recurring operations and health signals under a bounded sustained workload.
7. **How do you profile without leaking sensitive data?** Collect durations, counts and narrowly scoped redacted metadata. Avoid prompts, identifiers and payloads in diagnostic tags. Restrict dump and trace access, set capture duration and retention, and favor synthetic tenants and data.

### ASP.NET Core throughput and backpressure

1. **How does asynchronous I/O improve API capacity?** Awaiting asynchronous I/O lets a worker return to the pool while an operation is outstanding. It does not shorten the dependency’s own work. Capacity can still be bounded by SQL connections, remote concurrency and memory used by in-flight requests.
2. **Why can Task.Run make a blocking request worse?** It moves the blocking work to another pool work item and adds scheduling. Diagnose the dependency and use its genuine asynchronous APIs if available. Long CPU work needs deliberate placement and a measured capacity budget.
3. **How do you propagate cancellation through an API call?** Pass the request token to service, EF operations and outbound calls. Distinguish caller cancellations from independent timeouts and preserve transaction cleanup. Verify cancellation at each boundary because client abort does not prove the downstream operation stopped.
4. **What does LifeLink’s zero rate-limiter queue imply?** A rejected request does not wait in that limiter for a permit, and the app provides 429 semantics. Measure rejected traffic and dependency protection together. Zero queueing at admission still leaves other queues at the network, worker and database layers.
5. **How does fixed-window limiting differ from concurrency limiting?** A fixed window counts arrivals during a period and can admit adjacent bursts near reset. Concurrency limiting bounds outstanding work. Choose based on the resource to protect and preserve distinct HTTP responses and retry expectations.
6. **How do you choose an outbound HTTP timeout?** Start with the route’s end-to-end deadline and reserve time for application and data work. Set a dependency-specific budget using observed latency, and connect it with caller cancellation. Keep timeout and upstream failures distinguishable.
7. **When would response compression be worth testing?** Test it for sizeable compressible payloads after checking that fields and page size are needed. Measure transferred bytes and server CPU under representative concurrency. Include browser and proxy behavior in the experiment.
8. **What does a growing thread-pool queue tell you?** It shows work is waiting to execute but does not establish why. Compare CPU, thread counts and blocked stacks. A saturated host, sync-over-async and a downstream limit each require different evidence and remedies.

### React and browser performance

1. **How do you distinguish slow React rendering from a slow API?** Compare Network duration and response arrival with a profiler trace for the identical interaction. Delayed data may dominate time before commits, while long commits point to client work. Measure useful UI readiness in addition to both.
2. **When is useMemo appropriate in a component?** After profiling repeated costly pure computation on stable inputs. Compare time saved with cache complexity and ensure correctness if React recomputes. Fresh array or object dependencies on every render can negate the benefit.
3. **What is the trade-off in the requester dashboard’s Promise.all pattern?** It launches independent calls together, avoiding their sequential latency. As the request list grows it can increase concurrent backend work, and one rejection rejects the aggregate promise. Measure fan-out, partial failures and UI needs before changing it.
4. **How does cancellation help the reviewed-donor page?** The abort controller signals superseded reads and guards against stale results. Check the control flow and response identity with an intentionally delayed first call. Verify the network and server behavior independently before claiming server resource savings.
5. **How do you handle a large list after pagination alone is insufficient?** Profile reconciliation and DOM work, then evaluate virtualization if many rows still mount at once. Preserve focus behavior, accessibility and row identity, and test real viewport and scroll patterns.
6. **What do you compare before introducing route-level code splitting?** Measure initial asset transfer, parse and execution alongside the lazy route’s new first-entry delay. Bundle analysis and cold/warm navigation help decide whether deferring code improves the user journey.
7. **How would you reduce a request waterfall without overloading the API?** Identify independent and dependent calls first, then batch related reads or cap parallelism based on the measured backend budget. Test partial failure handling and prioritize the first usable content. Recheck count, tail and SQL pressure.

### EF Core, SQL Server and geospatial queries

1. **How does the open-request listing exhibit query fan-out?** The repository selects the page and total, then the service retrieves confirmed counts inside per-row mapping. Confirm command growth with traces and relative cost with timings. An aggregate for the page IDs must preserve zero counts, filters and request scope.
2. **When is no-tracking a good fit?** For reads that do not update entities through the same tracker. It can save tracking and snapshot work. Compare duplicate materialization and payload cost, and preserve tracked or explicitly managed writes where required.
3. **What is the first thing to inspect in a poor SQL plan?** Compare estimated to actual cardinality at the expensive operations, then read joins, lookups, scans and runtime warnings in context. Use logical reads, waits and repeat measurements. A scan can be the right choice when most rows qualify.
4. **What does a covering index trade off?** It may avoid lookups by supplying fields needed for the query, at the cost of space and write maintenance. Model the query’s filters and sort, then compare reads and writes under representative traffic.
5. **When would you keep offset paging?** When arbitrary page jumps or existing numbered navigation justify it and measured depth cost is acceptable. Ensure a unique stable order. If you move to a cursor, test its correctness under tied sort keys and changing data.
6. **How can the count query dominate a spatial search?** A small page still asks for the exact number of eligible donors. The count can evaluate many candidates even when the page materializes few. Compare separate commands under realistic radius and density; consider fewer exact counts only if the UI permits it.
7. **What would prove SQL Server used a spatial index?** Actual SQL and an execution plan showing the relevant access path, supported by the catalog. The model declaration alone does not prove deployment or optimizer selection. Test meaningful parameter distributions and compare actual reads.
8. **Why do coordinates need correctness tests when optimizing donor search?** Wrong coordinate order, SRID or units can make a query appear faster by silently excluding donors. Seed known distances and boundary points and assert identical qualifying results, eligibility filters and tie ordering.
9. **When can a set-based EF Core update improve throughput?** When many rows share a change and the predicate represents the intended invariant. It avoids loading entities individually but executes directly and leaves tracked values unchanged. Inspect affected row count and transactional behavior.

### Caching and consistency

1. **What can safely distinguish a donor cache key?** Include the lookup kind and all normalized inputs, plus version or freshness semantics. The application already uses distinct donor-ID, user-ID and availability keys. Keep authorization in the serving path and never let one actor’s private payload leak through a shared key.
2. **What does a singleton cache version guarantee across replicas?** It provides a single version for participating services in one process. A different process has its own version and entries. A cross-instance freshness requirement needs an explicit shared design or a direct authoritative read.
3. **How does TTL differ from explicit invalidation?** TTL bounds the time an entry is kept under the cache policy. Invalidation responds to an observed change earlier. Combine them where useful and test read-after-write, concurrent fills and missed invalidations.
4. **How would you test a cache stampede?** Start multiple synthetic requests against the same cold key or just after expiry, and count origin calls. If simultaneous fills stress SQL, evaluate per-key single-flight or jittered expiry. Preserve cancellation handling, bounded memory and fallback after a failed fill.
5. **When should search results bypass a cache?** Prefer direct reads when updates are frequent, correctness depends on current eligibility, or cache keys cannot safely capture authorization and input. Compare the cost of the actual query before adding infrastructure, and revalidate eligibility on commitment writes regardless.
6. **How would you detect that caching improves hit rate but worsens outcomes?** Compare stale result incidents, memory growth and error paths under the same traffic, along with origin load and tail latency. Verify that any speedup holds across invalidations and restarts rather than only on a prewarmed test.

### Transactions, concurrency and contention

1. **Why does a shorter transaction often help throughput?** It reduces the time protected locks and connections are held and can lower waiting for other operations on the same key. Map the invariant first so the shortened region still covers the relevant read, validation and write.
2. **How do you find whether contention is tied to a single request?** Symptom: confirmations slow under overlap. First: compare same-request and distinct-request workloads. Tools: SQL waits and separate synthetic clients. Isolate the protected parent operation, shorten measured work, and assert capacity after all calls settle.
3. **What is the difference between a donor commitment collision and request capacity contention?** The first concerns one donor across competing workflows and uses the shared donor lock. The second concerns multiple writes against the same request capacity. Model and test the two separately before deciding which key or index is limiting.
4. **When would optimistic concurrency be preferable?** For infrequent collisions when detecting a changed row and returning or safely retrying a conflict is acceptable. A multi-row invariant can require a shared coordination strategy even with version checks. Compare contention and failure semantics.
5. **When should a deadlock retry be constrained?** Retry a known transient failure only with a bound, suitable delay and a fresh transaction that revalidates state. Check side effects separately. Avoid retrying a business rejection or unknown write outcome as though it were a rolled-back transaction.
6. **Why can a larger SQL connection pool increase contention?** More clients can reach the database at once, placing pressure on CPU, I/O and hot locks. If SQL is the bottleneck, the wait moves downstream. Compare useful throughput, pool wait and SQL saturation at a fixed offered load.
7. **How would you prove a concurrency optimization preserves correctness?** Reproduce synchronized overlap with independent SQL Server connections and verify durable invariants from a new scope. Include rollback, retry and distinct-key controls. Unit tests can verify rules, while provider tests demonstrate database behavior.

### Hangfire and SignalR scaling

1. **Why measure queue age separately from job duration?** Queue age shows time waiting before useful work starts. Job duration measures the work after a worker starts. A short job can still be late if backlog is high, while long processing can be caused by one external channel.
2. **What can make a succeeded outreach job a poor availability measure?** A caught channel exception may not fail the job, and a completed push does not prove the user received it. Measure attempts, durable inbox writes, channel failures and reconciliation alongside queue execution.
3. **How would you cap outreach fan-out without losing intended work?** Divide work into resumable chunks, define an ordering and deadline, and record stable per-channel identity. Validate fresh request and donor state when processing delayed chunks. Test replay, partial failure and provider rate limits under synthetic load.
4. **What risk comes from increasing workers when Hangfire shares SQL?** Storage polling and application commands can compete for SQL resources, and worker jobs issue more business queries and writes. Compare queue age and API latency at a fixed offered workload before and after changing worker count.
5. **Why is a reminder claim different from delivered status?** Claiming makes one execution responsible for the reminder, but delivery can fail afterward. Track a separate durable outcome if retries and reconciliation are requirements. Verify behavior after intentional failure between claim and send.
6. **How do you test a proposed SignalR scale-out design?** Place authorized synthetic clients across instances, produce notifications from other instances, and record live and inbox outcomes separately. Exercise reconnect and scale-in and verify isolation between users. One successful local client is only a control.
7. **Why can reconnect create additional load?** Many clients might renegotiate and refresh inbox data within the same short window. Test burst capacity and consider jittered repair or conditional pagination. Preserve timely reconciliation for missed notifications.
8. **How do you choose between a backplane and a managed SignalR service?** Compare connection ownership, topology and affinity requirements, operational burden, cost, region and failure recovery. Verify group delivery and authorization in the new topology. Measure infrastructure demand rather than choosing on anticipated scale alone.

### AI dependency optimization

1. **Why can an AI turn take longer than its provider timeout?** The timeout applies to an individual request. Multi-iteration turns, tool database calls and application work extend overall elapsed time. Define a turn deadline and budget each call by remaining time.
2. **How would you measure whether tool calling causes slow tail latency?** Symptom: a subset of turns are slow. First: compare single- and multi-call turns. Tools: safe stage timers and a controllable provider stub. Isolate provider from tool time, apply a targeted budget, and rerun identical prompt shapes without exposing their contents.
3. **What trade-off does streaming introduce for LifeLink’s assistant?** It can reduce time to first visible content without reducing total work. Validation, cancellation, UI parsing and tool decisions become more complex. Preserve orchestration contracts before adopting it.
4. **Why bound provider concurrency separately from HTTP admission?** One admitted user request may perform several provider calls, and the provider has its own throughput and memory limits. A separate bound reduces overload spillover. Measure rejection, deadlines and ordinary donation endpoint behavior independently.
5. **How can a test check AI latency without calling a live model?** Use a synthetic provider stub with deterministic delays, tool decisions and failures. Verify budget propagation and route outcomes. Actual model latency, tokens, cost and accuracy still require separate approved evidence.

### Production scaling and regression prevention

1. **What would justify scaling the API out horizontally?** A web-tier bottleneck dominates under representative demand and additional replicas improve useful work without moving failure to SQL, workers or SignalR. Verify shared state and connection behavior and measure the marginal change.
2. **When would vertical scaling be the better first experiment?** If one compact workload is CPU- or memory-bound and a larger host lets you test quickly with few topology changes. Compare capacity, resilience, rollout constraints and cost. Try it against the same measured workload.
3. **What does a healthy liveness response say about capacity?** The process responds to that check. It does not guarantee spare database connections, fresh queues or a functioning model provider. Use separate readiness and workflow measurements to diagnose a slowdown.
4. **What is a useful API and delivery service-level indicator pair?** Measure valid request creation outcomes within a defined deadline, and separately measure time from eligible publication to an observable inbox outcome. Define denominators and exclusions up front. An API-only metric hides outreach delays.
5. **How would you design performance rollout guardrails?** Compare same-journey latency, failure rate and downstream saturation across a stable control and a small rollout cohort. Define pause or rollback conditions before shipping. Ensure compatibility with data and schema already written.
6. **How would a Vercel rewrite complicate performance diagnosis?** The browser observes the edge path, which includes proxy routing before the upstream API. Compare browser TTFB, upstream request timing and response type. An unexpectedly served SPA document or redirect can invalidate endpoint timing comparisons.
7. **Why preserve a reproducible workload artifact?** Without request mix, data seed and environment, an apparent regression may come from workload drift. Save the scenario configuration and measured outputs without secrets. Repeat it before and after release to defend the conclusion.
8. **How do you choose a metric label without creating high cardinality?** Prefer route templates, bounded status groups, operation and deployment revision. Avoid IDs, coordinates, raw URLs and model text. Retain detailed per-request context only in appropriately scoped and protected diagnostic systems.
9. **What should an optimization regression test assert beyond duration?** Verify correct state, authorization, ordering and replay behavior and include a stable work assertion where possible, such as SQL command count for a fixed fixture. Keep noisy timing checks in an explicitly controlled performance environment.
10. **How would you explain a scalability experiment in an interview?** Describe the user journey, bottleneck hypothesis, controlled workload, change and evidence. Give measured results only if verified. Then explain trade-offs, failure handling and how the rollback would be evaluated.

## 16. Performance and scalability revision checklist

### Before measuring

- [ ] Define the user journey, correctness constraints and the test boundary.
- [ ] Record revision, data distribution, load model, environment, and dependency versions.
- [ ] Use synthetic identities and a realistic mix. Define warm and cold runs and a control.

### During investigation

- [ ] Record throughput, outcome mix, latency percentiles, errors and saturation together.
- [ ] Separate app execution, network, SQL waits, work queue age, and provider time.
- [ ] Check both common and worst-case inputs. Change one variable at a time.

### Before shipping an optimization

- [ ] Verify results, ordering, scope, role restrictions and concurrency invariants.
- [ ] Run representative SQL Server tests for spatial and transactional behavior when the change depends on them.
- [ ] Check shared dependency budgets when adding workers or replicas.
- [ ] Record where the result improves, where it regresses and how to roll back.

### After rollout

- [ ] Recheck the same journey and dependency signals with a comparable control.
- [ ] Compare error rates and tail latency with completed throughput.
- [ ] Check delayed effects such as queue age, cache freshness and reconnect load.

### Before an interview

- [ ] Explain the suspected bottleneck and the observation that would confirm it.
- [ ] Separate the verified code trace, hypothetical scenario, proposed change and measured result.
- [ ] Explain how you would know the optimization improved the user journey and preserved the workflow.
