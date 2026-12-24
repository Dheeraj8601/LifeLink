# AI AGENTS

<a id="q11-1"></a>

## Q11-1

### Question

What makes the donor assistant a bounded agent workflow?

### Difficulty

Advanced

### Concept

A bounded agent maps a conversational intent to developer-defined capabilities.

### Detailed Answer

The service accepts model decisions within a defined application contract. Supported reads execute through explicit tools using the authenticated donor identity. Write-oriented requests can be guided into the existing dashboard workflow. The execution boundary remains application-owned.

### Project Implementation

DonorAIController resolves caller identity. DonorAgentService and DonorAgentToolService orchestrate allowed behaviors.

### Source Code Reference

[LifeLink.Api/Controllers/DonorAIController.cs](../LifeLink.Api/Controllers/DonorAIController.cs) · [LifeLink.Application/Services/DonorAgentService.cs](../LifeLink.Application/Services/DonorAgentService.cs) · [LifeLink.Application/Services/DonorAgentToolService.cs](../LifeLink.Application/Services/DonorAgentToolService.cs) · [LifeLink.Client/src/features/donorAgent/components/DonorAIAssistant.jsx](../LifeLink.Client/src/features/donorAgent/components/DonorAIAssistant.jsx)

### Why This Approach?

An explicit tool boundary reduces accidental cross-user access and preserves business rules.

### Alternatives

An autonomous write agent would require action approval, audit and transactional guards. A deterministic intent router gives predictability.

### Real-World Scenario

A donor asks about pending invitations and receives information scoped to their account.

### Follow-up Questions

Where does the user ID come from?

The authenticated principal determines tool scope.

### Interview-Ready Answer

The model helps interpret requests. Application code decides which authenticated reads can run.

---

<a id="q11-2"></a>

## Q11-2

### Question

How would you explain the difference between the FAQ and donor agent?

### Difficulty

Intermediate

### Concept

A deterministic intent matcher and a model-driven tool workflow have different runtime behavior.

### Detailed Answer

The FAQ handles known support intents with fixed responses. The donor assistant calls an Ollama provider and can use application tools tied to the signed-in donor. The first has low operational overhead, and the second handles richer language and context.

### Project Implementation

ChatbotService sits behind ChatbotController; DonorAgentService uses the model provider and tool service.

### Source Code Reference

[LifeLink.Application/Services/ChatbotService.cs](../LifeLink.Application/Services/ChatbotService.cs) · [LifeLink.Api/Controllers/ChatbotController.cs](../LifeLink.Api/Controllers/ChatbotController.cs) · [LifeLink.Application/Services/DonorAgentService.cs](../LifeLink.Application/Services/DonorAgentService.cs) · [LifeLink.Application/Services/DonorAgentToolService.cs](../LifeLink.Application/Services/DonorAgentToolService.cs)

### Why This Approach?

Common support questions can be answered consistently without a model call, while account-specific assistance needs scoped context.

### Alternatives

A single assistant simplifies UX but would combine distinct trust boundaries and reliability profiles.

### Real-World Scenario

A guest asks how registration works. A donor asks which invitations are pending.

### Follow-up Questions

Can the FAQ see donations?

Its rule-based service has no donor tooling in its workflow.

### Interview-Ready Answer

The FAQ answers predefined public questions. The donor assistant is authenticated and can look up scoped state.
