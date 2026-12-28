# Understanding Background Processing in .NET — Hangfire and LifeLink Implementation

**Reading path.** Start with the lifetime of an HTTP request, then follow one committed blood request into two separate job flows. The source baseline is LifeLink’s application code inherited from `develop` at `09c5fd5`. Hosting behavior is identified separately.

## 1. Background processing fundamentals

A background task is work performed independently of the interaction that requested it. A requester needs acknowledgment that their blood request was saved. Looking up eligible donors and contacting them can run after that acknowledgment. The request captures the intent, and a worker handles the later work.

| Term | What it means | Simple example |
| --- | --- | --- |
| Synchronous call | Caller continues after the call completes | A calculator method returns a value immediately |
| Asynchronous call | Caller can yield while waiting for completion | An API awaits a SQL write without holding a thread for the whole wait |
| Request-response operation | The response depends on the work completing during that HTTP request | Saving the new request ID and returning it |
| Background job | A separately executed scheduled unit of work | Looking up nearby donors after a request is saved |
| Fire-and-forget job | Producer enqueues work without waiting for its business result | Ask a worker to send an email |
| Delayed job | One invocation becomes eligible at a future time | Send a scheduled reminder tomorrow |
| Recurring job | A schedule repeatedly creates invocations | Scan for overdue rows every five minutes |
| Long-running operation | Work whose duration or resource cost can be large relative to the caller’s latency budget | Sending separate emails to many donors |

`await` changes how execution waits. An awaited dependency can still keep the response open and run under the request lifetime. A durable job has an independent execution record, worker lifetime and failure policy. “Fire-and-forget” describes the producer’s wait, while the worker can still record what happened.

## 2. Why move work out of the request?

A client, reverse proxy, or server can stop waiting before a long batch finishes. Bypassing an I/O wait with async frees a thread but leaves the request, cancellation path and timeout active. A queue gives the API a shorter path and gives workers control over throughput and retries. It also adds a separate failure boundary. If a request is committed before enqueuing, the saved record can exist even if the enqueue fails.

Time-driven work also needs a producer that does not depend on a user visiting a page. LifeLink uses a recurring database scan to update expired requests. It enqueues donor outreach on eligible request creation and reopening. Sending one delayed message per request is a useful alternative to reason about. LifeLink’s expiry implementation is a scan.

## 3. What Hangfire provides

Hangfire is a .NET job scheduler and processing framework. The **client** records a method invocation, the **storage provider** persists jobs, queues, states and schedules, and a **server** runs workers and scheduler processes. A **worker** fetches a job from a **queue** and activates its class. The **dashboard** exposes job and server state for operations. The durable storage lets another compatible worker recover work after an interruption. A healthy storage system and at least one running worker remain prerequisites.

```mermaid
flowchart LR
    API["ASP.NET Core request or scheduled producer"] --> Client["Hangfire client"]
    Client --> Storage["Persistent storage and queues"]
    Schedule["Hangfire scheduler"] --> Storage
    Storage --> Workers["Hangfire server workers"]
    Workers --> Job["Scoped C# job and dependencies"]
    Workers --> Storage
    Dashboard["Authorized dashboard"] --> Storage
```

`Task.Run` places work in the process’s thread pool. It does not persist work or safely extend a request dependency scope. `BackgroundService` is a hosted .NET service suitable for a controlled processing loop. You supply persistence and retry semantics if those are required. Hangfire provides those building blocks around serializable method calls. [Hangfire overview](https://docs.hangfire.io/en/latest/getting-started/), [Hangfire server](https://docs.hangfire.io/en/latest/background-processing/processing-background-jobs.html)

## 4. Job types and when to choose them

This generic example assumes `ReminderJob.SendAsync(int id, CancellationToken ct)` and `SweepJob.RunAsync(CancellationToken ct)` are public methods on DI-registered classes.

```csharp
var emailJobId = jobs.Enqueue<ReminderJob>(
    job => job.SendAsync(42, CancellationToken.None));

var delayedJobId = jobs.Schedule<ReminderJob>(
    job => job.SendAsync(43, CancellationToken.None),
    TimeSpan.FromMinutes(30));

recurring.AddOrUpdate<SweepJob>(
    "overdue-sweep",
    job => job.RunAsync(CancellationToken.None),
    "*/5 * * * *");
```

`jobs` is an `IBackgroundJobClient` and `recurring` is an `IRecurringJobManager`. An enqueue places job 42 in a queue for a worker to fetch. A delay schedules job 43 for earliest eligibility after 30 minutes. The cron expression specifies every fifth minute, and the recurring ID makes startup registration an updateable schedule entry. Actual start can lag behind eligibility under load. A **continuation** creates dependent work when a predecessor reaches its configured state. A **batch** groups jobs and can support coordinated follow-up via Hangfire’s batch tooling. LifeLink registers an enqueue path and a recurring schedule. Dedicated delayed business jobs, continuations and batches were not found. A delayed retry is different from an application scheduling a delayed business job. [Hangfire recurring jobs](https://docs.hangfire.io/en/latest/background-methods/performing-recurrent-tasks.html)

## 5. Internal execution lifecycle

1. The caller submits a C# expression. Hangfire records method identity, declaring type and serialized argument values. Store IDs and reload current state in the worker so the job stays small and survives reasonable data changes.
2. Storage persists the invocation and job state. Common states include Scheduled, Enqueued, Processing, Succeeded, Failed and Deleted. A recurring entry is schedule metadata. Each due invocation is a separate job with its own lifecycle.
3. A worker claims an available item according to the storage provider’s coordination protocol. Worker threads and I/O concurrency consume host capacity. Queue selection and count are configuration decisions, not CPU or SQL capacity guarantees.
4. The activator resolves the job and its services from dependency injection. The job runs under a worker scope. An EF context or cancellation token from the original request should not be captured and reused.
5. Hangfire records the outcome. A qualifying exception can reschedule the job through a retry filter. A caught exception that never reaches the job engine may leave the job Succeeded. Interrupted jobs can execute again, so write logic must tolerate more than one attempt.

```mermaid
sequenceDiagram
    participant A as ASP.NET Core producer
    participant H as Hangfire client
    participant D as SQL job storage
    participant W as Hangfire worker
    participant J as Scoped job
    A->>H: Request execution with record ID
    H->>D: Persist method arguments and state
    H-->>A: Return job ID
    W->>D: Claim available invocation
    W->>J: Activate dependencies and execute method
    alt Method completes
        J-->>W: Completion
        W->>D: Record success
    else Unhandled failure
        J-->>W: Exception
        W->>D: Retry scheduling or failed state
    end
```

## 6. ASP.NET Core integration

For a generic SQL-backed host, install `Hangfire.AspNetCore` and `Hangfire.SqlServer`, read the SQL connection from authorized configuration and register the engine. The example assumes the host already has authentication with an Admin role and a separately implemented `AdminDashboardFilter`. The app maps controllers and calls `app.Run()` as usual.

```csharp
var jobConnection = builder.Configuration.GetConnectionString("JobStorage")
    ?? throw new InvalidOperationException("Job storage is missing.");

builder.Services.AddHangfire(cfg => cfg.UseSqlServerStorage(jobConnection));
builder.Services.AddHangfireServer();
builder.Services.AddScoped<ReminderJob>();
builder.Services.AddScoped<SweepJob>();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.UseHangfireDashboard("/jobs", new DashboardOptions
{
    Authorization = [new AdminDashboardFilter()]
});
```

`AddHangfire` configures storage and job services. `AddHangfireServer` starts processing with the host. Job types and their dependencies are resolved separately from API controllers. Dashboard authorization matters because job metadata can disclose arguments and operators can change execution state. Choose an always-running host or a dedicated worker if periodic processing has timing requirements. Enough SQL capacity, correct schema, compatible deployed job types and an orchestrated shutdown are part of the design.

## 7. Actual Hangfire registration and job inventory

| Concern | LifeLink implementation |
| --- | --- |
| Packages | `Hangfire.AspNetCore` and `Hangfire.SqlServer`, both 1.8.25, in the .NET 10 API project. [LifeLink.Api.csproj](../../LifeLink.Api/LifeLink.Api.csproj) |
| Storage | `Program.cs` supplies the configured SQL Server connection string named `LifeLinkConnection`, also used for `LifeLinkDbContext` to `UseSqlServerStorage`. Hangfire’s queue/state data and the application’s blood-request and notification rows have different roles. A shared connection target does not make the two writes atomic. [Registration](../../LifeLink.Api/Program.cs#L189) |
| Options | Compatibility level `Version_180`, simple assembly names and recommended serializer settings. Batch timeout and sliding invisibility timeout are five minutes, and queue poll interval is zero with sliding invisibility configured. Five-minute invisibility is a job acquisition setting, not a maximum job runtime. Recommended isolation and disabled global locks are storage options, not substitutes for business-row concurrency checks. [SQL options](../../LifeLink.Api/Program.cs#L205) |
| Worker host | `AddHangfireServer()` runs the worker in the API host. Both jobs and the scheduler adapter are scoped. No explicit worker-count tuning, separate worker application or graceful-shutdown deadline was found in this startup block. [Worker registration](../../LifeLink.Api/Program.cs#L223) |
| Fan-out | `HangfireBloodRequestNotificationScheduler.EnqueueDonorNotification` validates the record ID and uses `IBackgroundJobClient.Enqueue<BloodRequestDonorNotificationJob>` with `ExecuteAsync(bloodRequestId, CancellationToken.None)`. [Scheduler](../../LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs#L19) |
| Expiration | Startup registers `blood-request-expiration` with `IRecurringJobManager.AddOrUpdate<BloodRequestExpirationJob>` and `Cron.MinuteInterval`. Interval is validated as 1–59 minutes. The job scans the database each invocation. [Recurring registration](../../LifeLink.Api/Program.cs#L400) |
| Cancellation and retries | Both `ExecuteAsync` methods have `[AutomaticRetry(Attempts = 3)]`. Jobs pass the execution token through and rethrow token-requested cancellations. Hangfire can substitute the execution token for the placeholder when running. Storage and host semantics affect requeue after interruption. [Fan-out job](../../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs#L35), [expiry job](../../LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs#L28), [Hangfire cancellation](https://docs.hangfire.io/en/latest/background-methods/using-cancellation-tokens.html) |
| Logs and dashboard | Jobs use `ILogger` for execution and per-record/channel outcomes. `/hangfire` is mounted after authentication, with `HangfireDashboardAuthorizationFilter.Authorize` checking authenticated identity and Admin role. Production dashboard reachability and worker uptime were not verified. [Dashboard pipeline](../../LifeLink.Api/Program.cs#L441), [filter](../../LifeLink.Api/Authorization/HangfireDashboardAuthorizationFilter.cs) |

## 8. What happens when a blood request expires?

1. The requester calls the role-protected `POST /api/blood-requests` endpoint. `BloodRequestsController.CreateBloodRequest` derives requester identity from authenticated claims and calls `BloodRequestService.CreateBloodRequestAsync`. After input checks, the service assigns `Status = Open`, `CreatedAt = nowUtc` and `ExpiresAt = nowUtc.AddHours(ExpirationHours)`, then calls `BloodRequestRepository.AddAsync`. Defaults in `BloodRequestExpirationOptions` and app configuration are 48 hours to expire, a six-hour reminder window and a five-minute scan cadence.
2. The request is persisted whether or not location was supplied. If both coordinates exist the service attempts to enqueue the nearby-donor job after saving. That job does outreach and does not schedule the row’s expiry. The recurring job registration is created at host startup and is independent of individual requests.
3. The recurring scheduler enqueues a `BloodRequestExpirationJob.ExecuteAsync` invocation. When a worker claims it, ASP.NET Core DI resolves the job and its repository, notification service, options and logger. The invocation captures one `nowUtc`, checks reminders first and then expired rows.
4. `GetRequestsDueForReminderAsync` selects Open/PartiallyFulfilled rows with `nowUtc < ExpiresAt <= cutoff` and no reminder timestamp. `TryMarkExpirationReminderSentAsync` repeats relevant conditions in a conditional SQL update and returns true only if one row changed. A winner calls `NotifyUserAsync` with `BloodRequestExpiringSoon`. Two scans can read the same row, but only the winning conditional write reaches the send.
5. `GetExpiredRequestsAsync` selects Open/PartiallyFulfilled rows with `ExpiresAt <= nowUtc`. `TryExpireAsync` checks the ID, deadline and current status again within `ExecuteUpdateAsync`, setting status to `Expired` for one matching row. This executes directly in SQL without a separate tracked `SaveChanges`. Fulfilled, Cancelled or already Expired rows fail the predicate. If another operation changes the state after the scan, the update also rechecks it.
6. On a successful status transition, the job notifies the requester with `BloodRequestExpired`. The notification service saves the inbox record before attempting SignalR group delivery. Per-record notification errors are logged and the scan continues. A cancellation requested through the job token is rethrown. A repository failure outside that catch can reach Hangfire’s retry filter.
7. Creation and periodic processing are different clocks. The stored deadline may already have passed while the row still shows Open between scans. `ReopenBloodRequestAsync` checks elapsed expiry while holding the request within its transaction. It requires an expired request, resets the deadline through `BloodRequest.Reopen`, and attempts new donor outreach after commit when coordinates exist.

[Create workflow](../../LifeLink.Application/Services/BloodRequestService.cs#L52), [reopen workflow](../../LifeLink.Application/Services/BloodRequestService.cs#L453), [expiration defaults](../../LifeLink.Application/Options/BloodRequestExpirationOptions.cs), [repository predicates](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L167)

Actual update excerpt from `TryExpireAsync`. The ID and current-state criteria are part of the same SQL update as the write.

```csharp
var affectedRows = await _context.BloodRequests
    .Where(request =>
        request.Id == bloodRequestId &&
        (request.Status == "Open" ||
         request.Status == "PartiallyFulfilled") &&
        request.ExpiresAt <= nowUtc)
    .ExecuteUpdateAsync(
        setters => setters.SetProperty(
            request => request.Status,
            "Expired"),
        cancellationToken);

return affectedRows == 1;
```

```mermaid
sequenceDiagram
    participant API as BloodRequestService
    participant SQL as SQL Server
    participant S as Hangfire scheduler and storage
    participant W as BloodRequestExpirationJob
    participant N as Notification service
    API->>SQL: Save Open request and UTC deadline
    Note over API,S: No delayed expiration job per request
    S->>S: Enqueue recurring sweep when due
    S->>W: Worker claims and executes sweep
    W->>SQL: Read reminder candidates and conditionally mark each row
    opt Reminder claim wins
        W->>N: Notify requester of upcoming expiration
        N->>SQL: Save inbox record before live push
    end
    W->>SQL: Find overdue active rows and conditionally set Expired
    opt Expiration update wins
        W->>N: Notify requester of expiration
        N->>SQL: Save inbox record before live push
    end
```

The timestamp/status guards protect against duplicate reminder and expiry transitions during a request cycle. A crash after the update but before persistence or a send error can leave no corresponding inbox item. The next sweep sees the claimed reminder or already-expired status and skips it. This is a deliberate boundary to discuss in an interview.

## 9. Where Hangfire participates in notifications

- **Nearby outreach.** `BloodRequestDonorNotificationJob.ExecuteAsync` reloads the request by ID. It skips missing, inactive, expired or locationless rows. It asks `GetEligibleDonorsForBloodRequestAsync` for a 50 km search, then tries email via `IEmailService` and dashboard notification via `INotificationService` per donor. Each channel has its own catch and result counters. An email failure can coexist with a successful inbox insert. A completed job does not imply every donor was contacted. [Fan-out source](../../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs), [geospatial guide](01-GEOSPATIAL-LEARNING-GUIDE.md)
- **Reminder and expiry.** The sweep calls the same notification abstraction to alert the requester. It does not invoke a separate queued notification job. `SignalRNotificationService.NotifyUserAsync` persists through `INotificationRepository` and sends via `IHubContext<NotificationHub>`.
- **Targeted invitations and other workflows.** `DonorInvitationService` saves the invitation and awaits the notification service in the application workflow. Response, donation and cancellation paths use their own call sites. They do not become Hangfire jobs by invoking the shared notification abstraction. [Invitation service](../../LifeLink.Application/Services/DonorInvitationService.cs#L135), [SignalR guide](05-SIGNALR-REALTIME-COMMUNICATION-LEARNING-GUIDE.md)
- **Retries.** The retry attribute applies to job failures visible to Hangfire. The jobs catch individual delivery failures. The inspected paths have no independent attempt queue or guaranteed recipient-level replay. A full rerun after partial success could rescan and repeat delivery for an earlier recipient.

## 10. Advantages, drawbacks and alternatives

| Choice | Why use it | Trade-off |
| --- | --- | --- |
| `Task.Run` | Short process-local parallel work whose lifetime is managed by the caller | No durable queue, cross-restart recovery or managed job schedule |
| `BackgroundService` | Custom long-lived consumer or periodic loop | You own distributed coordination, durable handoff, retries and operator tooling where needed |
| Hangfire | Method-based .NET scheduling, persistence, DI activation and dashboard | SQL/storage traffic, worker resources, serialization compatibility, failure ownership and dashboard security |
| Quartz.NET | Complex calendar rules, persistent scheduler configuration or mature scheduling integration | Design delivery semantics and business retries around the scheduler |
| Azure Functions | Managed trigger execution and separately scaled workers | Hosting-plan behavior, cold starts, configuration and cloud-specific integration |
| RabbitMQ or similar broker | Asynchronous service-to-service messaging and independently deployed consumers | Publisher delivery, acknowledgment, idempotency and scheduling need explicit design |

LifeLink’s shared .NET and SQL stack makes Hangfire a reasonable fit. Source evidence shows configured building blocks. There is no measured comparison with an alternative engine.

## 11. Reliability and production considerations

- **Idempotency and duplicates.** An operation is idempotent when repeating it preserves the intended result. LifeLink’s conditional SQL updates enforce one reminder claim and one expiry transition among competing workers. SMTP acceptance, inbox writes and live sends are independent side effects. Use a durable business event ID and uniqueness or deduplication where repetition carries cost.
- **Retries and backoff.** Backoff spaces attempts after transient failure, reducing dependency pressure. Retries consume worker time and can repeat side effects. Hangfire retains failed jobs for operator inspection after configured retries. A separate dead-letter queue with review and controlled redrive is a messaging design concept. None was identified in LifeLink.
- **Transactional outbox.** An outbox would record dispatch intent in the same transaction as a request change. A dispatcher then retries publication and a consumer deduplicates. LifeLink’s post-save enqueue and post-transition notification windows remain present today.
- **Shutdown and multi-instance behavior.** Hosted workers can observe cancellation and their shared storage can coordinate queue claims. Jobs use cancellation checks and pass tokens through. Unique or distributed job locks do not automatically protect the same business row across different jobs. Verify host lifetime, SQL compatibility, concurrency and provider limits before increasing worker count.
- **Observability.** Logs contain job/request identifiers and channel outcomes. The dashboard shows job states. Inspect queue age, expiry lag and per-channel failure rate when evaluating operations. `Succeeded` answers whether the method returned, while inbox persistence and client receipt need separate evidence.
- **Availability.** SQL storage availability affects scheduling and workers. Hosting sleep and redeployments can delay periodic processing. No production duplicate-rate, backlog, shutdown-recovery or end-to-end delivery measurements were established. [Architecture trade-off notes](../21_ARCHITECTURAL_TRADEOFFS_QA.md), [testing guide](03-XUNIT-MOQ-TESTING-LEARNING-GUIDE.md)

## 12. Interview preparation

### Beginner

1. **What is a background job?** It is work executed outside the interaction that requested it. A saved request can return immediately after the queue accepts its later donor outreach.
2. **Why use background processing?** It gives a shorter interactive response and an independent place to handle retries and load. It also suits time-based work such as finding expired records without browser traffic.
3. **Is async the same as background processing?** Async frees a caller to yield while waiting. Awaiting a slow service within an endpoint still makes that service part of the HTTP response path.
4. **What is a long-running operation?** It is an operation whose duration is significant relative to the request budget. Email to one recipient might be brief, while looking up donors and sending many messages can introduce slow and uneven latency.
5. **What happens if an HTTP request takes too long?** Clients and gateways can stop waiting even if server work has completed or continues. A caller then needs a way to distinguish an unknown outcome from a genuine failure.
6. **What is a fire-and-forget job?** A queued invocation that is eligible as soon as a worker can fetch it. The producer does not wait for the business result, but Hangfire still tracks the job.
7. **What is a delayed job?** An invocation that becomes eligible at a specified future time. The time defines eligibility, while queue and worker capacity determine when execution starts.
8. **What is a recurring job?** A persisted schedule that produces individual invocations over time. Each invocation can have its own execution state and retry history.
9. **What is a cron expression?** It is a schedule description using time fields. For example, a minute interval expression can identify the minutes at which an overdue-record scan should be enqueued.
10. **What is Hangfire?** It is a .NET job-processing engine with job storage, scheduling, workers and operational views. Applications submit callable methods rather than embedding every job in an HTTP request.
11. **What is a queue?** It is the collection of eligible work for consumers. A worker takes a job from a queue and runs it independently of the producer.
12. **What does a Hangfire worker do?** It claims a ready job, activates its method’s dependencies and executes it. The result updates the stored job state.
13. **What is job storage?** It is the persistence and coordination layer for jobs, states, schedules and queues. LifeLink uses a SQL Server storage provider.
14. **What is the Hangfire Dashboard?** It shows stored jobs, outcomes and processing servers and can expose operational actions. Its contents make authentication and authorization important.
15. **What is a job ID?** It identifies a Hangfire invocation in storage. It can be logged alongside the application’s request ID so the two records can be correlated.
16. **What is an automatic retry?** It is an attempt scheduled after an execution signals failure. It gives temporary infrastructure problems another chance without requiring the user to resubmit.
17. **Why not create a background job for everything?** Queues add operational complexity and their outcomes are eventual. Work necessary to validate and commit a request usually belongs in the synchronous business path.
18. **What does an operation being idempotent mean?** Repeating it has the same intended effect. Setting an unread flag to read is a useful example. Blindly adding another inbox row usually is not.
19. **Can two jobs process the same record?** Yes, schedules, retries, multiple producers or competing workers can create overlap. Enforce business invariants at the write boundary.
20. **Why does a worker load data again?** The record may have changed while waiting in the queue. Reloading current state lets the job skip obsolete work.

### Intermediate

1. **How does Hangfire persist a job?** It serializes the job’s type, method and argument values through the configured storage API. Workers retrieve that metadata and reconstruct the invocation.
2. **Why pass an ID instead of a domain entity?** IDs keep job payloads small and stable across deployments. Loading the entity at execution also avoids trusting stale status or coordinate snapshots.
3. **How does dependency injection work in a job?** The job activator resolves the class and collaborators in a worker scope. Request-scoped objects from the original HTTP operation should not be reused.
4. **Why is Task.Run different?** Thread-pool work is process-local and usually tied to resources your code owns. It does not give durable scheduling, attempt history or coordination with other hosts.
5. **How is Hangfire different from BackgroundService?** BackgroundService gives a hosted execution loop. Hangfire provides standard scheduling and storage around method invocations, at the cost of operating its backing store.
6. **How are delayed and recurring jobs related?** A delayed job waits once before entering a queue. A recurring schedule emits jobs repeatedly, so an individual occurrence can run or fail independently.
7. **What happens after a restart?** Persisted jobs remain in storage and compatible workers can recover or fetch them after startup. An interrupted side effect may already have happened when the job is attempted again.
8. **How does a job reach Failed?** Unhandled errors reach Hangfire’s state and retry handling. Once the configured retry policy is exhausted it may remain failed for inspection and operator action.
9. **What does Succeeded prove?** The job method completed without a failure visible to the engine. A method that logged and swallowed a channel error can still succeed.
10. **What is a retry backoff?** It spaces attempts after failures so a failing dependency is not immediately overwhelmed. Choose a bounded policy matched to transient failures and execution deadlines.
11. **What are continuations?** They link a subsequent invocation to a prior job state. They help represent dependent steps, while business consistency still needs a design for failure between them.
12. **What are batches?** They group jobs under common processing or follow-up behavior. For example, a reporting batch can join multiple processed partitions before output publication.
13. **Why avoid holding the original request token?** The user may have disconnected by the time a durable job runs. A worker token represents worker or job cancellation, which is a different lifecycle.
14. **Why must dashboards be protected?** They can reveal queue metadata, job details and failure messages, and expose administrative controls. Use server-verified operator identity and least privilege.
15. **What is a conditional update?** It changes a row only if the current database state still satisfies a predicate. The number of affected rows tells the caller whether it won the transition.
16. **Why can a scan and send race?** Another worker or user can change the row between selection and action. Rechecking the state in the write prevents acting on a stale selection.
17. **Why reload requests before outreach?** A requester can cancel or fulfill a request before the job runs. Reloading reduces obsolete outreach, though the record may still change after the check.
18. **Why keep notification persistence separate from live delivery?** An inbox row can remain available after disconnection or push failure. Live delivery uses the current connection and does not establish storage or user receipt.
19. **How does recurring schedule identity matter?** A stable ID means startup updates a schedule rather than registering a new name each time. The individual emitted jobs still have distinct IDs.
20. **Why could expiry be late?** Poll timing, worker downtime, database availability and backlog contribute to delay. Business operations can enforce the deadline independently of whether the visible status has caught up.

### Advanced

1. **How would you confirm a job is safe to retry?** Enumerate every external side effect and test what happens when failure occurs just before and after each step. Use unique event IDs or operation-specific guards for effects that should not repeat.
2. **What is the commit-to-enqueue gap?** Application data can commit before job publication succeeds. Persist intent in the same transaction with an outbox if eventual publication is a requirement.
3. **Does the outbox deliver exactly once?** It closes a missing-intent window but dispatch can replay. Consumers still need to deduplicate or make the effect idempotent.
4. **What is the reminder-claim delivery gap?** Claiming stops a second scanner from notifying concurrently, but a crash after claiming can prevent delivery. Closing the gap requires durable notification intent or a recoverable claim design.
5. **How do you distinguish distributed storage coordination from business concurrency?** The scheduler coordinates work acquisition. SQL predicates, uniqueness or transactions must protect domain invariants across different invocations touching the same records.
6. **How would you scale Hangfire?** Profile queue age, CPU, downstream limits and database pressure. Add appropriate worker capacity, isolate high-volume queues or hosts where necessary, and verify that storage remains within capacity.
7. **How do rolling deployments affect stored jobs?** Persisted method signatures and argument shapes must still be understood by workers. Keep compatibility entry points or plan a queue drain before removing them.
8. **How should a worker handle graceful shutdown?** Propagate cancellation to operations and make the retry point safe. Measure real host shutdown limits and recovery time rather than assuming the default is sufficient.
9. **What is sliding invisibility in a queue?** A fetched job is temporarily hidden from other workers, with the provider renewing the processing claim. A stale claim can eventually become eligible again after interruption.
10. **Why use both retry limits and timeout bounds?** A timeout caps how long one dependency waits. Retry limits cap repeat attempts, and a whole-job budget can prevent one batch from monopolizing workers.
11. **What is a dead-letter workflow?** Terminal failures are retained for investigation and controlled redrive. It requires ownership, safe replay and clear rules for which issues are recoverable.
12. **How would you monitor work that appears successful but has errors?** Measure domain and channel outcomes, not just Hangfire state. Correlate request IDs and observe persisted and live-delivered notifications separately.
13. **How would you handle a giant expiry backlog?** Use a bounded page or batch strategy, efficient provider-level queries, and concurrency limits. Validate that urgent current work still progresses while the backlog drains.
14. **How would you compare two expiry architectures?** A periodic scan reads a set of due rows and naturally accounts for status changes. Per-record delayed jobs exchange scan cost for more schedule records and stale-job handling when requests are reopened.
15. **Why can increasing workers hurt throughput?** Additional workers contend for SQL connections, locks, CPU and provider quotas. Measure the bottleneck before raising concurrency.
16. **What is the role of a service-level objective here?** It defines acceptable expiry lag or delivery completion instead of merely requiring job success. Measure from business timestamps and choose a target backed by observed operations.
17. **Can a successful SignalR send prove a donor saw a notification?** It proves only that the application reached its send boundary successfully. Client receipt and display require their own behavior and any acknowledgment must be designed explicitly.
18. **What would you test for overlapping sweeps?** Use isolated real SQL Server state and controlled concurrent invocations. Check the winning row count, final status and exactly which notification intent is registered.
19. **Why split recipient fan-out into separate jobs?** It lets you choose retry and concurrency per recipient. It creates more job traffic, so use it when delivery reliability and isolation justify that load.
20. **How would you recover after a prolonged outage?** Determine what job or business intent persisted, inspect queue age and affected deadlines, then redrive only safe work. Domain state and delivery logs should guide the decision.

### LifeLink scenarios

1. **Which jobs does LifeLink register?** BloodRequestDonorNotificationJob handles queued outreach, and BloodRequestExpirationJob performs the recurring expiry and reminder scan. They are registered in the API’s Program.cs.
2. **How is job storage selected?** Startup passes the configured SQL Server connection used by the application to Hangfire’s SQL storage provider. Queue and business data operations remain separate writes.
3. **When is fan-out enqueued?** BloodRequestService enqueues after successful creation or reopening if both coordinates exist. An enqueue exception is logged and does not undo the already persisted request.
4. **What happens if there are no coordinates?** Nearby outreach is not scheduled or the worker skips a locationless record. The expiry sweep uses deadlines and still applies.
5. **Does LifeLink schedule one delayed expiration job per request?** It stores each deadline in the blood request and registers one recurring sweep at startup. The database query decides which rows are due on each run.
6. **What are the checked-in timing defaults?** The expiration window is 48 hours, the reminder lead time is six hours, and the processing cron uses a five-minute interval. Effective settings can be overridden in deployment.
7. **How does LifeLink select expiry candidates?** The repository reads Open or PartiallyFulfilled records whose ExpiresAt is at or before the scan clock. The update repeats current-state and deadline checks.
8. **What happens if a request is fulfilled or cancelled between scan and write?** The conditional update no longer matches and reports no transition. The job sends an expiration message only when its update changes the row.
9. **Why might a reminder not be sent even after a claim?** The claim timestamp is committed before notification persistence and push. A send exception or process interruption can leave the timestamp set and the next scan skips it.
10. **What happens when SMTP fails for a donor?** The fan-out job logs an email failure and still attempts the dashboard channel for the recipient. Because the channel error is caught, Hangfire does not automatically retry that specific send.
11. **How many automatic retries are configured?** Both jobs set Attempts to three. This describes retries after qualifying failure rather than a guarantee that the method runs at most four times under all recovery paths.
12. **How does LifeLink authorize the dashboard?** Its dashboard filter checks that the HTTP context has an authenticated identity with the Admin role. The filter executes after authentication in the API pipeline.
13. **Does inviting a specific donor use Hangfire?** DonorInvitationService commits its transaction and awaits NotifyUserAsync directly. General nearby donor outreach is queued separately.
14. **Can the job resolve SignalR from a background scope?** It resolves the notification abstraction, which is implemented by SignalRNotificationService. That service injects IHubContext and needs no live Hub object tied to the original request.
15. **What does reopening a request change?** The service verifies ownership and expired status, resets the deadline and reminder marker through the domain operation, and re-enqueues nearby outreach after the update when coordinates are available.

### Two-minute interview explanation

LifeLink uses Hangfire for work whose timing and failure policy differ from an HTTP request. A requester saves a blood request with a UTC deadline. If the request has coordinates the service enqueues a job with the request ID. The API and worker share a SQL Server storage target, and the worker reloads current request state, finds matching donors and attempts email and an inbox notification independently. Hangfire’s retry filter sees exceptions that escape the job. Per-recipient channel errors are caught and logged.

A second job is registered once as a recurring schedule. It scans active rows for a reminder window and for overdue deadlines. Conditional EF Core updates decide which concurrent execution can claim a reminder or expire a request. The winner notifies the requester. LifeLink persists notifications before attempting SignalR push. I would describe the queue as durable after enqueue, with separate commit-to-enqueue and transition-to-send windows that an outbox could address.

### Expiration flow to recall

Create and persist UTC deadline → startup registers one recurring schedule → worker reads reminders and overdue rows → conditional SQL write wins or no-ops → persist inbox notification → attempt SignalR push. Duplicate write protection is narrower than duplicate-free delivery. The repo configures retry and shutdown cooperation. Production recovery and expiry lag need operational evidence.

## Glossary

- **Worker** — Job consumer that claims and executes invocations.
- **Queue** — Storage-backed list of eligible work.
- **Recurring schedule** — Persistent definition that enqueues jobs at due times.
- **Idempotency** — Repeatability of an operation without repeated intended effect.
- **Outbox** — Durable dispatch intent recorded with the application transaction.
- **Backoff** — Time spacing between failure attempts.
- **Redrive** — Controlled reprocessing after an investigation or fix.

## Revision checklist

- [ ] Distinguish async, queued, delayed and recurring work.
- [ ] Trace job metadata, worker activation and state recording.
- [ ] Explain which LifeLink operations enqueue work and why expiry is a sweep.
- [ ] Explain both conditional update guards and their post-write notification windows.
- [ ] Explain how cancellation, swallowed channel exceptions and retries differ.
- [ ] Describe how to verify worker recovery and expiry lag in an isolated deployment.
