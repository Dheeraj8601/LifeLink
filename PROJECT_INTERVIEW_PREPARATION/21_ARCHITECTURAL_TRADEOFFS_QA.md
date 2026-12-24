# ARCHITECTURAL TRADEOFFS

<a id="q21-1"></a>

## Q21-1

### Question

Why is a modular monolith a practical fit today?

### Difficulty

Intermediate

### Concept

A modular monolith retains a single process while using internal boundaries.

### Detailed Answer

Core workflows share SQL and transactional consistency. One API host simplifies jobs and deployment for a portfolio app. Layers and contracts support refactoring and testing. Costs include shared scaling and runtime blast radius.

### Project Implementation

LifeLink.slnx and Program.cs compose the API, application, domain and infrastructure projects.

### Source Code Reference

[LifeLink.slnx](../LifeLink.slnx) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Infrastructure/Repositories/UnitOfWork.cs](../LifeLink.Infrastructure/Repositories/UnitOfWork.cs)

### Why This Approach?

The design fits strongly coupled workflows without distributed transactions.

### Alternatives

Split worker hosting first if worker resources affect API latency. Separate bounded contexts only when ownership or load warrants it.

### Real-World Scenario

Donor fan-out grows much faster than dashboard traffic.

### Follow-up Questions

Would you split donation confirmation from requests immediately?

The shared invariant makes that an expensive early split.

### Interview-Ready Answer

One deployment makes cross-entity consistency easier, and the layered structure gives me extraction seams.

---

<a id="q21-2"></a>

## Q21-2

### Question

Which future enhancement has the strongest source-based case?

### Difficulty

Advanced

### Concept

Architecture evolution should target a specific failure mode and be measurable.

### Detailed Answer

A transactional outbox would record the intent to notify within the same commit as the request change. A dispatcher could send later with retry and idempotency. Validate the need with enqueue failure and queue-age observations.

### Project Implementation

BloodRequestService currently schedules after persistence, and SignalRNotificationService persists then pushes.

### Source Code Reference

[LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L143) · [LifeLink.Api/Services/SignalRNotificationService.cs](../LifeLink.Api/Services/SignalRNotificationService.cs) · [LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs](../LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs)

### Why This Approach?

The enhancement addresses the observed handoff window without rewriting the entire application.

### Alternatives

A reconciliation job is a smaller intermediate control. A broker alone still leaves database-to-broker handoff risk.

### Real-World Scenario

An API process exits after writing a request and before successfully enqueueing notification.

### Follow-up Questions

What new failure mode appears?

Outbox backlog and duplicate dispatch need operational monitoring and idempotency.

### Interview-Ready Answer

I’d consider an outbox first if measured delivery gaps justify it, because it targets a concrete post-commit window.
