# API AND INTEGRATION

<a id="q09-1"></a>

## Q09-1

### Question

Why do several list endpoints return pagination metadata?

### Difficulty

Intermediate

### Concept

A page contract describes the current window and how much work remains.

### Detailed Answer

Bounded query sizes control response cost and allow dashboards to request further results. Review queries filter first, count the result set and then apply deterministic offset paging. Clients depend on both items and metadata.

### Project Implementation

ReviewedDonorsController, ReviewedDonorRepository and ReviewedDonors.jsx define the reviewed queue contract.

### Source Code Reference

[LifeLink.Api/Controllers/ReviewedDonorsController.cs](../LifeLink.Api/Controllers/ReviewedDonorsController.cs) · [LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs](../LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs#L45) · [LifeLink.Client/src/features/admin/components/ReviewedDonors.jsx](../LifeLink.Client/src/features/admin/components/ReviewedDonors.jsx)

### Why This Approach?

It gives the UI enough context to navigate and avoids sending entire tables.

### Alternatives

Cursor paging helps deep pages and moving datasets at the cost of arbitrary page jumps and exact totals.

### Real-World Scenario

An admin filters to a reviewed status and retrieves the second page.

### Follow-up Questions

What if rows change between count and fetch?

The items and count may reflect slightly different states unless a consistent snapshot is used.

### Interview-Ready Answer

The endpoint filters before it pages and returns metadata to drive the dashboard.

---

<a id="q09-2"></a>

## Q09-2

### Question

Which external calls are part of the request path?

### Difficulty

Intermediate

### Concept

External adapters isolate service-specific protocols and failure behavior.

### Detailed Answer

SMTP sends recovery email. Typed HTTP clients call Ollama for request drafting and donor assistance. SQL Server also stores application and Hangfire state. The API-hosted SignalR hub publishes notifications to browsers.

### Project Implementation

Program wires MailKitEmailService and two Ollama HTTP clients. AuthService awaits mail and the model endpoints await their adapters.

### Source Code Reference

[LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Infrastructure/Email/MailKitEmailService.cs](../LifeLink.Infrastructure/Email/MailKitEmailService.cs) · [LifeLink.Infrastructure/AI/OllamaAIProvider.cs](../LifeLink.Infrastructure/AI/OllamaAIProvider.cs) · [LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs](../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs) · [LifeLink.Application/Services/AuthService.cs](../LifeLink.Application/Services/AuthService.cs)

### Why This Approach?

Stable interfaces keep SMTP and model details away from React and make adapters independently testable.

### Alternatives

Background delivery can keep HTTP latency predictable but needs queue status and retries users can understand.

### Real-World Scenario

Ollama is unavailable and a requester can still fill the form manually.

### Follow-up Questions

Is RabbitMQ used?

It appears in planning text. The active job integration is Hangfire.

### Interview-Ready Answer

SQL, SMTP and Ollama are external dependencies. SignalR and Hangfire are integrated into the API process.
