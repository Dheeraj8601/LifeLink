# Understanding LLMs, Ollama, Prompt Engineering, Tool Calling and AI Agents — LifeLink Implementation

**Reading path.** Start with how a language model produces text. Then follow the boundary between a model’s suggestion and an authorized application action. The code references use the LifeLink application baseline inherited from develop `09c5fd5`.

## 1. Artificial intelligence fundamentals

| Term | Meaning | Example |
| --- | --- | --- |
| AI | Broad category of systems designed to perform tasks associated with human intelligence | Classifying a request description |
| Machine learning | Producing a model that learns patterns from examples | Learning typical text associated with an intent |
| Deep learning | Machine learning using neural networks with multiple layers | A transformer that learns language representations |
| Generative AI | Models that produce new content in response to input | Drafting a structured record from prose |
| LLM | Large language model trained to work with sequences of tokens | Llama 3.2 generating a JSON response |
| Token | Unit of text representation such as a word piece, punctuation, or a whole short word | `O+` may occupy multiple tokens depending on tokenizer |
| Context window | Capacity of tokens available to a model for a request, including its instructions, data, and room for output | A long list of invitations consumes some of the available budget |
| Parameter and weight | Parameter is a learned numeric value. Weights are parameters that determine how signals are transformed | An attention projection learned during training |
| Inference | Running the trained model on new input | Calling an endpoint with a donor’s question |
| Temperature | A sampling setting that adjusts output variability | Lower values favor the most probable continuations |
| Hallucination | Plausible model output unsupported by the supplied evidence | Making up an invitation date |
| Embedding | Vector representation of text or other input | Comparing semantic similarity between a question and documents |

**Training** updates model parameters from examples. **Inference** uses those learned parameters to produce a response. Supplying the database’s current results as input changes what the model sees for that request. It does not train the model. A rule-based chatbot maps known phrases to written answers. An LLM can generalize to phrasing a developer did not enumerate, but output still requires validation.

## 2. How a model generates a response

1. A tokenizer converts the input to token IDs. A template typically encodes message roles and separators along with their text.
2. The model represents token IDs and positions as vectors. Transformer layers transform those representations. **Attention** lets a position weigh relevant earlier positions when generating a response. For example, the generation of a date can be influenced by earlier instructions about the current date and a user phrase such as “tomorrow.”
3. The model computes scores for possible next tokens. The runtime chooses a token, appends it, and repeats until a stopping criterion, such as an end token or output limit.
4. The application decodes the generated tokens into text. This text can contain prose or JSON. Correct punctuation does not make facts correct.

A small prompt change may shift the distribution. Sampling settings, model versions and inference environments can also affect repeatability. A model optimizes for likely continuation, so an unsupported answer can look fluent. An LLM’s language skill is a reason to summarize an authorized record. The record remains the authority.

## 3. Ollama and inference infrastructure

Ollama is a model runtime and API surface. It manages models and serves inference. The model is the learned artifact a runtime loads. A tag such as `llama3.2:latest` identifies a selected model variant or alias. A mutable tag can point to a different artifact later, so record model provenance when comparing benchmark results.

```text
ollama list
ollama pull llama3.2:latest
ollama run llama3.2:latest
```

These are commands a developer can use with an installed Ollama runtime. Listing shows locally available models. Pulling retrieves the artifacts required to run the model. Running starts an interactive inference session. LifeLink connects over HTTP and does not invoke these commands.

With local inference, input travels to the runtime on the host or configured private network. The model weights and context cache consume memory. CPU inference can work with sufficient RAM but may have higher latency. GPU acceleration depends on hardware support and available VRAM. Quantization reduces model memory at a potential quality cost. A hosted inference service shifts provisioning and scaling to a provider and introduces network, quota, cost and data-handling considerations. A localhost endpoint on a deployed web server means that server, not the visitor’s machine. A missing process, wrong URL, missing model or exhausted host can surface as connection failure, provider status or timeout. [Ollama CLI](https://docs.ollama.com/cli), [Ollama Chat API](https://docs.ollama.com/api/chat)

## 4. Why an ASP.NET Core application mediates inference

The browser sends an application command. The backend knows the authenticated identity, selects a prompt and provider, interprets output, and controls what data goes to inference. A typed `HttpClient` can centralize a base URL and per-request timeout. Dependency injection allows tests to replace a provider interface. Configuration keys can be overridden by environment variables without changing code.

This generic example illustrates the transport shape after creating a configured `HttpClient`. It runs in application code that already validated the user request.

```csharp
using System.Net.Http.Json;

using var response = await client.PostAsJsonAsync(
    "/api/chat",
    new
    {
        model = "llama3.2:latest",
        stream = false,
        messages = new[]
        {
            new { role = "system", content = "Summarize in one sentence." },
            new { role = "user", content = description }
        }
    },
    cancellationToken);

response.EnsureSuccessStatusCode();
var json = await response.Content.ReadAsStringAsync(cancellationToken);
```

The POST sends JSON, and `stream = false` requests one complete response. `EnsureSuccessStatusCode` handles failed HTTP statuses before payload parsing. The cancellation token lets caller cancellation propagate. A timeout sets a different upper bound at the client. Always parse the outer response and validate the inner model text before acting on it. At the API boundary distinguish invalid user input, a failed dependency, a malformed model result, and a timed-out upstream. Apply rate limits to manage workload and use a fallback that leaves the core task available where possible.

LifeLink uses `IOptions<OllamaSettings>`, two typed HTTP clients, per-call cancellation and controllers that translate selected provider exceptions. The requester form remains editable after extraction failure. The donor assistant has an iteration-limit response, and provider failure gives a user-facing HTTP error. The FAQ exists as a separate capability.

## 5. Prompt engineering

A **prompt** is the instruction and information supplied to the model. **Prompt engineering** designs that input so a task has clear scope, evidence and output requirements. A **system prompt** gives the application’s task and behavioral rules. A **user prompt** is what the user asks. A provider may expose a **developer** message role or equivalent instruction level. LifeLink’s providers send role/content messages with application instructions in the system role.

**Context injection** supplies task data such as a current date or tool result. **Templating** creates the prompt using controlled substitutions. **Structured output** has a defined shape. **JSON** is the serialization syntax. A JSON object with a missing key or wrong value is still unusable as a business response.

| Style | Teaching example | Consequence |
| --- | --- | --- |
| Vague | “Read this and fill everything in.” | The model may guess fields and invent a date |
| Constrained | “Return bloodGroup, unitsRequired and requiredDate. Use null for absent values. Resolve relative dates using the supplied reference date.” | The backend can parse a small contract and prompt the user for unknowns |
| Grounded | “Summarize only the authorized invitation rows. Say when there are none.” | The task has a source of truth and a defined empty result |

**Prompt injection** occurs when untrusted text is interpreted as a new instruction, such as notes inside a record that tell an assistant to change its summary format. Keep user text and tool results distinctly labeled, constrain output, and enforce permissions in code. A model can still misunderstand instructions. The server should verify tool names and identity every time and treat generated values as suggestions unless a normal application workflow validates them.

## 6. Tool calling from first principles

A tool is an application function exposed to the orchestration layer. Its definition describes what it does. A schema describes the shape and allowed values of arguments such as a status filter. The model can produce a tool *request*. The backend validates it, resolves the authenticated identity and executes a function it already owns. Any SQL runs through the normal application data-access layer.

Generic example. The user asks “How many of my invitations are pending?” A tool definition offers `countInvitations(status)`. The model returns the name and `{"status":"Pending"}`. The backend checks the name against its registry, validates that Pending is allowed and supplies identity from the authenticated request. The tool returns `{"count":2}`. The backend attaches that result to the next model request, and the model answers with the count in ordinary language. A valid tool request is distinct from an authorized tool execution. [Ollama native tool calling](https://docs.ollama.com/capabilities/tool-calling)

```mermaid
sequenceDiagram
    actor U as User
    participant App as Application
    participant Model as Language model
    participant Tool as Authorized tool
    U->>App: Ask about pending invitations
    App->>Model: User question and tool definition
    Model-->>App: Tool name and status argument
    App->>App: Validate name and status and resolve identity
    App->>Tool: Query pending count for current user
    Tool-->>App: Count of two
    App->>Model: Add authorized count to context
    Model-->>App: Generate answer using count
    App-->>U: Show response
```

## 7. What makes a system agent-like?

A common conceptual loop is **observe → choose a next step → execute a permitted tool → observe its result → continue or finish**. Planning is selecting a sequence of steps toward a goal. State is the data needed for the next step. Memory is information retained across turns or sessions. Orchestration is the code that connects these steps and enforces application policy. Guardrails include tool permission checks, iteration limits, response validation and human approval where appropriate.

| Pattern | Defining behavior |
| --- | --- |
| Rule-based chatbot | Prewritten logic selects a response |
| Simple LLM chatbot | Takes user input and generates a reply |
| LLM with tool calling | Requests an application function and can use its result |
| Tool-using agent | Chooses between allowed steps and can continue in a bounded loop |
| Autonomous agent | Initiates or completes multi-step goals with broader delegated action, potentially without immediate human input |
| Multi-agent system | Coordinates multiple separately scoped agents |

An agent-like loop can multiply latency and amplify mistakes. Useful controls include strict authority boundaries, bounded state, repeat detection, time budgets, and an explicit stop condition. The LifeLink donor assistant is a bounded read-only loop tied to a user request.

## 8. The actual LifeLink AI implementation

| Feature | Entry point | Execution |
| --- | --- | --- |
| Rule-based FAQ | `ChatbotWidget` and `POST /api/chatbot/message` | `ChatbotController` calls `IChatbotService.GetResponse`. `ChatbotService` normalizes text and uses keyword cases and curated responses. [Controller](../../LifeLink.Api/Controllers/ChatbotController.cs), [service](../../LifeLink.Application/Services/ChatbotService.cs) |
| Request draft | `CreateBloodRequestPage.handleAIExtraction` → `bloodRequestService.extractBloodRequest` → `POST /api/ai/blood-requests/extract` | `BloodRequestAIController.ExtractBloodRequest` requires `RequesterOnly` and delegates to `IBloodRequestAIService.ExtractBloodRequestAsync`. [UI](../../LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx#L49), [controller](../../LifeLink.Api/Controllers/BloodRequestAIController.cs) |
| Donor assistant | `DonorAIAssistant` → `donorAgentService.sendMessage` → `POST /api/ai/donor-agent/message` | `DonorAIController.SendMessage` requires `DonorOnly`, resolves `sub` or `NameIdentifier` and calls `IDonorAgentService.ProcessMessageAsync`. [UI](../../LifeLink.Client/src/features/donorAgent/components/DonorAIAssistant.jsx), [Axios service](../../LifeLink.Client/src/features/donorAgent/services/donorAgentService.js), [controller](../../LifeLink.Api/Controllers/DonorAIController.cs) |

### Provider configuration and dependency injection

`OllamaSettings` and `appsettings.json` specify `http://localhost:11434`, `llama3.2:latest` and a 120-second timeout. The ASP.NET Core section is `Ollama`. Common environment overrides include `Ollama__BaseUrl`, `Ollama__Model` and `Ollama__TimeoutSeconds`. These are source defaults. Runtime reachability and effective deployment overrides are unverified. Both client constructors validate the URI scheme, model setting and positive timeout. [OllamaSettings.cs](../../LifeLink.Infrastructure/AI/OllamaSettings.cs), [appsettings.json](../../LifeLink.Api/appsettings.json)

Startup registers `AddHttpClient<IBloodRequestAIService,OllamaAIProvider>()` and `AddHttpClient<IDonorAgentProvider, OllamaDonorAgentProvider>()` and scopes `IDonorAgentService` to `DonorAgentService` and `IDonorAgentToolService` to `DonorAgentToolService`. `OllamaAIProvider` owns extraction HTTP calls and response normalization. `OllamaDonorAgentProvider` handles the transport and decision parsing. `DonorAgentService` owns execution order. `DonorAgentToolService` calls application services for allowed reads. [Startup registrations](../../LifeLink.Api/Program.cs#L376)

### Requester draft path

1. The browser trims the description and sends it to the cookie-authenticated API. `ExtractBloodRequestRequest.Description` requires 10–2,000 characters. MVC enforces the DTO annotations.
2. `OllamaAIProvider.ExtractBloodRequestAsync` gets the current UTC date for `BuildSystemPrompt`. The system prompt defines blood group, units, hospital, address, city, urgency and date. It asks for `null` for missing data and forbids independent urgency assessment.
3. The provider sends a system message and a user description to `POST /api/chat`, with `stream = false` and `format = "json"`. It reads `message.content` and deserializes `ExtractBloodRequestResponse`.
4. `NormalizeResponse` trims text, normalizes some blood-group spellings and recognized urgency strings, and drops nonpositive units. `PopulateMissingFields` builds the list the user should complete. `RequiresConfirmation` is set to true. JSON and field normalization provide a draft contract. The normal request service is still responsible for submission rules.
5. React uses `cityName` to look up an existing catalog option, prefills relevant non-null values, and displays extraction feedback including the extracted date when present. The normal create payload does not include that date. The draft does not populate geography coordinates or submit the request. The requester can edit the form and submit through `createBloodRequest`. [Provider](../../LifeLink.Infrastructure/AI/OllamaAIProvider.cs#L56), [input DTO](../../LifeLink.Application/DTOs/AI/ExtractBloodRequestRequest.cs), [output DTO](../../LifeLink.Application/DTOs/AI/ExtractBloodRequestResponse.cs), [form submission](../../LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx#L168), [Geospatial guide](01-GEOSPATIAL-LEARNING-GUIDE.md)

### Donor assistant decisions and tool contract

This is the actual request object from `OllamaDonorAgentProvider.GetDecisionAsync`.

```csharp
var ollamaRequest = new
{
    model = _settings.Model,
    messages = ollamaMessages,
    stream = false,
    format = "json",
    options = new
    {
        temperature = 0.0
    }
};
```

`ollamaMessages` is the current request’s list of role/content pairs. The provider posts it to `/api/chat`, reads `message.content`, and deserializes the inner JSON to `DonorAgentDecision`. `ValidateDecision` normalizes Type and checks that a `tool_call` has a tool name or a `final` has a nonempty answer. A valid example content object is `{"type":"tool_call","toolName":"GetMyPendingInvitations"}`. A final object has `type` and `answer`. The request serializes no native `tools` array or argument schemas, and the response parser consumes no native `tool_calls` field. The application defines tools in `GetSystemPrompt` and enforces the dispatch with C# code. There is no model-supplied donor ID or arbitrary tool-arguments object. [Provider](../../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs#L57), [decision DTO](../../LifeLink.Application/DTOs/DonorAgent/DonorAgentDecision.cs), [system prompt](../../LifeLink.Application/Services/DonorAgentService.cs#L358)

| Allowed name | What `DonorAgentToolService` returns |
| --- | --- |
| `GetMyInvitations` | Scoped invitations projected into selected request and workflow fields |
| `GetMyPendingInvitations` | Scoped invitations filtered to Pending |
| `GetMyResponses` | Responses made by the signed-in donor |
| `GetMyAvailability` | Availability, verification, and cooldown data computed from donor profile and policy |
| `GetMyActiveCommitments` | Accepted invitations and accepted responses in separate collections. The helper filters those statuses and should not be described as the authoritative cross-workflow conflict query |
| `GetWorkflowConsequences` | Structured descriptions of supported workflow states and rules from C# |

The dispatcher calls `IDonorInvitationService`, `IRequestResponseService` and `IDonorService`, or returns rule data in code. It checks a positive user ID and dispatches only supported names. Its projections pass workflow data such as hospital fields, statuses and timestamps to the configured model endpoint. [Tool dispatcher](../../LifeLink.Application/Services/DonorAgentToolService.cs#L29)

## 9. Complete donor AI execution flow

1. React displays a client-side transcript. On submission it trims the message, adds a user entry, and calls `donorAgentService.sendMessage`. The JSON request contains only `message`. The length contract is 2–1,500 characters.
2. The shared Axios client submits the cookie-authenticated request. `DonorAIController.SendMessage` requires donor authorization and passes the authenticated user ID and the request cancellation token to the application service.
3. `DonorAgentService.ProcessMessageAsync` creates a new system/user message list and an empty `toolsUsed` list. `GetRequiredTools` uses recognized phrases to identify mandatory reads. `RequiresPersonalDataLookup` can flag messages that should not receive a final answer before retrieval.
4. Each iteration calls `OllamaDonorAgentProvider.GetDecisionAsync`. The runtime performs inference and returns model content. The provider parses and validates the decision. One HTTP request can take up to the configured client timeout. The loop can make up to five requests, so this is not a 120-second whole-turn guarantee.
5. For a permitted tool selection, `ExecuteToolAsync` appends the decision as an assistant message, calls `ExecuteReadOnlyToolAsync` with server-derived identity, records the tool name, and appends the serialized result using role `tool`. The next request includes the added messages.
6. If the model sends a final answer while a recognized required tool is missing, the service executes the next missing tool and requests another decision. If personal lookup is required and nothing has been used, it reprompts. If the model repeats a previously completed tool, the service reprompts without rerunning it.
7. A valid final decision becomes `DonorAgentMessageResponse` with `Success`, `Message` and `ToolsUsed`. A turn that spends its iteration budget returns `Success = false` with a request to ask a narrower question. The controller returns the result to React. The panel renders message text and tracks its own state.
8. A new submission creates a new server-side message list. The displayed React transcript and the tool conversation within a single turn are separate lifetimes. No previous UI turns are sent back in this flow and no AI message writer was identified for the mapped `AiinteractionLog` entity.

[Assistant orchestrator](../../LifeLink.Application/Services/DonorAgentService.cs#L37), [request DTO](../../LifeLink.Application/DTOs/DonorAgent/DonorAgentMessageRequest.cs), [response DTO](../../LifeLink.Application/DTOs/DonorAgent/DonorAgentMessageResponse.cs), [AI interaction log entity mapping](../../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs#L33)

```mermaid
sequenceDiagram
    actor D as Donor
    participant UI as DonorAIAssistant
    participant API as DonorAIController
    participant S as DonorAgentService
    participant O as Ollama via typed provider
    participant T as DonorAgentToolService
    D->>UI: Submit a message
    UI->>API: POST donor agent message with session cookie
    API->>S: Pass message and authenticated donor user ID
    loop Up to five decision iterations
        S->>O: POST chat with current request messages
        O-->>S: Parsed JSON decision through provider
        alt Allowed selected or required tool
            S->>T: Execute read with authenticated donor ID
            T-->>S: Projected application result
        else Final and retrieval requirements satisfied
            S-->>API: Message and tools used
        else Repeated tool or early unsupported answer
            S->>S: Append corrective instruction
        end
    end
    Note over S,API: Exhaustion returns a bounded fallback
    API-->>UI: Response or mapped HTTP error
    UI-->>D: Display answer or error feedback
```

| Outcome | What the code does |
| --- | --- |
| Unknown tool name or unsupported decision | The provider rejects malformed inner JSON or incomplete decisions. The service rejects non-allowlisted names. `DonorAIController` maps handled `InvalidOperationException` to 502. A successful HTTP response from Ollama alone does not establish a valid decision |
| Connection failure or non-success Ollama status | `HttpRequestException` goes to 503 in the controllers. The React flows display error feedback. Neither switches automatically to the FAQ or another provider |
| Upstream timeout | `OperationCanceledException` with the request token still active goes to 504. If the request itself was canceled, that timeout mapping does not apply |
| Early final or duplicate call | Corrective messages and required-tool checks consume iterations. Repeated tools do not re-execute within a turn |
| Turn budget exhausted | A normal response with `Success = false` and a narrower-question prompt, distinct from a 502/503/504 dependency response |
| Empty data or missing donor profile | Tool results represent the empty collection or missing profile and the prompt asks the model to explain unavailable information. There is no guarantee of faithful phrasing |

## 10. Security, limitations, and trade-offs

- **Authority.** Role policies and server-derived identity constrain reads. Tool names are validated and the dispatcher exposes read-only operations. The UI and normal write endpoints control confirmation and workflow changes. A valid-looking answer cannot change database state.
- **Prompt injection and hallucinations.** System instructions label tool data, forbid invention and specify scope. Required-tool logic and allowlisting improve the boundary. Neither a successful lookup nor temperature zero guarantees that the final prose reflects the result. The current matcher is phrase-based. Source assertions that prove assistant grounding were not identified.
- **Privacy.** The runtime can receive requester prose and authorized donor workflow fields. A local default URL and narrow projections reduce some exposure. Actual retention, TLS for remote inference, and production access policies were not independently verified. The requester form logs extraction data and updated form state to the browser console, which is a concrete privacy gap.
- **Validation and logging.** Controller DTOs limit input lengths, provider code checks expected decisions, and per-endpoint catches map common failures. Exception paths outside those catches can still fail differently. The app logs provider errors and timeouts. Avoid sending unnecessary personal data to logs or prompts.
- **Availability and cost.** AI routes inherit the API’s global fixed-window limiter. There is no dedicated AI rate policy or whole-turn token/time budget in the inspected path. Per-decision timeouts, repeated inference and growing message context can increase latency. Large tool results can also consume context.
- **Medical boundaries.** The model can describe application states and produce a draft. It cannot establish donor fitness or clinical urgency. Clinical judgments require the appropriate professionals and validated processes.

## 11. Alternatives and future improvements

| Approach | When it makes sense | Trade-off |
| --- | --- | --- |
| Ollama with a local model | Local experimentation or control over runtime placement | Own model loading, hardware, upgrades and service health |
| OpenAI API, Azure OpenAI, or another hosted inference service | Managed model operation and predictable integration contracts are important | Review quota, cost, deployment region, model data handling and provider differences |
| Rule-based assistant | Narrow, stable questions need predictable responses | Add and maintain phrases explicitly. LifeLink’s FAQ already uses this pattern |
| RAG | Answers must refer to changing approved documents | Requires retrieval, provenance, prompt budget and authorization before retrieval |
| Vector database | Similarity search over embeddings is a retrieval requirement | Adds storage and indexing operations. It is optional for retrieval and does not enforce correct answers |
| Agent framework | Many tools or complex orchestration make framework conventions useful | Additional runtime behavior, observability and permission design to maintain |

**Implemented** is local-configurable Ollama extraction and bounded, authenticated, read-only data retrieval. **Future work** could add versioned synthetic evaluation for extraction completeness and answer grounding, a total time/context budget, stricter schema validation, provider-specific integration tests, and browser-log redaction. RAG, document ingestion, embedding/vector search, persisted conversation history, background autonomy, and multi-agent coordination were not found. Calling an application read tool to retrieve a fresh record does not by itself establish a document RAG pipeline. [Existing implementation audit](../26_IMPLEMENTED_VS_NOT_IMPLEMENTED.md), [Testing guide](03-XUNIT-MOQ-TESTING-LEARNING-GUIDE.md)

## 12. Interview preparation

### Beginner

1. **What is AI?** AI describes systems designed to carry out tasks associated with human intelligence. LifeLink combines ordinary deterministic software with model-assisted extraction and language generation.
2. **How is machine learning related to AI?** Machine learning is an approach to AI that fits patterns from data. A manually maintained keyword FAQ is a separate approach that can still serve as an assistant.
3. **What is deep learning?** It uses multilayer neural networks to learn representations. A transformer LLM uses those layers to interpret token context and generate a continuation.
4. **What is generative AI?** It produces content such as text from input. A generated JSON draft is useful only after the application understands and validates its fields.
5. **What is an LLM?** A large language model maps token context to likely next tokens. It can summarize, extract, or phrase responses using the same basic generation process.
6. **What is a token?** A unit used by the tokenizer, often a word piece. Character limits on API input do not map one-to-one to token consumption.
7. **What is a context window?** The token capacity for input and generation during inference. System instructions, user text, and tool outputs all compete for that space.
8. **What is a model weight?** A learned numeric parameter that shapes model transformations. Weights remain fixed during normal inference.
9. **What is inference?** Running a trained model to compute output for a new input. LifeLink inference occurs inside the configured Ollama runtime.
10. **How is inference different from training?** Training adjusts model parameters. Inference supplies inputs to existing parameters, so adding tool context is temporary rather than learning.
11. **What is temperature?** A sampling control. Lower temperature generally favors higher-probability tokens, but correctness depends on evidence and application validation.
12. **What is Ollama?** A runtime and API used to load and serve model artifacts. It is the program hosting the model, while Llama 3.2 is the configured model family.
13. **What is a model tag?** A name for a model artifact or alias. Mutable tags such as latest need additional provenance for reproducible evaluations.
14. **What is a system prompt?** An application message that sets task, instructions and boundaries. The prompt is one control. Normal authorization code establishes actual permissions.
15. **What is user context?** Information supplied with the user’s question or fetched for that request. LifeLink tool results provide context about authenticated donor workflow records.
16. **What is hallucination?** Generated content unsupported by the available facts. Plausible prose about an invented invitation is still untrustworthy.
17. **What is an embedding?** A vector representation used for tasks such as semantic similarity. A chat response and an embedding are different outputs.
18. **What is tool calling?** A model proposes a named action, and application code decides whether to run its implementation. Results can be sent back for a grounded answer.
19. **What is an AI agent in this context?** A system that chooses an allowed next step from observations and can iterate. The model is one component of the orchestration system.
20. **Why isn’t an LLM just a rule-based chatbot?** It generates text from learned behavior and can handle varied phrasing. A rule-based chatbot executes explicit conditions with more predictable responses.

### Intermediate

1. **How would a browser call Ollama through ASP.NET Core?** The browser submits a task to the application API. The API authenticates, builds controlled provider messages, invokes a typed HTTP client, and validates the returned data.
2. **How is structured output useful?** A typed contract lets code separate actionable fields from prose. It also makes missing fields and unsupported values easier to detect.
3. **Does JSON mode enforce your business schema?** JSON syntax and domain validity are separate. Deserialize into a DTO and independently enforce required values, enums, ownership and lifecycle rules.
4. **Why keep the API key or provider URL out of client-controlled input?** The backend must determine which system receives workflow data. Letting the client choose the endpoint could route private information outside its approved environment.
5. **Why keep a backend abstraction for Ollama?** It isolates the transport protocol and configuration. Tests can introduce a fake provider and exercise orchestration with deterministic decisions.
6. **What does a tool schema contain?** A name, purpose, expected argument fields and constraints. It describes the interface to the model, while backend code still validates and authorizes arguments.
7. **How does the model get a tool result?** The application serializes the authorized result into a subsequent model request. The message identifies its relationship to the action so the model can use it as evidence.
8. **Who executes the database lookup?** A backend service with a supported tool implementation and a server-verified identity. The model supplies a decision, without access to a connection string or data-access code.
9. **What is prompt injection?** Untrusted content can resemble an instruction and influence generation. Keep content distinct from policy and validate all behavior that matters outside the model.
10. **How would you test prompt-injection resistance safely?** Use synthetic descriptions containing benign conflicting directives. Assert that the backend never grants an unregistered tool or loses account scope, then separately assess response quality.
11. **What is request-scoped state?** Data retained during one HTTP turn. Tool decisions and results can influence later iterations of that turn without persisting a conversation.
12. **What is longer-term memory?** Data stored for retrieval in later turns or sessions. Adding it requires user scoping, retention semantics, and controls over future context assembly.
13. **Why set a timeout and pass a cancellation token?** The timeout bounds a stalled provider call. The token carries caller cancellation through the dependency chain, which avoids continuing unneeded work where dependencies honor it.
14. **Where should rate limiting live?** Enforce general API load near the request boundary and consider AI-specific budgets if inference is costly. User, IP, concurrency, and token controls solve different problems.
15. **When would you choose local inference?** When runtime placement and configuration control matter and the host can handle model resources. Measure model load time, throughput and operating cost for the deployment.
16. **What does non-streaming change?** The user gets one result after inference completes. It simplifies parsing a decision but delays visible feedback compared with streaming tokens.
17. **Why separate parsing and authorization?** Parsing decides whether the response is structurally valid. Authorization decides whether that execution may happen for the authenticated user.
18. **What is grounding?** Supplying authoritative evidence and constraining an answer to it. You still need evaluation or verification to detect unsupported assertions.
19. **What is RAG?** Retrieval-augmented generation retrieves relevant material, often documents, and adds it to the prompt. Tool calling is a mechanism. A particular tool may or may not implement a retrieval pipeline.
20. **How do you design a useful fallback?** Preserve the user’s primary workflow. An extraction failure should leave manual entry usable, while an unfinished assistant turn can ask for a narrower question.

### Advanced

1. **How do you reduce hallucinations without overclaiming?** Separate authoritative data from free-text output, require retrieval for record questions, use compact structured data and test factual agreement. Keep the server in charge of decisions with external effects.
2. **What do model and tool trust boundaries protect?** Role authorization protects access to a feature, data scoping protects records, and allowlisting protects tool capability. A system prompt alone does not enforce any of those permissions.
3. **Why can temperature zero still vary?** Model tags, inference settings, prompt templates, load environment and runtime changes can alter output. Pin the evaluated artifact and versions and measure behavior.
4. **How do you distinguish timeouts from cancellation?** Observe the caller token and the upstream exception. A provider timeout while the request is active is different from the client abandoning the request.
5. **How would you implement a whole-turn time budget?** Create a budget across all orchestration steps and propagate the remaining deadline. Measure time spent in each provider call and backend tool instead of multiplying per-call timeouts blindly.
6. **How do repeated tool calls affect cost?** They add inference rounds and may duplicate side effects in write-capable systems. Deduplication and idempotency address different aspects of that risk.
7. **What is application-managed versus provider-native tool calling?** Application-managed calling parses its own decision protocol. Native calling uses the provider’s tool definitions and response fields. Both require application-side execution checks.
8. **How should an assistant handle malformed model JSON?** Treat parsing failure as a controlled result and log useful sanitized diagnostics. Bounded retries or schema-constrained generation can be evaluated separately.
9. **How do you protect against tool result overexposure?** Build an explicit field projection and use caller identity from trusted authentication. Also govern outbound retention and service placement because the model receives the projection.
10. **How would you evaluate extraction quality?** Create synthetic descriptions with expected structured fields, deliberately missing data and ambiguous language. Measure per-field correctness, abstention, invalid JSON and user-edit rate separately.
11. **How would you evaluate donor answer quality?** Compare answers with seeded donor-specific tool results and track omissions, unsupported claims, scope violations and handling of empty data. Make each observation reproducible with the model configuration.
12. **Why test assistant behavior with both fake and real providers?** A fake deterministically covers fail/stop branches and authorization interactions. A real model fixture validates provider behavior, prompt adherence and latency that a fake cannot model.
13. **How would you keep context size predictable?** Project only relevant fields, limit result sizes and run each turn under an explicit token budget. Test how the system behaves when a result is truncated.
14. **Should an agent be allowed to confirm a donation by tool?** That changes the authorization and audit problem. Require explicit user intent, server policy checks and the existing transactional workflow, with a confirmation interaction appropriate to the consequence.
15. **How would you change providers safely?** Keep the application’s decision and tool contracts stable. Test provider-specific message roles, limits and schema behavior, and evaluate results on the same synthetic cases.
16. **Why is vector retrieval not an authorization layer?** Similarity ranking selects likely relevant items. Apply ownership and access control before passing data into prompts, regardless of where the vector index resides.
17. **How do you separate tool failure and factual absence?** Use a result that distinguishes empty data from unavailable data. The assistant should report the appropriate state and never treat provider failure as evidence of zero records.
18. **What observability helps an inference service?** Instrument elapsed time, status categories, model tag, rounds and tool result sizes. Avoid raw sensitive prompt data and validate that metrics cover failing paths.
19. **How would you deploy Ollama separately from the API?** Use an approved reachable endpoint with transport and access controls, readiness checks and independent capacity planning. Revalidate runtime configuration before declaring AI available.
20. **What trade-off comes with deterministic keyword routing plus LLM decisions?** Mandatory reads improve grounding for known intents. Phrase heuristics can miss paraphrases, and additional forced calls may increase latency, so measure both effects.

### LifeLink scenarios

1. **Which model does LifeLink configure?** The source defaults to Ollama serving llama3.2:latest at localhost port 11434 with a 120-second client timeout. Deployment settings can change those values.
2. **How does the requester draft submit a request?** Extraction fills editable fields and identifies missing values. The person subsequently uses the regular create API. Extraction itself performs no write.
3. **Does the draft set hospital coordinates?** No. It drafts fields such as hospital name/address. Location capture and persisted geography are a separate form and repository path.
4. **Does React send previous assistant messages?** No. The browser retains the visible transcript and sends only the current message. The server builds a new context for each submission.
5. **What does a tool decision look like?** The inner message content holds a JSON object with type and toolName or answer. OllamaDonorAgentProvider parses it as DonorAgentDecision.
6. **Does the donor path send native tool schemas?** No. Tool definitions are described in the system prompt and enforced in C#. The adapter sends only chat messages and generation settings.
7. **How is the requesting donor identified?** DonorOnly is applied at the controller and the ID comes from sub or NameIdentifier. The model’s decision supplies no donor user ID.
8. **Which read shows cooldown data?** GetMyAvailability retrieves the scoped donor profile and computes next eligibility information with DonorCooldownPolicy. It does not update availability.
9. **What if the model invents a tool name?** The application allowlist rejects it, so there is no dispatch. The handled InvalidOperationException is mapped to a 502.
10. **What if the model answers before looking up recognized invitation data?** GetRequiredTools can force the missing read and obtain another decision. The service only returns that final branch once required reads are satisfied.
11. **What if the model requests the same tool twice?** The service retains toolsUsed, appends an instruction to use the previous result, and continues without executing the duplicate.
12. **How many decisions can it request?** The orchestration loop caps at five iterations. Corrections consume iterations and hitting the cap returns a normal response with Success false.
13. **What does the user see if Ollama is down?** A handled provider HTTP failure maps to 503 and the UI surfaces error feedback. The rule-based FAQ is independent rather than an automatic routing fallback.
14. **Does GetMyActiveCommitments perform acceptance authorization?** No. It presents accepted invitations and responses from scoped service reads. Normal transactional workflows enforce commitment conflicts and state-changing rules.
15. **Is LifeLink a RAG or autonomous agent project?** The implemented assistant performs bounded read-only tool orchestration per user turn. The inspected source had no document retrieval pipeline, vector search, persisted memory, autonomous writes or multi-agent coordination.

### Two-minute interview explanation

LifeLink uses AI in two separate flows. The requester’s description goes to a role-restricted ASP.NET Core endpoint and a typed Ollama adapter. The adapter sends a system prompt describing the allowed fields and current date, parses a JSON draft, normalizes fields and marks missing values. React applies the suggestions to an editable form. The existing create API still validates and persists the confirmed request.

The donor flow needs current application data, so I implemented an application-managed decision loop. The donor sends a message and the JWT-authenticated API resolves the donor’s identity. The model returns either a JSON tool request or a final answer. C# checks the allowed name and dispatches one of six read-only tools under that identity. It appends the result and asks for the next decision, with mandatory lookups for recognized intents and a five-iteration cap. Provider failures and timeouts map to API errors. The runtime and model are configurable, and I would verify model availability and grounding before making production claims.

### One-sentence architecture explanation

The model selects a read or drafts the answer, while the ASP.NET Core application owns permissions, identity, tool execution, and loop termination.

### Claims to avoid

- “Ollama executes SQL or writes donor records.”
- “LifeLink uses native Ollama tool schemas, persistent AI memory, or a multi-agent platform.”
- “Availability data establishes whether an individual can safely donate.”
- “Temperature zero guarantees accuracy, or local inference proves every deployment keeps data on a user’s device.”

## Glossary

- **LLM** — Large language model.
- **Inference** — Running trained parameters on input to produce output.
- **Context** — Message data available to inference within a turn.
- **Tool** — An operation implemented and authorized by the application.
- **Orchestrator** — Code that manages model calls, tool execution, state and termination.
- **Grounding** — Supplying authoritative evidence to support an answer.
- **RAG** — Retrieval-augmented generation, which supplies retrieved material to a generation step.
- **Abstention** — Returning uncertainty or unavailable data instead of guessing.

## Revision checklist

- [ ] Explain what Ollama runs, which model is configured, and who invokes the HTTP API.
- [ ] Trace request extraction separately from request submission.
- [ ] Draw one round of the donor decision loop including tool output.
- [ ] Identify where role, identity, allowed names and loop budget are enforced.
- [ ] Explain the difference between a UI transcript, per-turn context and persisted memory.
- [ ] Describe how to test invalid output, a scoped lookup, an exhausted loop and provider downtime.
