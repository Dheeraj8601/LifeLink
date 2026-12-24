# BACKEND ENGINEERING

<a id="q06-1"></a>

## Q06-1

### Question

How does a request move through the ASP.NET Core API?

### Difficulty

Intermediate

### Concept

Middleware passes requests through transport, routing and policy before endpoint execution.

### Detailed Answer

Routing selects an action, CORS handles browser access, rate limiting and authorization apply, and model binding validates input before application workflow logic. Explicit controller mappings shape common status codes. Middleware ordering affects endpoint policy selection.

### Project Implementation

Program.cs configures the pipeline. BloodRequestsController uses ApiController and role attributes on sensitive paths.

### Source Code Reference

[LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Api/Controllers/BloodRequestsController.cs](../LifeLink.Api/Controllers/BloodRequestsController.cs)

### Why This Approach?

Central policy is consistent and domain validation can account for current state.

### Alternatives

Endpoint filters or minimal APIs can reduce controller boilerplate at a different composition cost.

### Real-World Scenario

An authenticated donor POSTs a requester-only request and authorization blocks it.

### Follow-up Questions

Where should ownership be checked?

After caller identity is available, against the resource and operation in the use case.

### Interview-Ready Answer

Middleware handles cross-cutting policy, controllers translate HTTP, and application services apply the business rules.

---

<a id="q06-2"></a>

## Q06-2

### Question

Why is validation split between transport and application layers?

### Difficulty

Advanced

### Concept

Shape validation and state validation answer different questions.

### Detailed Answer

HTTP validation can reject missing values and malformed shapes. A valid shape can still fail because the owner differs, the request expired or the donor has a conflicting commitment. Use cases enforce these checks regardless of entry point.

### Project Implementation

BloodRequestsController validates request data. RequestResponseService checks status and eligibility. Domain operations constrain transitions.

### Source Code Reference

[LifeLink.Api/Controllers/BloodRequestsController.cs](../LifeLink.Api/Controllers/BloodRequestsController.cs) · [LifeLink.Application/Services/RequestResponseService.cs](../LifeLink.Application/Services/RequestResponseService.cs) · [LifeLink.Domain/Entities/RequestResponse.cs](../LifeLink.Domain/Entities/RequestResponse.cs)

### Why This Approach?

Business invariants stay close to current state and remain reusable by jobs or other endpoints.

### Alternatives

A centralized validator can share common input rules, while invariant checks still need resource queries and transaction scope.

### Real-World Scenario

A valid response payload arrives for a request that expired milliseconds earlier.

### Follow-up Questions

Should every invalid request return 400?

Use the HTTP outcome that reflects invalid input, denied access or state conflict.

### Interview-Ready Answer

Transport validation checks the request shape. The service checks whether the operation is valid now.
