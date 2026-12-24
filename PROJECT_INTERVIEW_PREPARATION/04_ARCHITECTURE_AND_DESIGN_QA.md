# ARCHITECTURE AND DESIGN

<a id="q04-1"></a>

## Q04-1

### Question

How does dependency inversion appear in LifeLink?

### Difficulty

Intermediate

### Concept

High-level use cases should depend on contracts for infrastructure behavior.

### Detailed Answer

Controllers call application service interfaces. Application code consumes repository, notification and token contracts. API startup binds those contracts to EF, SMTP, SignalR and JWT implementations. A modular monolith can still have clear compile-time boundaries.

### Project Implementation

Inspect the solution and AddScoped or AddHttpClient registrations in Program.cs.

### Source Code Reference

[LifeLink.slnx](../LifeLink.slnx) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Infrastructure/Repositories/UnitOfWork.cs](../LifeLink.Infrastructure/Repositories/UnitOfWork.cs) · [LifeLink.Api/Services/SignalRNotificationService.cs](../LifeLink.Api/Services/SignalRNotificationService.cs)

### Why This Approach?

Composition at the edge makes use cases easier to test with fakes and allows adapters to evolve independently.

### Alternatives

A vertical-slice project can reduce assembly boundaries with discipline. Separate services add operational and distributed consistency cost.

### Real-World Scenario

A test supplies a fake notification adapter without SMTP or SignalR.

### Follow-up Questions

Is it fully pure Clean Architecture?

It is Clean Architecture-inspired. Application services also use framework abstractions such as logging and caching.

### Interview-Ready Answer

The API composes a layered monolith. Business use cases depend on interfaces and infrastructure implements them.

---

<a id="q04-2"></a>

## Q04-2

### Question

How do the repository and unit-of-work patterns cooperate?

### Difficulty

Advanced

### Concept

A repository exposes data operations and a unit of work defines the consistency boundary.

### Detailed Answer

A transactional service can lock and query records, mutate several entities and commit together. Repository methods share the scoped DbContext, so their SQL operations use the active transaction. A notification sent after commit needs separate delivery reasoning.

### Project Implementation

DonationService and RequestResponseService call UnitOfWork.ExecuteInTransactionAsync with scoped repositories.

### Source Code Reference

[LifeLink.Application/Services/DonationService.cs](../LifeLink.Application/Services/DonationService.cs#L43) · [LifeLink.Application/Services/RequestResponseService.cs](../LifeLink.Application/Services/RequestResponseService.cs#L199) · [LifeLink.Infrastructure/Repositories/UnitOfWork.cs](../LifeLink.Infrastructure/Repositories/UnitOfWork.cs) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs)

### Why This Approach?

The workflow owns the transaction because only it knows which updates must succeed together.

### Alternatives

Using DbContext directly in a command handler reduces adapter code but couples use cases to persistence details.

### Real-World Scenario

A confirmation updates donation, request progress and donor cooldown as one operation.

### Follow-up Questions

Can this guarantee publication?

Database commit and SignalR send occupy separate steps.

### Interview-Ready Answer

Repositories handle persistence. The application service defines which operations belong in the same transaction.
