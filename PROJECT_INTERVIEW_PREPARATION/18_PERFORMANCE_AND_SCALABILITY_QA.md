# PERFORMANCE AND SCALABILITY

<a id="q18-1"></a>

## Q18-1

### Question

Which performance techniques are implemented and which results are measured?

### Difficulty

Intermediate

### Concept

Optimization evidence separates design mechanisms from benchmark results.

### Detailed Answer

SQL-side paging and projections limit rows and payload. No-tracking reads avoid tracking overhead where used. A versioned donor cache and city cache reuse some data. The audit measured a Vite build artifact and left query speed and throughput unmeasured.

### Project Implementation

See donor and reviewed repositories, cache services and the audit metrics.

### Source Code Reference

[LifeLink.Infrastructure/Repositories/DonorRepository.cs](../LifeLink.Infrastructure/Repositories/DonorRepository.cs) · [LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs](../LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs) · [LifeLink.Application/Services/DonorService.cs](../LifeLink.Application/Services/DonorService.cs) · [LifeLink.Application/Services/CityService.cs](../LifeLink.Application/Services/CityService.cs) · [archive/METRICS_AND_EVIDENCE.md](archive/METRICS_AND_EVIDENCE.md)

### Why This Approach?

Benchmarks need representative data and configurations to support causal statements.

### Alternatives

A distributed cache or dedicated read model could benefit replicas if cache invalidation and hit-rate data support it.

### Real-World Scenario

A recruiter asks how much caching improved response time.

### Follow-up Questions

How would you answer?

Describe the implementation, then name the workload and metrics needed for measurement.

### Interview-Ready Answer

I can show the paging, cache and query shaping in code. Performance gains require a measured workload.

---

<a id="q18-2"></a>

## Q18-2

### Question

What changes when you scale the API to multiple replicas?

### Difficulty

Advanced

### Concept

In-memory coordination is instance-local while database state is shared.

### Detailed Answer

Replicas share SQL/Hangfire state, but cache versions and per-IP counters live in each process. A SignalR event needs delivery to connections on other instances. Confirm SQL locking still holds and establish routing, backplane and retry behavior.

### Project Implementation

Program configures memory caching, SignalR, rate limits and SQL Hangfire. DonorCacheVersion is in-process.

### Source Code Reference

[LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Application/Services/DonorCacheVersion.cs](../LifeLink.Application/Services/DonorCacheVersion.cs) · [LifeLink.Client/src/core/signalr/notificationService.js](../LifeLink.Client/src/core/signalr/notificationService.js) · [LifeLink.Infrastructure/Repositories/UnitOfWork.cs](../LifeLink.Infrastructure/Repositories/UnitOfWork.cs)

### Why This Approach?

Identifying per-instance state helps avoid correctness and consistency surprises during horizontal scaling.

### Alternatives

Use shared cache/invalidation, a supported SignalR service/backplane, and edge throttling. Each adds operational overhead.

### Real-World Scenario

An admin verifies on replica A while a client on replica B still holds cached state.

### Follow-up Questions

Can sticky sessions solve all of it?

They can help connection routing and still leave distributed cache and ingress issues.

### Interview-Ready Answer

I’d validate shared SQL behavior first and address SignalR, throttling and cache invalidation across replicas.
