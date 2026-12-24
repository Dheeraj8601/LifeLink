# PROBLEM STATEMENT AND REQUIREMENTS

<a id="q02-1"></a>

## Q02-1

### Question

What problem is the request and donor coordination workflow intended to solve?

### Difficulty

Beginner

### Concept

A requirement should connect a user need to an observable outcome.

### Detailed Answer

People need a structured way to express demand, discover candidates, and know which units are actually confirmed. The system models requests, verified donors and participation independently so each actor can act with an accurate view.

### Project Implementation

README documents the requirements. BloodRequest, RequestResponse and Donation express separate states.

### Source Code Reference

[README.md](../README.md) · [LifeLink.Domain/Entities/BloodRequest.cs](../LifeLink.Domain/Entities/BloodRequest.cs) · [LifeLink.Domain/Entities/RequestResponse.cs](../LifeLink.Domain/Entities/RequestResponse.cs) · [LifeLink.Domain/Entities/Donation.cs](../LifeLink.Domain/Entities/Donation.cs)

### Why This Approach?

Structured state reduces ambiguity compared with informal participation messages.

### Alternatives

A list of donor phone numbers would be easier to create but has weak consent, status and progress workflows.

### Real-World Scenario

A donor responds to a two-unit request and the owner can track final confirmation separately.

### Follow-up Questions

Who established the real market need?

Git and README document the project goal. No user research evidence was found.

### Interview-Ready Answer

The problem is coordination from discovery through fulfillment. Each actor needs accurate status and a clear next step.

---

<a id="q02-2"></a>

## Q02-2

### Question

Which non-functional requirements can you substantiate?

### Difficulty

Intermediate

### Concept

Non-functional requirements describe constraints such as consistency, latency and operability.

### Detailed Answer

Ownership and concurrency controls are visible in code. Paging and caching are techniques for cost control, and readiness and liveness provide operational signals. An SLO needs a measured target and a monitoring window.

### Project Implementation

Role policies, row locks, pagination and two health routes are implemented.

### Source Code Reference

[LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Infrastructure/Repositories/UnitOfWork.cs](../LifeLink.Infrastructure/Repositories/UnitOfWork.cs) · [LifeLink.Infrastructure/Repositories/DonorRepository.cs](../LifeLink.Infrastructure/Repositories/DonorRepository.cs) · [LifeLink.Api/Health/HealthCheckEndpointExtensions.cs](../LifeLink.Api/Health/HealthCheckEndpointExtensions.cs)

### Why This Approach?

Implementation evidence supports discussing architectural intent and its limits.

### Alternatives

Formal acceptance criteria could attach load, availability and retention targets to the user flows.

### Real-World Scenario

A recruiter asks for performance gains from spatial filtering. Present the design and propose an experiment with fixed rows and radius.

### Follow-up Questions

What load is supported?

Capacity remains unmeasured. Establish a controlled baseline.

### Interview-Ready Answer

I can demonstrate access and consistency controls and describe the intended optimizations. Service-level results require runtime measurement.
