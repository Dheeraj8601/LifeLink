# AI AND LLM

<a id="q10-1"></a>

## Q10-1

### Question

What does Ollama do when a requester describes a need?

### Difficulty

Intermediate

### Concept

Structured extraction maps unstructured language into candidate form fields.

### Detailed Answer

The model proposes a structured draft. The provider interprets the response, and the UI exposes the fields for review. Creating a request still runs through the regular authenticated controller and application rules.

### Project Implementation

BloodRequestAIController invokes OllamaAIProvider. CreateBloodRequestPage consumes the extraction response separately from submission.

### Source Code Reference

[LifeLink.Api/Controllers/BloodRequestAIController.cs](../LifeLink.Api/Controllers/BloodRequestAIController.cs) · [LifeLink.Infrastructure/AI/OllamaAIProvider.cs](../LifeLink.Infrastructure/AI/OllamaAIProvider.cs) · [LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx](../LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx) · [LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs)

### Why This Approach?

Human review and revalidation constrain the effect of model errors.

### Alternatives

A rule parser is deterministic for simple phrasing but brittle across languages and free-text variations.

### Real-World Scenario

A user enters a sentence containing urgency and a unit number and corrects the draft before posting.

### Follow-up Questions

Does this assistant create records directly?

Draft generation and request creation are separate paths.

### Interview-Ready Answer

Ollama drafts fields from prose. The requester reviews them and the regular API validates submission.

---

<a id="q10-2"></a>

## Q10-2

### Question

How would you evaluate the model integration?

### Difficulty

Advanced

### Concept

LLM quality requires fixed fixtures, explicit scoring and operational measurements.

### Detailed Answer

Create versioned synthetic prompts with expected blood group, urgency and units. Measure per-field match, valid JSON rate, correction rate and response latency. Record model identifier and configuration so regression comparisons are reproducible.

### Project Implementation

Ollama settings and typed providers provide the seams. The repository has no measured AI benchmark in the audit.

### Source Code Reference

[LifeLink.Infrastructure/AI/OllamaSettings.cs](../LifeLink.Infrastructure/AI/OllamaSettings.cs) · [LifeLink.Infrastructure/AI/OllamaAIProvider.cs](../LifeLink.Infrastructure/AI/OllamaAIProvider.cs) · [LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs](../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs) · [archive/TESTING_AND_QUALITY.md](archive/TESTING_AND_QUALITY.md)

### Why This Approach?

Evaluation should catch plausible but incorrect answers as well as provider failures.

### Alternatives

Human ratings add context. A labelled harness provides repeatability for regressions.

### Real-World Scenario

A model change improves latency and starts confusing units with times in sample prompts.

### Follow-up Questions

Would exact match capture everything?

Pair it with semantic/rule checks and human review for ambiguous input.

### Interview-Ready Answer

I’d measure parse validity, expected field accuracy and latency on fixed synthetic examples before claiming improvements.
