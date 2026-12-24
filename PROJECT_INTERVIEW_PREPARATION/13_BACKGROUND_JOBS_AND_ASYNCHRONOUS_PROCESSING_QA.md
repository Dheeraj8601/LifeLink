# BACKGROUND JOBS AND ASYNCHRONOUS PROCESSING

<a id="q13-1"></a>

## Q13-1

### Question

What runs synchronously and what runs in Hangfire?

### Difficulty

Intermediate

### Concept

Background jobs decouple latency and provide durable scheduling.

### Detailed Answer

Request validation and persistence occur on the API request. The fan-out job finds eligible donors and sends notifications later, and a recurring expiration job handles expiry and reminders. Direct interactions may still await notification, email or model calls.

### Project Implementation

BloodRequestService calls the scheduler post-persistence. Program registers Hangfire SQL storage and recurring processing.

### Source Code Reference

[LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L143) · [LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs](../LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs)

### Why This Approach?

Geospatial fan-out work scales with recipient count and fits a worker better than a request budget.

### Alternatives

An outbox plus separate worker gives stronger handoff and scaling at greater complexity.

### Real-World Scenario

A requester posts a request that matches many donors.

### Follow-up Questions

Does the job share the host?

Yes. Hangfire is added to the same API process in startup.

### Interview-Ready Answer

Request creation persists synchronously, then Hangfire handles donor fan-out and periodic expiry.

---

<a id="q13-2"></a>

## Q13-2

### Question

Where can failures occur between persisted state and notification delivery?

### Difficulty

Advanced

### Concept

A database transaction covers its own writes. Downstream operations have independent outcomes.

### Detailed Answer

Create or reopen can commit before enqueue. The adapter can store an inbox entry before live SignalR publication. A failed push leaves durable inbox evidence, but recovery needs a later fetch. Retry and deduplication rules determine visible duplicates.

### Project Implementation

BloodRequestService schedules after persistence. SignalRNotificationService adds the inbox record before sending to the user group.

### Source Code Reference

[LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L143) · [LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L453) · [LifeLink.Api/Services/SignalRNotificationService.cs](../LifeLink.Api/Services/SignalRNotificationService.cs) · [LifeLink.Infrastructure/Repositories/NotificationRepository.cs](../LifeLink.Infrastructure/Repositories/NotificationRepository.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs)

### Why This Approach?

Post-commit publication avoids broadcasting uncommitted state.

### Alternatives

A transactional outbox improves job handoff and a deduplication key can make consumers idempotent.

### Real-World Scenario

SQL saves successfully while SignalR briefly disconnects.

### Follow-up Questions

Do job retries imply exactly-once delivery?

No. Retries and recipient-level catches create different failure outcomes.

### Interview-Ready Answer

The database and live delivery are separate steps. I’d add an outbox if the handoff needed stronger guarantees.
