# RAG AND VECTOR DATABASE

<a id="q12-1"></a>

## Q12-1

### Question

Does LifeLink implement retrieval-augmented generation?

### Difficulty

Intermediate

### Concept

RAG retrieves relevant external documents and provides them as context for generation.

### Detailed Answer

The AI features use structured extraction and bounded operational reads. Reading a donor’s own records through domain tools differs from searching a document corpus with semantic ranking. No ingestion, embeddings or vector retrieval was found.

### Project Implementation

Ollama providers and DonorAgentToolService define the active model paths. The FAQ uses rules.

### Source Code Reference

[LifeLink.Infrastructure/AI/OllamaAIProvider.cs](../LifeLink.Infrastructure/AI/OllamaAIProvider.cs) · [LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs](../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs) · [LifeLink.Application/Services/DonorAgentToolService.cs](../LifeLink.Application/Services/DonorAgentToolService.cs) · [LifeLink.Application/Services/ChatbotService.cs](../LifeLink.Application/Services/ChatbotService.cs)

### Why This Approach?

Current needs are structured draft fields and live account state. Both have straightforward sources.

### Alternatives

A future policy FAQ could retrieve curated documents and attach citations if corpus maintenance and permission controls were justified.

### Real-World Scenario

A donor asks about an internal policy that is absent from the app.

### Follow-up Questions

Is every database lookup RAG?

A tool result adds context, but this code has no document retrieval pipeline.

### Interview-Ready Answer

LifeLink uses model calls and scoped tools. RAG and vector search are future design concepts.

---

<a id="q12-2"></a>

## Q12-2

### Question

How would you add a policy knowledge base without exposing donor data?

### Difficulty

Advanced

### Concept

Retrieval authorization and provenance must precede model generation.

### Detailed Answer

Ingest only approved documents with version, audience and expiry metadata. Filter access before retrieval, constrain the response to cited policy snippets, and keep donor-identifying data out of the index. Test missing, stale and ambiguous retrieval results.

### Project Implementation

This is a proposal. Put a new policy retrieval contract beside the existing AI interfaces and keep current user tools and operational SQL independent.

### Source Code Reference

[LifeLink.Application/Services/ChatbotService.cs](../LifeLink.Application/Services/ChatbotService.cs) · [LifeLink.Application/Services/DonorAgentService.cs](../LifeLink.Application/Services/DonorAgentService.cs) · [LifeLink.Application/Services/DonorAgentToolService.cs](../LifeLink.Application/Services/DonorAgentToolService.cs) · [LifeLink.Infrastructure/AI/OllamaSettings.cs](../LifeLink.Infrastructure/AI/OllamaSettings.cs)

### Why This Approach?

A public policy corpus with explicit versioning is easier to govern than a combined vector index of operational records.

### Alternatives

Keyword search or a curated FAQ may suffice for a small corpus. Vector or hybrid search needs ranking evaluation and indexing.

### Real-World Scenario

A versioned public document changes the onboarding workflow. The assistant cites the current policy or abstains.

### Follow-up Questions

What would you measure?

Retrieval relevance, citation correctness, stale-answer rate and authorization failures.

### Interview-Ready Answer

I would isolate approved policy content in a permissioned retrieval layer and evaluate citations before rollout.
