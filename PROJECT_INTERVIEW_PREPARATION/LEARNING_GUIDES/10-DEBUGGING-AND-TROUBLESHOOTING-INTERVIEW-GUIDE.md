# LifeLink — Debugging and Troubleshooting Interview Guide

*Practical Debugging Techniques, Root Cause Analysis, Production Troubleshooting, and 75 Scenario-Based Interview Questions.*

**Evidence scope.** Application traces use the documentation branch’s source inherited from `develop` at `09c5fd5`. Cloud-specific configuration is identified as `deployment/azure-vercel` at `68fbf55`. **Source-verified** means the behavior is visible in code. **Hypothetical** means a practice scenario tied to that code. The case studies were not reproduced as incidents and this review did not run LifeLink, query a production database or test hosted behavior.

## 1. Debugging fundamentals

**Debugging** isolates why observed code behavior differs from what you expected. **Troubleshooting** also considers configuration, infrastructure, data and dependencies and may start with recovering service. **Testing** checks expectations systematically. A regression test makes a discovered failure repeatable after a repair. For LifeLink a browser saying “failed to load nearby donors” is a symptom; a saved request without coordinates, an expired session and an unavailable query can lead to similar UI output and need different fixes.

| Term | Example |
| --- | --- |
| Error | Mistake in reasoning or an error result/exception during execution |
| Bug or defect | An incorrect implementation or configuration that can cause a failure |
| Failure | An observed incorrect outcome, such as an authorized read returning an unexpected status |
| Incident | Disruption that warrants coordinated response and communication |
| Contributing factor | Condition that makes the failure more likely, prolonged or harder to detect |
| Functional issue | Result or state is wrong |
| Non-functional issue | Correct result is too slow, unreliable, expensive or hard to operate |

Reproduction establishes inputs, actor, data, version and timing. In development you can step through a synthetic request. In staging you should match relevant versions, provider and proxy behavior. In production prefer existing read-only telemetry and conservative mitigations. Recording a severity, impact window and last known good revision helps even when the failure cannot be reproduced locally. State a prediction, change one variable, collect a control result, and reject a hypothesis that fails. A plausible explanation alone is not a root cause.

## 2. A professional debugging methodology

1. Write observed and expected behavior, impact and earliest/latest UTC timestamps. Ask which operation failed and whether it committed.
2. Collect sanitized request method/path, status, timing, actor role, release revision, instance, and relevant state. Preserve evidence before changing anything.
3. Reproduce with synthetic inputs using the same important configuration. Include a known-good control. If production-only, narrow the difference and preserve examples without credentials or personal data.
4. Find the earliest boundary that disagrees with its contract. A successful API response and a stale React display are different from a missing HTTP request.
5. Predict a signal for one hypothesis. For example, if an owner-scoped lookup rejects the record, expect the action to execute and reach the lookup but see no accessible request.
6. Inspect source and execution using breakpoints, traces or measured timings. Determine whether middleware, application rules, SQL or an external dependency made the decision.
7. Isolate the smallest failing condition and verify why it is necessary. Avoid changing timeouts, query predicates and UI state together.
8. Implement the narrowest safe fix at the correct boundary. Address existing state, retries and compatibility if deployment changes the contract.
9. Write a regression test at the layer that can reproduce the failure. A repository mock cannot prove SQL Server locking.
10. Run targeted and neighboring checks. Test the normal path, the failure case and behavior after re-entry or retries.
11. Roll out reversibly when possible and watch the original symptom, adjacent metrics and side effects.

```mermaid
flowchart TD
    A["Define symptom, expected contract and impact"] --> B["Collect evidence and establish a control"]
    B --> C["Reproduce or narrow environment differences"]
    C --> D["Locate the first failing boundary"]
    D --> E["Predict and test one cause"]
    E --> F{"Does the evidence support the cause?"}
    F -->|No| D
    F -->|Yes| G["Make the smallest safe fix"]
    G --> H["Add regression coverage and validate"]
    H --> I["Monitor the original signal and nearby effects"]
```

## 3. Debugging tools and techniques

| Tool | Use and common mistake |
| --- | --- |
| Visual Studio breakpoints | Start in the expected action and place a second breakpoint after the suspected dependency. A breakpoint never hit may indicate pipeline rejection, an incorrect process, or mismatched source/PDB |
| Conditional breakpoint | Filter on a synthetic request ID or status. Avoid evaluating expensive expressions or secrets on a busy path |
| Locals, Autos and Watch | Locals shows current scope, Autos highlights nearby values, Watch follows a chosen expression. Inspect types, nullable fields and state without invoking mutating getters |
| Call Stack | Locate the caller, the dependency boundary and the first relevant app frame. Async continuations may appear as separate frames; examine exception inner chains |
| Step Into / Over / Out | Enter a relevant method, run a call without following its internals, or return to the caller. Do not step through framework frames when the action breakpoint already answers the question |
| Exception Settings | Break on thrown for a selected type during local reproduction, then check if an action later handles it. An early debugger break does not establish the response is 500 |
| Immediate Window | Evaluate a safe local expression, such as testing whether a form field is null. Do not call SaveChanges or enqueue work during inspection |
| Visual Studio Diagnostic Tools | Observe managed allocations, CPU and timing, then capture targeted profiles. Attach to a matching build and account for debugger overhead |
| Browser Network and Console | Preserve navigation history, filter Fetch/XHR and inspect method, initiator, status, timing, headers and body. Console aids diagnosis but a console message isn't the network contract. Avoid exporting raw HARs containing cookies or personal data |
| React DevTools | Inspect props, context, component state and Profiler commits. Development Strict Mode may run extra effects; verify cleanup rather than assuming duplicate production behavior |
| Swagger UI / Postman | Send a controlled request with a synthetic test identity and exact payload. Swagger/OpenAPI is development-gated in LifeLink. API clients do not reproduce browser CORS or SameSite enforcement |
| SSMS and execution plans | Use isolated representative SQL data, collect actual plan, reads and runtime under realistic parameters. Estimated plan costs are not measured durations. Actual plans execute the statement |
| Application logs and Git diff | Correlate by request time, revision and identifiers. Use `git log -- <path>` and `git diff <known-good> <suspect> -- <path>` to test the regression hypothesis. A nearby commit is a suspect, not causal proof |

**Illustrative C# probe.** In a local scratch app, place a conditional breakpoint inside the failure branch and a Watch on `supplied`. Use an empty pair and one present coordinate as separate controls.

```csharp
static bool HasValidCoordinatePair(decimal? latitude, decimal? longitude)
{
    var supplied = (latitude.HasValue, longitude.HasValue);
    if (supplied.Item1 != supplied.Item2)
        return false;

    return !latitude.HasValue ||
        (latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180);
}
```

This checks paired coordinates and bounds, without claiming coordinates are mandatory for every workflow. If an empty pair is intentionally valid at creation, rejecting it globally would break the contract. Fix the boundary rule and test absent, incomplete, valid and out-of-range values separately. LifeLink creates a request without coordinates but requires them when searching nearby. [Visual Studio debugging techniques](https://learn.microsoft.com/visualstudio/debugger/debugger-feature-tour), [LifeLink creation service](../../LifeLink.Application/Services/BloodRequestService.cs#L52)

## 4. Debugging ASP.NET Core Web APIs

### Follow the first boundary that fails

```mermaid
sequenceDiagram
    participant B as Browser Network
    participant E as Edge or local origin
    participant M as ASP.NET Core middleware and MVC
    participant C as Controller
    participant S as Application service
    participant D as SQL or upstream provider
    B->>E: Method, path and sanitized request
    E->>M: Forward to configured API
    M->>C: Invoke only after route, policy and binding
    C->>S: Identity and validated input
    S->>D: Query, write or upstream call
    D-->>S: Data, exception or cancellation
    C-->>B: Response through host or proxy
```

| Status | First distinction and LifeLink example |
| --- | --- |
| 400 | Binding/annotation error before the action, or a handled application rule such as an invalid radius. Compare response shape and action hit |
| 401 | No usable principal or unresolved required ID. Invalid login is also 401, with distinct frontend behavior |
| 403 | A valid identity lacks a role/permission, or the deployment ref rejects an unsafe request’s origin. Identify which component produced the result |
| 404 | No route, no record, or intentionally inaccessible resource. Nearby donor search returns 404 if the requester-scoped request cannot be found |
| 409 | Incompatible workflow state where mapped. `RespondToInvitation` maps handled `InvalidOperationException` to Conflict |
| 422 | Conventional semantic validation status where an API deliberately defines it. The traced LifeLink input errors generally use 400; do not expect a 422 from these actions |
| 500 | Unexpected failure at app or hosting boundary. Capture exception type, inner chain and whether a transaction or post-commit action had completed |
| 503 | Distinguish API health response, handled AI provider failure, and proxy/host unavailability. Preserve body type and response origin |

**Actual write path.** `BloodRequestsController.CreateBloodRequest` requires `RequesterOnly`, obtains account ID from claims, constructs a command and calls `BloodRequestService.CreateBloodRequestAsync`. It catches `ArgumentException` and uses `CreatedAtAction` on success. In a synthetic request use one breakpoint at action entry, one at `BloodRequestRepository.AddAsync`, and one at result mapping. A binding failure never hits the first; a missing key or SQL write error needs the repository boundary. A request can have been persisted before an unrelated post-save read fails. Check committed state with an independent read before repeating a POST. [Controller](../../LifeLink.Api/Controllers/BloodRequestsController.cs#L36), [service](../../LifeLink.Application/Services/BloodRequestService.cs#L52), [repository](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L21)

```mermaid
flowchart TD
    A["Observe unexpected status or exception"] --> B{"Did app and action execute?"}
    B -->|No| C["Inspect route, auth, rate limit, model binding or host startup"]
    B -->|Yes| D["Break on exception and identify app boundary"]
    D --> E{"Was a durable write committed?"}
    E -->|Unknown| F["Verify with an independent read before retry"]
    E -->|Known| G["Separate business failure from read, provider or post-commit failure"]
    F --> G
    C --> H["Reproduce with a targeted control"]
    G --> H
```

The following **illustrative ASP.NET Core local diagnostic** can surround a dependency call you own. It is not existing LifeLink middleware.

```csharp
try
{
    await handler.HandleAsync(requestAborted);
}
catch (OperationCanceledException) when (requestAborted.IsCancellationRequested)
{
    logger.LogDebug("Caller cancelled diagnostic operation");
    throw;
}
catch (Exception ex)
{
    logger.LogError(ex, "Diagnostic operation failed for {Operation}", "SyntheticRead");
    throw;
}
```

It separates caller cancellation from a failure in a downstream operation; an upstream timeout can throw when the caller token is still active. Log once at the boundary best placed to diagnose, and avoid leaking details to HTTP responses. For DI, use the failed service type and constructor chain to find the missing registration or invalid singleton/scoped dependency in `Program.cs`. Use an exception breakpoint for null references, identify which value violated the contract, and fix the producer or handle legitimate absence explicitly. For JSON, inspect request and response Content-Type and field shapes before blaming serialization. Check for proxy HTML under an API URL. Disable no auth or validation to “make” a broken request succeed. [API guide](10-ASPNET-CORE-WEB-API-LEARNING-GUIDE.md), [startup](../../LifeLink.Api/Program.cs#L343)

## 5. Debugging React and frontend issues

1. In a synthetic session open Network, enable Preserve log, and exercise **Find Nearby Donors**. Check the method, request ID, radius/page, status, body and initiator. Distinguish a missing request, preflight error, transport error, valid empty page and app-generated error.
2. Trace `RequesterDashboard.loadNearbyDonors` → `bloodRequestService.getNearbyDonors` → shared Axios → `BloodRequestsController.GetNearbyDonors`. Compare a known-good saved request from the same account. Search uses saved request coordinates, not the browser’s current location.
3. If response data is correct, inspect state before and after the promise and confirm the rendered component uses the same request ID and payload shape. React setters schedule the next render. Reading a variable captured in the old handler does not read the next state.
4. Axios normalizes failures to `status`, `message` and `data`. A component that reads only `error.response?.data` after that normalization can lose the server’s diagnostic message. The nearby dashboard catch can display its generic fallback. Preserve useful client-facing errors without exposing server exceptions.
5. For overlapping requests inspect effect dependencies, cleanup and request identity. `ReviewedDonors` stores the result alongside the request object, aborts obsolete fetches and renders only the current result. Strict Mode can expose missing cleanup. Compare the requests and commits in tools rather than changing the dependency array speculatively.
6. For local/deployed differences inspect the loaded JS revision, Network request origin, response type, CORS preflight and cookie rejection reasons. The baseline uses a localhost URL, while the deployment ref selects relative `/api` in production. A cached bundle can call an old route. Compare with controlled cache bypass and deployed revision before clearing state broadly. Check browser storage and redirects without copying token values.

**Illustrative React and JavaScript example.** The effect uses a provided loader that accepts an AbortSignal.

```jsx
useEffect(() => {
    const controller = new AbortController();

    loadPage(pageNumber, controller.signal)
        .then(page => {
            if (!controller.signal.aborted) setPage(page);
        })
        .catch(error => {
            if (!controller.signal.aborted) setError(error.message);
        });

    return () => controller.abort();
}, [loadPage, pageNumber]);
```

A stable `loadPage` contract and the cleanup prevent outdated responses from winning after the page changes. Test by progressively changing input while a synthetic earlier response is delayed. Abort alone does not undo a server mutation. On a real form, verify actual payload types, absent values and server validation before changing React state behavior. [Dashboard](../../LifeLink.Client/src/features/dashboard/components/RequesterDashboard.jsx#L89), [request client](../../LifeLink.Client/src/features/bloodRequests/services/bloodRequestService.js#L34), [Axios](../../LifeLink.Client/src/core/api/apiClient.js), [reviewed donors](../../LifeLink.Client/src/features/admin/components/ReviewedDonors.jsx#L7), [React guide](11-REACT-LEARNING-GUIDE.md)

**Illustrative JavaScript response probe.** Use a synthetic same-origin route to inspect the response contract without dumping the body.

```javascript
async function inspectResponse(url, signal) {
    const response = await fetch(url, { signal, credentials: 'same-origin' });
    return {
        status: response.status,
        contentType: response.headers.get('content-type'),
        redirected: response.redirected,
    };
}
```

A JSON API call can resolve with HTML after a redirect or rewrite. Compare these fields with the Network redirect chain and the expected JSON media type before changing the parser. A rejected fetch has no HTTP response available to this code. Inspect the console, preflight and connectivity before assuming a server status. This probe is read-only and omits bodies and credentials from its output.

## 6. Database and EF Core debugging

| Symptom | Evidence and isolation |
| --- | --- |
| Wrong or empty rows | Verify SQL join keys, null semantics, status and actor predicates before tuning. For nearby donors compare saved coordinates, point longitude/latitude order, SRID 4326, nullable location, meters vs kilometers, compatible group and current commitment state |
| Unexpected SQL | Inspect `ToQueryString` on the query before enumeration and observe executed command shape/timing in a test environment. Count and page execute separately and need not share a plan |
| N+1 suspicion | Count commands for increasing page sizes. `BloodRequestService.MapToResultAsync` gets confirmed count for each mapped request, a source-based candidate for extra round trips |
| Missing index or slow query | Compare actual plans and reads with representative selectivity; verify the real catalog. A Fluent API index entry is not evidence of a deployed spatial index or plan usage |
| Unexpected tracked state | Inspect tracker entries, state and original/current values. `AsNoTracking` entities and mapped domain objects do not write themselves; set-based operations do not refresh tracked instances |
| SaveChanges failure | Examine `DbUpdateException` inner provider error and affected workflow. Compare FK principal existence, unique keys and current database schema. Do not relax a constraint to make invalid input pass |
| Migration/connection failure | Separate connectivity from schema/procedure compatibility. Develop has no tracked initial migration; the release ref contains an Azure baseline and exported schema |
| Transaction failure/deadlock | Identify operation order, affected keys, transaction boundaries and actual deadlock evidence. An ordinary validation conflict is not a SQL deadlock |

**Illustrative EF Core diagnostic** using a synthetic fixture. Do not emit actual parameters or actual user data in logs.

```csharp
var query = db.RequestResponses.AsNoTracking()
    .Where(response => response.BloodRequestId == syntheticRequestId)
    .OrderBy(response => response.Id)
    .Select(response => new { response.Id, response.Status })
    .Take(10);

var sqlForLocalInspection = query.ToQueryString();
var page = await query.ToListAsync(cancellationToken);
```

Inspect the bounded query shape and compare it to the executed command. Then check whether a filter applied after materialization explains extra work or incorrect paging. Do not enable sensitive-data logging in production.

**Illustrative SQL diagnostic** for a synthetic LifeLink database in SSMS. This is not SQL copied from the provider.

```sql
SET STATISTICS IO, TIME ON;

DECLARE @SyntheticRequestId int = 42;
SELECT Id, Status
FROM dbo.RequestResponses
WHERE BloodRequestId = @SyntheticRequestId
ORDER BY Id;

SET STATISTICS IO, TIME OFF;
```

Use Include Actual Execution Plan for an approved read on representative data. Compare estimates, actual rows, reads, sorts and predicate selectivity before proposing an index. For spatial SQL inspect both geography predicate and order in `DonorRepository.GetNearbyDonorsAsync`. Different data distribution or query parameters can legitimately produce different plans. [Spatial repository](../../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L294), [request mapping](../../LifeLink.Application/Services/BloodRequestService.cs#L536), [EF Core guide](08-EF-CORE-LEARNING-GUIDE.md), [EF Core performance diagnosis](https://learn.microsoft.com/ef/core/performance/performance-diagnosis)

```mermaid
flowchart TD
    A["Capture route, inputs and measured SQL time"] --> B["Inspect generated shape and executed command count"]
    B --> C{"Wrong rows or expensive work?"}
    C -->|Wrong rows| D["Check predicates, joins, nulls and spatial units"]
    C -->|Expensive| E["Inspect actual plan, reads, blocking and catalog"]
    D --> F["Compare a synthetic control and assert returned results"]
    E --> G["Change one query or index hypothesis and remeasure"]
```

## 7. Debugging authentication and authorization

1. **Compare login and the next authenticated request.** In DevTools, check whether `POST /api/auth/login` set the cookie, whether it was accepted, and whether `GET /api/auth/me` includes it. Inspect flags and browser rejection reason, not cookie content. The baseline sets Secure, HttpOnly and SameSite=Lax; the deployment ref uses SameSite=None and a same-origin rewrite.
2. **Check validation before policy.** `JwtBearerEvents.OnMessageReceived` reads `LifeLinkAuth`; standard JWT validation then checks issuer, audience, signing key and lifetime with zero clock skew. Confirm sanitized validation error categories, trusted config keys and host clocks. A missing or invalid token on a protected route produces a challenge. Do not decode and paste production credentials into external sites or relax validation to diagnose a failure.
3. **Check role and ownership separately.** An authenticated Donor can get 403 on an Admin policy. A valid Requester can get 404 on a nearby search for a request the service does not expose to them. Verify `sub`/`NameIdentifier` mapping and account versus donor profile ID. In React a non-login 401 triggers `auth:unauthorized`, clears context and can redirect through `ProtectedRoute`. The redirect is downstream evidence, not the original failure.
4. **Check hub handshake independently.** The authenticated hub uses the same cookie scheme. A working `/api/auth/me` narrows the problem to handshake routing/transport or hub state when negotiate/connect still fails. Inspect host/path, response and group join. Avoid inferring transport or receipt from a successful REST response.

[Cookie action](../../LifeLink.Api/Controllers/AuthController.cs#L37), [JWT configuration](../../LifeLink.Api/Program.cs#L291), [auth state](../../LifeLink.Client/src/features/authentication/context/AuthContext.jsx), [route guard](../../LifeLink.Client/src/routes/ProtectedRoute.jsx), [JWT guide](06-JWT-AUTHENTICATION-LEARNING-GUIDE.md)

## 8. Debugging background jobs and SignalR

### Hangfire — distinguish publication, execution and delivery

| Symptom | Investigation |
| --- | --- |
| No job ID | Creation saves before enqueue and schedules nearby outreach only with paired coordinates. Inspect enqueue failure logs and `HangfireBloodRequestNotificationScheduler.EnqueueDonorNotification` |
| Enqueued but not processing | Check job storage, active workers/heartbeats, queue and environment. Confirm the inspected dashboard represents the same SQL target as the producer |
| Failed or retrying | Inspect the exception and attempt history. Both job methods specify three automatic retries; a channel exception that gets caught may never trigger the job retry policy |
| Succeeded but no email or event | Read per-channel counters and skip conditions in `BloodRequestDonorNotificationJob.ExecuteAsync`. Missing location, expired/inactive request and zero eligible donors lead to deliberate outcomes |
| Recurring scan late | Confirm `blood-request-expiration` registration, host availability and queue latency. Compare UTC deadline with the scan cutoff. The worker sweeps eligible requests; there is no delayed job per request |
| Worker stopped after a deployment | Compare stored method signature and job argument format against worker binary version. Check DI activation, schema, cancellation and storage connectivity before retrying |
| Same business event processed twice | Compare job IDs, attempts and recipient/event records. Recovery and manual replay can repeat work. Expiration claims and conditional writes have guards; whole notification fan-out lacks verified per-recipient deduplication |

The `/hangfire` dashboard requires an authenticated Admin in source. Diagnose using existing state before requeueing work; retries may duplicate already delivered effects. [Job configuration](../../LifeLink.Api/Program.cs#L205), [scheduler](../../LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs), [outreach job](../../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs), [expiration job](../../LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs), [dashboard authorization](../../LifeLink.Api/Authorization/HangfireDashboardAuthorizationFilter.cs)

### SignalR — separate durable inbox from live push

`SignalRNotificationService.NotifyUserAsync` writes the inbox record before sending to `user_{userId}`. `NotificationHub.OnConnectedAsync` uses the authenticated user identifier to join that group. A send returned to the caller does not prove that a browser received it. Diagnose in this order: database inbox entry → current authenticated `GET /api/notifications` page → hub negotiation and connection → correct account/group → event name → browser handler and follow-up fetch. Compare two tabs only when the test calls for it; each tab can have its own connection.

`NotificationProvider` fetches after an incoming event and can add a temporary item on refresh failure. Observe whether a duplicate exists as two database rows, two events, or two local render items. `notificationService.onreconnected` logs its callback and does not itself refresh the inbox. No Redis/Azure SignalR backplane or durable client replay was found in the inspected implementation. If testing multiple workers, establish which host published and which owns the client. [Persist-before-send path](../../LifeLink.Api/Services/SignalRNotificationService.cs#L24), [hub](../../LifeLink.Api/Hubs/NotificationHub.cs), [notifications API](../../LifeLink.Api/Controllers/NotificationsController.cs), [React provider](../../LifeLink.Client/src/features/notifications/context/NotificationContext.jsx), [connection module](../../LifeLink.Client/src/core/signalr/notificationService.js)

## 9. Debugging concurrency and transaction issues

**Separate the invariants.** Different donors submitting for the same request can compete for remaining capacity; the donor submission path locks the parent request, counts active donations, and checks for an existing request/donor pair before writing. Requester confirmation locks the request and donation, counts confirmed records and updates fulfillment/cooldown in a transaction. Separately, a single donor accepting competing commitments is serialized through the shared donor profile lock in response and invitation acceptance. Invitation acceptance reads its parent request without the same parent update lock as the response path, so evaluate parent closure separately.

- **Lost updates and duplicates.** Inspect whether read–validate–write operations share a transaction or whether the write itself rechecks expected state. Unique keys protect the mapped row pair, not an invariant spanning another table.
- **Blocking vs deadlock.** A lock wait can finish normally; a deadlock is a cycle with a victim. Collect a deadlock graph from an authorized environment and follow lock order. `UPDLOCK, HOLDLOCK` in LifeLink applies to specific reads, not a global isolation setting. Verify actual database isolation options separately.
- **Rollback.** Follow `UnitOfWork.ExecuteInTransactionAsync` and separate in-transaction database work from post-commit notifications. A successful save on that context is not proof of final commit. A later notification failure does not undo a completed transaction.
- **Optimistic vs pessimistic.** A version or expected-state predicate detects a changed row at write time. Pessimistic coordination holds locks before writing. LifeLink uses targeted pessimistic locks and set-based conditional updates; no EF rowversion mapping was found in the inspected model.
- **Reproduce deliberately.** Use separate scopes/DbContexts and two synthetic actors against disposable SQL Server. Coordinate overlap with an explicit barrier, let the calls settle, reload with a fresh context and assert final capacity, commitment counts or rollback. A Moq test validates service calls and rejection behavior, not execution order or SQL lock semantics. SQLite’s fixture serves a different contract.

[Donation service](../../LifeLink.Application/Services/DonationService.cs#L31), [response acceptance](../../LifeLink.Application/Services/RequestResponseService.cs#L170), [invitation acceptance](../../LifeLink.Application/Services/DonorInvitationService.cs#L191), [shared lock](../../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs#L192), [unit of work](../../LifeLink.Infrastructure/Repositories/UnitOfWork.cs), [service conflict test](../../LifeLink.Tests/Services/RequestResponseServiceTests.cs#L428), [concurrency guide](09-SQL-SERVER-TRANSACTIONS-CONCURRENCY-LEARNING-GUIDE.md)

## 10. Logging, monitoring and production debugging

**Logging** records events and context. **Monitoring** watches known signals for threshold changes. **Observability** is the ability to infer internal state from available outputs when the cause was not predicted. **Structured logs** carry named fields so that a job and request can be queried across events. Use Debug for diagnostic detail, Information for normal transitions, Warning for abnormal recoverable states and Error for failed operations. Attach an exception object where useful, but log a sanitized summary and authorized identifiers. Do not log JWTs, connection strings, auth headers, raw donor contact information, raw AI text or SQL parameters carrying personal data.

| Source-verified in LifeLink | Interpretation |
| --- | --- |
| `ILogger` events in creation, Hangfire and AI controller paths | Request/job and per-channel evidence at selected boundaries. App-wide structured request logging is not implied |
| `/health/live` self check, `/health` aggregate with SQL connectivity | Check host and database reachability separately from workflow health |
| Admin Hangfire dashboard | Queue state, server state and job attempts for authorized operators |
| Browser/Hub lifecycle logs | Clues for connection and client handlers; payload logging in the client is a reason to review redaction |

**Proposed, not verified as implemented.** Add a bounded correlation scope covering HTTP request ID, business event ID and job ID. Context does not automatically flow from a browser REST call into a later Hangfire job; persist or carry a stable identifier. Distributed tracing can record spans for controller/SQL/upstream work and job links. Application Insights or OpenTelemetry can provide ingestion and dashboards if explicitly wired and configured with privacy/sampling controls. Verify export and permissions before counting telemetry coverage. Add metrics for request errors/latency, worker lag, failed channel attempts and notification reconciliation. An alert should point to an actionable symptom, timeframe and owner.

**Incident handling.** Record scope and UTC start time, compare release and dependency state, preserve evidence, choose a reversible mitigation, and verify recovery with the failing path and a control. **MTTD** measures elapsed time from incident onset to detection. **MTTR** can mean restore, recover or repair depending on the team; define the time anchors before calculating it. LifeLink had no verified incident timeline or configured Application Insights instrumentation/alerts in the inspected source and release materials. [Health mapping](../../LifeLink.Api/Health/HealthCheckEndpointExtensions.cs), [SQL health check](../../LifeLink.Api/Health/SqlServerHealthCheck.cs), [AI diagnostics](../../LifeLink.Api/Controllers/DonorAIController.cs), [deployment audit](../archive/DEVOPS_AND_DEPLOYMENT.md)

```mermaid
flowchart TD
    A["Detect and define affected workflow and scope"] --> B["Capture UTC timeline, revision and safe evidence"]
    B --> C{"Is the impact growing?"}
    C -->|Yes| D["Apply approved narrow mitigation and protect data"]
    C -->|No| E["Continue controlled diagnosis"]
    D --> E
    E --> F["Compare dependency, host, API and client signals"]
    F --> G["Verify recovery on the original failed path"]
    G --> H["Record cause, evidence and follow-up owners"]
```

## 11. Performance and memory debugging

1. **Establish a baseline.** Measure the same action, data size, environment and revision before changing code. Use request durations and percentiles under a defined load, SQL reads/command counts and browser Network timings. A local frontend build result does not describe production latency.
2. **Slow endpoint.** Separate network/edge time, API work and SQL/upstream wait. Vary page size and compare command counts for request list mapping. Confirm whether spatial COUNT or page query dominates independently. Check locks and waits if duration rises without more reads.
3. **High CPU.** Use a sampling trace to identify hot stacks. In a disposable environment examine repeated projection, JSON serialization or repeated processing before optimizing. Distinguish API CPU from local Ollama CPU/GPU and SQL Server CPU.
4. **Memory and GC.** Compare private memory, managed heap, allocation rate and GC after repeated controlled work. Heap growth between collections is normal. A leak needs evidence of retained objects or growing memory not reclaimed after comparable cycles. Large allocations can increase GC pressure without a leak. Look for roots such as a long-lived collection, connection handlers and timers before selecting a fix.
5. **Thread pool starvation.** Compare queue length, thread count and CPU. Blocking on `.Result`/`Wait()` or synchronous work can delay request continuations. Inspect stacks and verify whether the bottleneck is blocking, CPU or a remote dependency. Do not treat increasing threads as the primary remedy.
6. **Frontend cost.** Profile React commits and browser scripting/paint. Compare API requests per intended interaction. Version counters and notification bursts can trigger repeated GETs. Distinguish a duplicate subscription, expected refresh and Strict Mode development behavior. If adding coalescing, verify the final fetch still reflects the latest change.

Use Visual Studio Diagnostic Tools or .NET counters/traces in an authorized environment. Collection itself can add overhead and dumps can contain secrets, so use approved retention and access. Compare before/after with unchanged inputs. No LifeLink CPU, memory, query latency or production Web Vitals measurements were established. [.NET performance diagnostics](https://learn.microsoft.com/dotnet/core/diagnostics/), [ThreadPool starvation](https://learn.microsoft.com/dotnet/core/diagnostics/debug-threadpool-starvation)

## 12. Deployment and environment-specific debugging

1. Confirm Git SHA and deployed app revision. On `deployment/azure-vercel`, `.github/workflows/deploy-api.yml` is a six-step API workflow with Release tests before publish/deploy. The Vercel Git build is separate and the branch-specific `LifeLink.Client/vercel.json` maps API, hub and SPA fallback. A frontend-only change need not trigger the API workflow. Check target branch, runner and logs at the first failed step.
2. Diagnose startup before browser auth. Use authorized App Service startup logs and deployed health checks. Compare `ConnectionStrings__LifeLinkConnection` on the application baseline with `ConnectionStrings__LifeLinkDb` on the release line. Check presence, scope and network/DB access without quoting actual values. Match SDK/runtime and expected schema.
3. Distinguish living host, database connection and query success. A clean `/health/live` with failed aggregate health suggests dependency investigation. A healthy `CanConnectAsync` does not guarantee expected tables, columns or procedures. The release branch carries an initial EF migration and the workflow does not apply it automatically.
4. Verify the built API/hub destinations, actual Vercel rewrite and Content-Type, followed by login response/cookie acceptance and `/api/auth/me`. The release API uses forwarded headers, configured Cors origins and Origin/Referer validation for unsafe methods. A 403 can originate there or in authorization. A hub negotiation success does not prove its eventual transport or delivery.
5. Redact settings dumps and diagnostic exports. Do not broaden CORS, disable HTTPS, weaken JWT validation, apply migrations blindly or expose a publish profile as a diagnostic step. Reproduce with a synthetic account and approved data and check both targets before categorizing a fix.

Inspect source safely with `git show deployment/azure-vercel:.github/workflows/deploy-api.yml` and `git show deployment/azure-vercel:LifeLink.Client/vercel.json`. [Cloud guide](12-CICD-GITHUB-ACTIONS-AZURE-VERCEL-LEARNING-GUIDE.md), [Azure App Service troubleshooting](https://learn.microsoft.com/azure/app-service/troubleshoot-diagnostic-logs)

## 13. Root cause analysis and preventing recurrence

**Five Whys** asks what allowed a failure to propagate. Stop or branch if evidence points to several causes. **Fishbone analysis** groups hypotheses by code, data, environment, dependencies, process and observability. Use it to broaden hypotheses, not to assert all branches mattered. An **incident timeline** records UTC events such as deploy, first failure, discovery, mitigation and validated recovery. Validate the timeline against independent evidence. Prefer system and process actions that can be verified over blaming a person.

**RCA template**

| Field | What to record |
| --- | --- |
| Impact / expected contract | Who, what, scope, and successful control |
| Timeline | UTC offsets, triggering change, detection, mitigation and verification |
| Evidence | Sanitized requests/logs, revision/config identity and reproduction conditions |
| Cause / contributing factors | Validated causal mechanism, competing hypotheses, known gaps |
| Mitigation / rollback | Decision, risk, reversibility and compatibility |
| Follow-up | Owner and due date for fix, regression, alert or runbook |
| Verification | Reproducing check, release comparison and monitoring window |

**Completed hypothetical example — API call receives HTML after a frontend release.** Training scenario only. T+0 a frontend route change ships. T+5 a test requester’s city list fails to parse. A synthetic control gets expected JSON when calling the API origin directly, while the frontend path hypothetically returns `text/html` and the SPA document. In this constructed example, comparing the effective rules shows the API proxy path is absent, allowing the SPA fallback to match. The causal claim belongs only to the example; checked-in release config includes the API rewrite. A missing post-release JSON smoke check is a contributing detection gap. Mitigate with a known compatible frontend release or restore the specific mapping. Verify both JSON route and SPA deep link, then add a deployment smoke check that asserts content type and shape. Do not infer making a production rollback is always safe if schema or other dependents changed. [Vercel config evidence](12-CICD-GITHUB-ACTIONS-AZURE-VERCEL-LEARNING-GUIDE.md)

```mermaid
flowchart TD
    A["Build an evidence-backed timeline"] --> B["Separate causal mechanism from contributors"]
    B --> C["Choose safe mitigation and verify recovery"]
    C --> D["Add regression case at the correct boundary"]
    D --> E["Assign repair, detection and process actions"]
    E --> F["Verify release and monitor original symptom"]
```

## 14. Practical LifeLink debugging case studies

All eleven reports in this section are **hypothetical**. Source facts identify the relevant decision points. A cause listed under possible causes still needs evidence.

### Case 1 — Nearby search returns an empty page

- **Symptom and expectation.** A requester expects a seeded donor to appear. Expect HTTP 200 with the donor when the saved hospital point, eligibility and requested page qualify.
- **Possible causes.** Empty page beyond the end, active commitment, group/availability filter, null donor Location, reversed coordinates, bad SRID or client rendering a previous request.
- **Investigation and tools.** Start in Network and check `items` versus `totalCount`. Debug `GetNearbyDonors` and `DonorService.GetNearbyDonorsAsync`. In SSMS against a disposable SQL database inspect stored request/donor coordinates and capture the translated radius query and the candidate’s qualifying predicates.
- **Diagnosis.** Distinguish 400 for missing hospital coordinates and 404 for inaccessible request from a true 200 empty page. Compare one known-good compatible verified donor and one intentionally excluded candidate. No cause was reproduced. Fix the demonstrated data or mapping defect without removing eligibility checks.
- **Regression and prevention.** Add SQL Server spatial inside/outside and wrong-coordinate-order fixtures, plus an API assertion distinguishing empty page from error. Record decision counts in aggregate if operational visibility is needed. [Controller](../../LifeLink.Api/Controllers/BloodRequestsController.cs#L293), [spatial repository](../../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L240)

### Case 2 — Creating a request gives an unexpected HTTP status

- **Symptom and expectation.** A form submit appears unsuccessful. Fully valid, authenticated requester input should produce 201 after persistence.
- **Possible causes.** 400 from binding or service validation, 401/403 at auth, database failure, or failure in later result mapping after a successful insert.
- **Investigation and tools.** Record the sanitized request status/body in Network, repeat a known-good synthetic case, and break at `CreateBloodRequest`, `CreateBloodRequestAsync`, `AddAsync` and `MapToResultAsync`. Read the exception and its inner type, and verify the request’s durable state by an independent scoped read.
- **Diagnosis.** An action entry miss under 400 suggests model binding; a service throw is a business validation result. An insert success followed by a result count failure could leave a saved request. That is a source-visible boundary, not a reproduced cause. Fix only the demonstrated boundary; avoid blind resubmission of an uncertain write.
- **Regression and prevention.** Exercise invalid and successful HTTP contracts; add a controlled post-save failure scenario and establish a duplicate-prevention strategy before enabling automatic retries. [Create action](../../LifeLink.Api/Controllers/BloodRequestsController.cs#L36), [service](../../LifeLink.Application/Services/BloodRequestService.cs#L52)

### Case 3 — A donor cannot accept a targeted invitation

- **Symptom and expectation.** A donor action receives a conflict after clicking Accept. A pending invitation for that account on an active request can be accepted only while eligibility and commitment rules permit it.
- **Possible causes.** Stale client state, expired or closed request, unavailable/unverified profile, or another accepted commitment on an active request.
- **Investigation and tools.** Check PATCH response and invitation ID with Network, inspect `RespondToInvitation` and `RespondToInvitationAsync` in the debugger, and read sanitized invitation/request status and donor eligibility under authorized SQL access.
- **Diagnosis.** First separate 404/403 identity cases from 409 workflow cases. Inspect whether parent status, donor availability, `IsDonorEligibleForAcceptanceAsync` or `HasOtherActiveCommitmentAsync` rejected first. The source has multiple valid conflict reasons; no instance was reproduced. Preserve legitimate guards and fix only stale presentation or a mis-scoped input if evidence confirms it.
- **Regression and prevention.** Cover pending, already accepted, expired and active-commitment scenarios; refresh the invitation after conflict and surface the API reason. [Controller](../../LifeLink.Api/Controllers/DonorInvitationsController.cs#L133), [use case](../../LifeLink.Application/Services/DonorInvitationService.cs#L191), [eligibility check](../../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs#L218)

### Case 4 — Two donor submissions compete for one remaining slot

- **Symptom and expectation.** Two synthetic eligible donors try to submit confirmation with one slot available. The expected invariant is no more than the allowed pending-plus-confirmed capacity.
- **Possible causes.** Stale view, misidentified request, failing lock protocol, or misunderstanding pending submissions as fulfilled units.
- **Investigation and tools.** Use a disposable SQL Server integration fixture and separate service scopes with a start barrier. Capture result statuses, request and donation rows from a fresh context, and transaction/wait evidence if needed. Avoid pausing a worker under a lock in a shared environment.
- **Diagnosis.** `ConfirmDonationByDonorAsync` acquires the parent update lock before its active-capacity count. `UpdateDonationConfirmationAsync` later updates fulfillment and cooldown based on confirmed records only. If rows violate capacity, verify both paths used the same parent lock and transaction. No race was run in this review. Do not change isolation based only on two browser messages.
- **Regression and prevention.** Assert the durable count and conflicting response, plus rollback on failure during finalization. Capture deadlock/latency observations separately. [Donation service](../../LifeLink.Application/Services/DonationService.cs#L31), [counts](../../LifeLink.Infrastructure/Repositories/DonationRepository.cs#L63), [request lock](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L56)

### Case 5 — Hangfire outreach appears not to execute

- **Symptom and expectation.** The requester can read the new request, but no eligible donor is notified. A location-bearing request attempts to enqueue and the worker should process it or report a documented skip/failure.
- **Possible causes.** Missing coordinate pair, enqueue exception, wrong job storage, worker absent, queue delay, expired request or zero eligible donors.
- **Investigation and tools.** Search structured creation logs for request/job IDs. Use the authorized Hangfire dashboard to check job presence, state and attempts; open worker logs at `BloodRequestDonorNotificationJob.ExecuteAsync` in an isolated reproduction.
- **Diagnosis.** A missing job differs from a pending or failed job. A completed job can skip or have per-channel errors that are caught. The source shows a post-save enqueue window; it does not establish that was the cause of the report. Repair the failing handoff or worker configuration only after identifying it.
- **Regression and prevention.** Test request creation invokes the scheduler with coordinates and separately run a synthetic enqueue-to-execution smoke test in a disposable host. Monitor missing queue intent, wait age and channel outcomes. [Scheduler](../../LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs#L19), [worker](../../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs#L35)

### Case 6 — A donor misses a realtime notification

- **Symptom and expectation.** The bell does not change when an invitation is sent. An unread persisted row should remain retrievable even if live push misses the browser.
- **Possible causes.** Inbox persistence failed, wrong account ID, hub auth or routing issue, offline tab, handler cleanup or reconnect without refresh.
- **Investigation and tools.** Compare the targeted account inbox API with the expected event and request ID. Check Network for hub negotiation and selected transport; trace `NotifyUserAsync` and `NotificationHub.OnConnectedAsync` in a controlled session.
- **Diagnosis.** With a row present, investigate group membership, event handling and follow-up GET before replaying the notification. With no row, inspect persistence first. Source shows reconnect only logs; this could explain stale UI after reconnect but was not reproduced. A narrow improvement is to refresh persisted state when reconnection succeeds if that symptom is confirmed.
- **Regression and prevention.** Test disconnect, publish, reconnect and fetch in an isolated environment, plus live UI refresh when connected. Monitor inbox insertion and delivery separately. [Notifier](../../LifeLink.Api/Services/SignalRNotificationService.cs#L24), [hub](../../LifeLink.Api/Hubs/NotificationHub.cs), [frontend handlers](../../LifeLink.Client/src/features/notifications/context/NotificationContext.jsx#L157)

### Case 7 — A user is redirected to login unexpectedly

- **Symptom and expectation.** After loading a protected route the user lands on login. A valid eligible authenticated session should survive route refresh.
- **Possible causes.** Missing cookie, expired JWT, clock or issuer mismatch, wrong frontend endpoint or unexpected non-login 401.
- **Investigation and tools.** Preserve Network navigation. Identify whether the trigger was `/api/Auth/me` on reload or another call, check browser cookie inclusion without values, and correlate validation reason with the API logs. Trace the Axios event and `AuthProvider` handler.
- **Diagnosis.** Separate auth rejection from an unrelated role redirect and confirm whether the cookie was presented at all. The non-login 401 event is a verified source mechanism, not evidence of a particular expired token. Fix the demonstrated transport/config mismatch or communicate the actual expired session; keep authentication checks intact.
- **Regression and prevention.** Exercise login, refresh, expiry and the intended proxy path with synthetic users. Distinguish invalid login credential behavior from ordinary API session loss. [Axios](../../LifeLink.Client/src/core/api/apiClient.js), [AuthProvider](../../LifeLink.Client/src/features/authentication/context/AuthContext.jsx), [cookie action](../../LifeLink.Api/Controllers/AuthController.cs#L37)

### Case 8 — A request list becomes slow

- **Symptom and expectation.** More displayed requests correlate with a slow list. Expect correct pagination and a latency budget supported by measurement.
- **Possible causes.** Per-row confirmed counts, blocking, deep offsets, plan regressions or a browser issuing several GETs.
- **Investigation and tools.** Capture route timings and requested page size in Network. In a seeded test database count SQL commands and compare reads, runtime and plans. Trace `GetOpenRequestsAsync` and `MapToResultAsync`.
- **Diagnosis.** Source shows a count lookup per projection. Attribute the slowdown to it only when command counts and timings support that interaction; a single slow count or blocked transaction is different. If confirmed, compare a grouped projection or one batch count query for page IDs while preserving confirmed-only semantics.
- **Regression and prevention.** Assert totals and ordering with empty and mixed-confirmation fixtures, then repeat a measured representative load with the same data. Record query count, time and comparison setup. [List mapping](../../LifeLink.Application/Services/BloodRequestService.cs#L245), [confirmed count](../../LifeLink.Infrastructure/Repositories/DonationRepository.cs#L77)

### Case 9 — Frontend works locally but API requests fail after release

- **Symptom and expectation.** Local requests work; production-like browser requests fail. Static assets, SPA routes and API requests should each reach their intended destination.
- **Possible causes.** Wrong release branch, stale URL bundle, API path hitting fallback, invalid origin/cookie/HTTPS behavior, or an App Service startup/database configuration error.
- **Investigation and tools.** Compare revision, Network response Content-Type and status, Vercel rewrite artifacts, Actions run summary and Azure startup/readiness logs. Use an approved synthetic read on both the origin and proxied paths.
- **Diagnosis.** If App Service health fails directly, inspect startup configuration before editing React. If only the proxied API route returns HTML, isolate routing. If POST fails but reads work, compare origin and auth evidence. No deployment was tested. Change the single failing release setting and verify its independent path.
- **Regression and prevention.** Check returned content type, direct deep link, proxy GET, login/me and selected hub transport separately. Keep release provenance and a compatibility plan. [Deployment audit](../archive/DEVOPS_AND_DEPLOYMENT.md), [cloud guide](12-CICD-GITHUB-ACTIONS-AZURE-VERCEL-LEARNING-GUIDE.md)

### Case 10 — The donor assistant gives an unexpected response

- **Symptom and expectation.** A signed-in donor asks about their own invitations and sees an error or answer inconsistent with the seeded data. Expect authorized read-only tool access with a supported decision or explicit failure.
- **Possible causes.** Request validation, 502 for a handled invalid decision, 503 upstream HTTP failure, 504 provider timeout, capped loop fallback, or a valid-looking answer unsupported by tool results.
- **Investigation and tools.** Start with status and a synthetic prompt. Inspect `DonorAIController.SendMessage`, `DonorAgentService.ProcessMessageAsync` and `OllamaDonorAgentProvider.GetDecisionAsync`. Examine sanitized decision type, executed tool names, iterations and fixture result separately.
- **Diagnosis.** The provider parses custom JSON decision content and the service enforces an allowlist and bounded loop. A successful HTTP response with a bounded fallback differs from a dependency error or inaccurate prose. No model behavior was measured. Fix the evidenced decision/validation problem, not the role restriction.
- **Regression and prevention.** Stub the provider for malformed decisions, required reads and duplicate tool requests; separately evaluate answers against synthetic scoped data. Capture only safe metadata. [Controller](../../LifeLink.Api/Controllers/DonorAIController.cs), [orchestrator](../../LifeLink.Application/Services/DonorAgentService.cs#L37), [provider](../../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs#L57)

### Case 11 — Duplicate notifications appear in the bell

- **Symptom and expectation.** A donor’s bell appears to show one event twice. Distinguish multiple devices showing one notification from duplicate rows or UI entries within one session.
- **Possible causes.** Repeat job or request, per-channel replay after partial failure, duplicate subscriptions, or temporary fallback items and refresh timing.
- **Investigation and tools.** Compare persisted row IDs for a synthetic event, job ID/attempts, received-event counts, tab count, and `NotificationProvider` handler/cleanup. Use logs and Browser Network without exporting message payloads from actual accounts.
- **Diagnosis.** Two stored rows implicate producer/replay or persistence deduplication. One stored row and two handlers implicate client registration or a temporary local state path. The ordinary retry configuration does not prove duplicates occurred. Fix verified duplication at its source, using a stable event key where a producer legitimately retries.
- **Regression and prevention.** Repeat the same synthetic event and assert intended storage plus tab rendering, add reconnect tests and check subscription cleanup. A per-event idempotency metric and persisted IDs can aid investigations. [Notification service](../../LifeLink.Api/Services/SignalRNotificationService.cs), [repository](../../LifeLink.Infrastructure/Repositories/NotificationRepository.cs), [client state](../../LifeLink.Client/src/features/notifications/context/NotificationContext.jsx)

## 15. 75 debugging and troubleshooting interview questions with answers

Use the first categories to build the diagnostic vocabulary and the later categories to practice reasoning across boundaries. Scenario answers move from symptom and first investigation through tools, isolation, fix and prevention.

### Debugging fundamentals and methodology

1. **What is the difference between debugging, troubleshooting and testing?** Troubleshooting locates and mitigates a service problem across layers. Debugging isolates faulty behavior in a component and tests a repair. Testing compares observed behavior to an explicit expectation and preserves that check for later changes.
2. **Why is a symptom different from a root cause?** A symptom is what an observer sees, such as an empty donor list. A cause explains why it happened and predicts what should change when the cause is removed. Several causes can produce the same screen.
3. **How do you apply the scientific method to a defect?** Write expected/observed behavior, form one testable hypothesis and predict a specific observation. Change one variable, compare against a control and revise the hypothesis if the evidence contradicts it.
4. **How do you pick the first debugging boundary?** Start at the outermost reliable observation and follow the operation inward. A Network response already containing correct JSON shifts attention to React, while a missing request shifts attention to the user event and route state.
5. **What is a minimal reproducible case?** It is the smallest setup that still demonstrates the failure, with enough surrounding configuration to preserve the mechanism. Keep relevant role, IDs, deadline, and provider semantics even if you can remove unrelated fixtures.
6. **How do you handle a ticket that says only “it doesn’t work”?** Symptom: unbounded report. First: ask for action, expected behavior, time and environment. Tools: Network and sanitized log correlation. Isolation: establish a known-good control. Fix: change only a reproduced cause. Prevention: improve issue capture with revision, role and status fields.
7. **How do you triage a nonfunctional regression?** Symptom: correct output at unacceptable cost. First: define the metric and baseline. Tools: timed request traces and profiler data. Isolation: split client, CPU, SQL and upstream wait. Fix: address the measured bottleneck. Prevention: retain a representative benchmark and regression threshold.
8. **What makes a debugging fix safe?** A narrow fix corrects the violated contract without weakening policy or changing unrelated behavior. It has evidence before and after, regression coverage, and a way to verify the original failure after deployment.

### Visual Studio and debugging tools

1. **When would you use a conditional breakpoint?** Use it when a method executes frequently and only one synthetic request or state matters. A small local condition limits noise, while work performed inside a condition can disturb timing.
2. **What do Locals, Autos, Watch and Call Stack answer?** Locals shows current scope, Autos highlights nearby values and Watch tracks a chosen expression. Call Stack explains how the code reached the frame, helping distinguish where an exception occurred from where a bad value originated.
3. **How do Step Into, Step Over and Step Out differ?** Step Into follows the called routine, Step Over executes it and pauses on the next line, and Step Out finishes the current routine and returns to its caller. Choose the command that isolates the relevant boundary.
4. **How can you inspect a handled InvalidOperationException?** Symptom: 409 with no crash. First: identify the expected action mapping. Tools: Visual Studio Exception Settings with a targeted thrown breakpoint. Isolation: compare the throw site and caught status. Fix: handle the actual invalid state. Prevention: retain a conflict test for that branch.
5. **Why should you avoid write calls in the Immediate Window?** Evaluations can run application code, including state-changing methods. Use it for bounded local inspection and use a controlled fixture for anything that writes, enqueues or sends.
6. **How would you trace a request from React into C#?** Symptom: client-visible failure. First: collect method, path, status and initiator. Tools: Browser Network and C# action/service breakpoints. Isolation: determine the first missed or failing layer. Fix: correct the proven request or server boundary. Prevention: test contract and error rendering together.
7. **What is the difference between Git diff evidence and a profiler result?** A diff identifies relevant changes and helps choose hypotheses. A profiler observes runtime costs under a stated setup. Neither alone establishes that a particular change caused the reported symptom.

### ASP.NET Core debugging

1. **What is the first check for an intermittent 500 after create?** Symptom: some request submissions return 500. First: capture revision, exception and whether a row committed. Tools: logs, action/repository breakpoints and a fresh scoped read. Isolation: separate insert from later enqueue or result mapping. Fix: repair the failing boundary. Prevention: test ambiguous outcomes before retrying.
2. **What distinguishes automatic 400 from a controller-generated 400?** MVC can reject invalid binding or annotations before calling the action. A controller-generated error follows action entry and often conveys a business validation result. Compare body shape and the action breakpoint.
3. **How do you debug a route that returns 404?** Symptom: target route appears unavailable. First: compare method, base URL and deployed revision. Tools: Network, route logs and breakpoint. Isolation: map absence versus scoped missing record. Fix: correct the route/build or data access reference. Prevention: add a route-contract integration test.
4. **What does a 409 tell you in LifeLink?** It reports a conflict on endpoints that map invalid workflow operations to that status. Read the command, current state and guard that fired; the same status can describe several different workflow conflicts.
5. **When would you expect 422 rather than 400?** When the API intentionally distinguishes semantically invalid content from malformed input with a 422 contract. The traced LifeLink actions normally use 400 for input errors, so clients should match the existing contract.
6. **How do you localize dependency injection activation failure?** Symptom: an endpoint fails at activation or app startup. First: read the missing service or invalid scope in the exception. Tools: call stack and startup registration review. Isolation: follow constructor graph to the first unresolvable type. Fix: register the proper scoped implementation. Prevention: host startup/activation test.
7. **What should you inspect when JSON deserialization unexpectedly fails?** Symptom: parser reports invalid content. First: inspect HTTP status, Content-Type and sanitized shape. Tools: Network or Postman and JSON debugging. Isolation: distinguish proxy HTML, malformed JSON and DTO mismatch. Fix the failing producer or DTO boundary. Prevention: assert content type and schema in smoke/contract checks.
8. **How should a cancelled HTTP request differ from an upstream timeout?** A cancelled request generally has its caller token signaled. An upstream timeout can fail while the caller still waits. Inspect token and exception metadata and preserve the appropriate API behavior.
9. **How do you diagnose a NullReferenceException without blindly adding null checks?** Symptom: null failure in a request path. First: locate the first app frame and expected contract. Tools: exception breakpoint and Locals. Isolation: trace which producer returned null and whether absence is legitimate. Fix the producer or model that outcome explicitly. Prevention: test missing and present cases.
10. **How do you decide whether a 503 came from an action, health endpoint or proxy?** Symptom: unavailable response. First: record URL, headers, response shape and revision. Tools: Network, health probes and sanitized host logs. Isolation: correlate action entry or hosting error with the same UTC window. Fix the failing dependency/config. Prevention: separate connectivity and workflow smoke checks.

### React and frontend debugging

1. **How do you diagnose a blank page while the API is healthy?** Symptom: no rendered feature. First: inspect route state and the first console error. Tools: DevTools and React component inspector. Isolation: distinguish asset loading, guard redirect and a render exception. Fix the verified client path. Prevention: smoke-test direct entry plus normal navigation.
2. **Why is reading state immediately after setState misleading?** The current handler observes a render snapshot. The setter requests future rendering, so use the event value or a functional update when new state depends on earlier writes.
3. **How can an old reviewed-donor request override a new filter?** Symptom: prior-status results appear. First: compare request starts/completions. Tools: Network and React state inspection. Isolation: look for absent abort/identity guard; LifeLink has both. Fix the demonstrated obsolete result path. Prevention: test rapid selection changes with controlled delays.
4. **How do you diagnose a useEffect request loop?** Symptom: repeated GETs. First: inspect dependency identities and state changes caused by the effect. Tools: Network initiators and React Profiler. Isolation: separate Strict Mode’s bounded dev check from unbounded rerenders. Fix unstable dependencies or duplicate synchronization. Prevention: count requests in a focused test.
5. **Why can CORS fail in a browser but the API work in Postman?** CORS is enforced by browsers and can block frontend access to a response or prevent a preflighted request. Postman is useful for testing the API contract without the browser’s origin model.
6. **Why can the UI lose a detailed API validation error?** LifeLink’s shared Axios interceptor rejects a normalized error object. A caller that still reads only Axios’s original response property can fall back to a generic string despite the server sending a message.
7. **How do you investigate a stale bundle after deployment?** Symptom: browser calls an obsolete URL. First: inspect loaded revision, asset initiator and request origin. Tools: Network with controlled cache bypass and deployment logs. Isolation: distinguish cached asset from wrongly built config. Fix the asset/release boundary. Prevention: test a clean load and compatibility with older clients.

### SQL Server and EF Core debugging

1. **How do you check which SQL an EF Core query will generate?** Capture the composed IQueryable with ToQueryString in a local session, then corroborate the actual command and parameter shape with redacted command diagnostics. Execution operators can change the command, and neither inspection alone gives an actual execution plan.
2. **Why can no-tracking queries hide changes you expect to save?** EF Core does not track the objects returned by AsNoTracking. Inspect the ChangeTracker before SaveChangesAsync and reload a tracked entity when the operation is a write. Attaching a detached graph indiscriminately can mark unrelated fields for update.
3. **How would you diagnose a LifeLink requester search with zero nearby donors?** Symptom: an empty page. First: verify the role, request coordinates and radius. Tools: Network, EF command inspection and SSMS with synthetic rows. Isolation: inspect repository filters one by one and compare search versus outreach eligibility. Fix: correct the proven predicate or coordinate input. Prevention: cover boundary and exclusion cases on SQL Server.
4. **How would you verify an N+1 query?** Symptom: listing latency increases with page size. First: count database commands per request for multiple page sizes. Tools: redacted EF command logs, a local profiler and request spans. Isolation: correlate each repeated command with per-row mapping. Fix: batch the verified repeated lookup. Prevention: protect result semantics and command growth in an integration test.
5. **What does an actual execution plan add over an estimated plan?** The actual plan includes runtime row counts and warnings for the observed execution. Compare actual and estimated cardinality together with reads, parameter values and waits before choosing an index. Executing a command for a plan is real work and may be unsuitable on a busy or write-sensitive production system.
6. **How do you tell a foreign-key violation from a unique constraint violation?** Inspect the database exception under DbUpdateException and identify the affected constraint against the migration or schema. A missing referenced row and a repeated business key demand different handling. SQL Server error numbers and the exact constraint are more useful than matching an English exception message.
7. **What do you check when a query returns too many rows after a join?** Start with one synthetic parent and several children, then compare row counts at each join. Inspect optional predicates that may filter out null matches and joins that fan out. Decide whether the requirement is one row per entity, counts per entity or all child rows before changing projection or grouping.
8. **How do you diagnose a migration/schema mismatch after deployment?** Symptom: a query starts failing after a release. First: identify the running revision and target database without logging credentials. Tools: startup logs, migrations history and the published artifact. Isolation: compare its migration chain to the actual schema. Fix: realign the artifact and schema through a reviewed rollout. Prevention: test upgrades from the previous deployed schema.
9. **Why can a spatial query behave differently on SQLite and SQL Server?** Provider-specific geography functions, SRIDs, indexes and units differ. Use synthetically located donors and an actual SQL Server target to check geography translation, distance boundaries and ordering. A passing test against SQLite still provides value for portable logic.

### Authentication and authorization debugging

1. **What is the diagnostic difference between 401 and 403?** A 401 points to a challenge for a missing or invalid principal. A 403 usually points to an authenticated principal that fails an authorization policy. Compare middleware results, endpoint role checks and service-level ownership because application code can deliberately map an ownership failure to 404.
2. **How would you debug a session that ends soon after successful login?** Symptom: a protected call returns 401. First: verify the login response sets a cookie and the next request attaches it. Tools: browser cookie diagnostics, redacted JWT validation logs and server time. Isolation: separate browser delivery from lifetime or issuer validation. Fix: correct the proven cookie or token setting. Prevention: add a login-to-protected-request smoke test.
3. **What can you learn from decoding JWT claims during debugging?** Local decoding of a synthetic token exposes claim names, role shape, issuer and time fields for comparison against configuration. Decoding alone neither validates the signature nor proves the bearer middleware accepted it. Check the principal built by the configured validator without logging a live token.
4. **How do you diagnose a valid session that fails a role-protected action?** Symptom: a signed-in user cannot call a role-specific endpoint. First: confirm the actual endpoint and role policy. Tools: debugger and redacted claim metadata. Isolation: distinguish role mapping failure from a later service ownership check. Fix: correct the claim contract or legitimate role assignment. Prevention: test allowed and forbidden roles.
5. **Why can a valid credential produce different results locally and after deployment?** HTTPS, cookie host and path, proxy headers, origin policy, and token validation configuration can differ between environments. Compare the external browser URL with the origin received upstream, then compare credential delivery with server validation. Keep issuer, audience and signing material managed through configuration.
6. **How do you debug a SignalR connection that fails only for signed-in users?** Symptom: normal authenticated API calls work but hub connection fails. First: inspect the hub request and whether it reaches the authorized hub URL. Tools: Network, SignalR logs and hub authentication logs. Isolation: compare credential delivery on REST, negotiation and the transport. Fix: align the hub route and approved auth settings. Prevention: run a browser transport smoke test.

### Hangfire and SignalR debugging

1. **How do you distinguish a request that never enqueued work from a job that never executed?** Symptom: a request is present but outreach is absent. First: trace creation through the scheduler boundary. Tools: application logs, restricted dashboard and Hangfire storage metadata. Isolation: confirm whether a job ID exists and whether a compatible worker can process it. Fix: repair the failed boundary. Prevention: verify enqueue and execution separately.
2. **What does an enabled automatic retry policy guarantee?** It schedules retry attempts for exceptions Hangfire sees. An exception caught and consumed inside a job can still leave the job marked successful, and a side effect completed before a later exception may run again. Compare job history with channel outcomes and protect the side effects that need deduplication.
3. **How do you investigate a recurring expiry job that appears stalled?** Symptom: an overdue synthetic request stays open. First: compare stored UTC expiry with actual job runs. Tools: recurring job metadata, worker logs and database state. Isolation: distinguish a missing registration or worker from an unexpected selection predicate. Fix: correct the proven schedule, worker or predicate. Prevention: check registration and run a clock-controlled integration case.
4. **Why can a SignalR connection be healthy while an event never updates the UI?** The subscription event name, target group identifier and client state all matter after connection. Compare authorized user identity, server send and client handler registration. Confirm the persisted inbox separately because a working socket does not prove an event reached the intended UI.
5. **How do you separate a duplicate push from duplicate persisted notifications?** Symptom: the notification badge or list doubles. First: compare persisted row IDs with captured client events. Tools: Network, browser handler logs and job history. Isolation: identify duplicate handlers, duplicated sends or distinct stored rows. Fix: deduplicate at the responsible boundary. Prevention: cover replay and reconnect with a stable notification identity.
6. **What should you validate before scaling SignalR to multiple instances?** Verify that a notification emitted on one instance reaches a client connected to another, and examine connection routing requirements for the selected topology. A successful single-instance test says little about fan-out. Persisted notifications provide a separate way to reconcile missed live events.

### Concurrency and transaction debugging

1. **How do lost updates differ from duplicate inserts?** A lost update overwrites a newer change after two writers read the same original state. A duplicate insert creates multiple rows representing one operation. The first may call for a concurrency check or lock, while the second often needs a uniqueness invariant or idempotency key.
2. **How do you test that LifeLink acceptance paths serialize for the same donor?** Symptom: two paths appear to accept conflicting work. First: create one eligible donor and competing invitation and response records. Tools: two SQL Server connections, a test synchronization gate and commit-state queries. Isolation: observe lock acquisition and revalidation with concurrent execution. Fix: align the affected path with the shared lock protocol if it bypasses it. Prevention: assert one winning commitment and durable invariants.
3. **How do isolation levels and explicit row locks interact?** An isolation level defines visibility and locking behavior for the transaction, while a table hint requests additional treatment for a particular table reference. Both the access path and transaction lifetime matter. Read the actual SQL and observe lock behavior before concluding that a hint protects other writes.
4. **How do you distinguish a SQL Server deadlock from long blocking?** Symptom: one request fails or stays slow under overlap. First: look for a deadlock victim error versus elapsed lock wait. Tools: Extended Events deadlock graph and lock or wait diagnostics. Isolation: identify the cycle or the blocking chain. Fix: change the lock order or shorten the proven critical section. Prevention: exercise comparable overlap with representative queries.
5. **When would you choose optimistic concurrency over pessimistic locking?** Optimistic concurrency suits occasional contention when conflict detection and user or operation retry are practical. A shared pessimistic lock can suit a cross-row invariant when participants can agree on one lock key and critical sections are short. Base the choice on the invariant, measured contention and recovery behavior.
6. **How can you prove a rollback preserved the donation invariant?** Symptom: a confirmation failure might leave partial updates. First: establish the pre-transaction snapshot. Tools: SQL Server integration test, controlled failure point and a fresh context. Isolation: fail after one write and check durable donation, request and donor state after rollback. Fix: move an escaped write under the unit of work. Prevention: retain the failure-path regression test.
7. **Why is retry after a client timeout different from retry after a known rollback?** A client timeout can occur after commit, so replay may duplicate side effects. A verified rollback gives a different starting state. Recheck the operation's persisted identity or use a durable idempotency mechanism before retrying, and make any later delivery retry safe independently.

### Production, deployment and performance debugging

1. **How would you triage an issue that exists only in Azure?** Symptom: the deployed API fails while local runs succeed. First: record the deployed SHA, URL and failing layer. Tools: job logs, App Service startup diagnostics and readiness. Isolation: compare build artifact, effective app settings and database reachability. Fix: repair the smallest proven environment difference. Prevention: verify the same artifact in a deployment smoke test.
2. **How can you determine whether Vercel sent a request to the API or served the SPA?** Symptom: JSON parsing fails after release. First: inspect body type, response status and requested path. Tools: Network, Vercel rewrite config and a matching upstream request trace. Isolation: compare the deployed rewrite order to a known API call and SPA navigation. Fix: correct the verified path rule. Prevention: smoke-test both URL types.
3. **How do you investigate a failed pipeline without exposing credentials?** Symptom: the new revision never becomes available. First: identify the first failed workflow stage. Tools: run logs, artifact listing and service deployment status. Isolation: separate restore/build/publish errors from deployment authorization and startup failures. Fix: repair the failing contract through managed settings. Prevention: verify artifact contents and access through masked workflow checks.
4. **What is the difference between liveness and readiness in incident triage?** Liveness signals that the process responds as designed. Readiness tests whether it can receive work under its configured conditions. LifeLink's checks make SQL relevant to readiness, while success still leaves untested dependencies such as the LLM provider and notification transports.
5. **How would you interpret high latency with low CPU?** Symptom: response time rises and CPU stays moderate. First: break time down by wait boundary. Tools: request spans, database waits, thread-pool counters and network timings. Isolation: distinguish dependency delay from queueing or lock waits. Fix: shorten or bound the proven delay. Prevention: track per-dependency latency and queue health.
6. **How do you investigate high memory that drops after garbage collection?** Compare live heap size after comparable collections, allocation rate and resident memory. A temporary allocation surge can hurt latency without a growing retained heap. Compare profiles under controlled repeated traffic before changing buffering, object lifetimes or collector configuration.
7. **How do you suspect thread-pool starvation in an asynchronous API?** Symptoms can include queue growth, increasing thread counts and rising latency even while CPU remains modest. Compare runtime counters and stack samples for blocked threads, then search for sync waits on asynchronous work or long synchronous calls. Removal of a confirmed blocking boundary is preferable to tuning the pool blindly.
8. **How do you distinguish frontend over-fetching from a slow API?** Symptom: the page feels slow. First: count calls and identify duplicates. Tools: browser Network waterfall, React Profiler and server timing. Isolation: compare individual request durations with aggregate screen render time. Fix: correct the measured request trigger or optimize the proven slow endpoint. Prevention: cover rapid interactions and track call counts.
9. **What evidence would justify rolling back during an intermittent 500 incident?** Compare the first failure window with the rollout and group exceptions by route, revision and dependency. Confirm the previous version is compatible with persisted data and any schema changes. Rollback can restore service before causality is fully proven, so capture evidence and verify recovery independently.
10. **How do you investigate a production bug that no one can reproduce locally?** Symptom: a repeatable production signature has no local reproduction. First: pin the revision, environment, input shape and timing. Tools: scoped structured logs, trace metadata and synthetic replay. Isolation: vary one difference in staging or local setup. Fix: contain impact while narrowing the trigger and change code once a mechanism is supported. Prevention: preserve a synthetic representative regression.

### Root cause analysis and prevention

1. **What differentiates a root cause from a contributing factor?** A root cause explains how the failure became possible and should lead to an actionable prevention. A contributing factor affects impact, detection or recovery. Distinguish both from the symptom and tie each claim to artifacts or a reproducible experiment.
2. **How do you use Five Whys without forcing a single story?** Ask what allowed each known event and mark inferred links as hypotheses. Follow branches when multiple conditions were needed, then validate them with evidence or controlled tests. Stop at actionable system changes rather than targeting a person or a count of five.
3. **When is a fishbone diagram more useful than a timeline?** A fishbone diagram organizes competing causes across categories such as code, configuration, data and operations. A timeline establishes sequence and exposure. Use both for systemic incidents because a candidate cause must still fit the observed timing.
4. **How do you design a regression test from a debugging investigation?** Reproduce the smallest input and environment needed to observe the failed contract. Demonstrate that the test detects the old behavior and passes after the fix. Choose SQL Server, a browser or a simulated provider when the mechanism depends on that boundary.
5. **How would you verify that an incident action item reduced recurrence risk?** Symptom: an incident was mitigated, but guardrails remain unproven. First: tie each action to a confirmed mechanism or detection gap. Tools: regression tests, release checks and an alert drill. Isolation: show the old failure is blocked or now detected. Fix: close remaining coverage gaps. Prevention: assign an owner and track verification to completion.

## 16. Debugging revision checklist

### Before debugging

- [ ] Record expected and actual behavior, affected route or job, scope, exact UTC timestamps and deployed revision.
- [ ] Agree on what successful recovery would look like. Pick low-risk evidence to collect first.
- [ ] Reproduce on synthetic data and record conditions that distinguish failing and successful calls.

### While debugging

- [ ] Trace browser → ingress → API → Application → Infrastructure → database or downstream delivery. Check Domain invariants where state changes.
- [ ] Record a hypothesis, its expected observation and a control for every experiment.
- [ ] Verify transactions and durable data independently of the HTTP result. Correlate logs without capturing sensitive values.

### Before applying a fix

- [ ] Identify the failed condition and the exact layer responsible.
- [ ] Verify compatibility with existing rows, API callers and the prior deployed build. Plan rollback including schema effects.
- [ ] Decide which test will fail against the old behavior and cover the missing boundary.

### After applying a fix

- [ ] Rerun the reproduction and the normal path. Test retries, authorization, cancellation and overlap where relevant.
- [ ] Verify return codes, database invariants and user-visible state separately.
- [ ] Compare the chosen production signal with baseline and document where evidence remains incomplete.

### Production incident handling

- [ ] Establish scope, timeline, ownership, current revision and mitigation decision.
- [ ] Protect patient or donor data. Use restricted logs and diagnostics with an explicit capture window.
- [ ] Verify recovery independently, then write the RCA with evidence, contributing factors and owners.

### Interview preparation

- [ ] Describe the observed symptom before naming a suspected cause.
- [ ] State which tool would falsify the hypothesis and what output you would look for.
- [ ] Explain the smallest safe fix and how you would prove it prevents recurrence. Label hypothetical examples explicitly.
