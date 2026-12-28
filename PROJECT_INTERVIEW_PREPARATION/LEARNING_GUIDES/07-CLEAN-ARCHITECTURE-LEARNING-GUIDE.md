# Understanding Clean Architecture in .NET — LifeLink’s Boundaries and Workflows

**Reading path.** First learn why dependency direction matters, then follow a blood request from React to SQL Server and a separate admin read from HTTP to a projection. Application examples refer to LifeLink’s source inherited from `develop` at `09c5fd5`.

## 1. Why architecture matters

A codebase has architecture whenever decisions about responsibility and coupling make a change easier or harder. In LifeLink, the rule “only the owner may cancel a blood request” should remain true if React changes its layout or EF Core changes its mapping. Placing that decision in a component or duplicating it in every controller gives one rule several inconsistent implementations.

**Separation of concerns** means separating business meaning, workflow orchestration, transport and storage. **Coupling** describes what a component must know about another. **Cohesion** describes how closely a component’s responsibilities fit together. A good boundary gives related code a clear home and makes the important dependencies explicit. A four-folder layout alone says little about how well the boundaries work.

| Concept | Example |
| --- | --- |
| Policy | A cancelled request cannot become a fulfilled request through a generic status update |
| Mechanism | EF Core translates a query and writes SQL Server rows |
| Invariant | An accepted response is a commitment. Confirmed donation records determine fulfillment |
| Contract | Application defines `IBloodRequestRepository` and the data its use case expects |
| Boundary | The controller maps an authenticated HTTP request to an application command |
| Composition | Startup chooses the real repository, email and notification implementations |

## 2. The dependency rule

The dependency rule is about what source code can reference. Core business policy should depend on other core concepts or contracts it owns. Outer components can know about the core. Infrastructure can implement an interface owned by Application. An application service calls the resulting object at runtime, but it compiles against the interface rather than the infrastructure implementation.

**Dependency inversion** is the design rule. **Dependency injection** is a technique for giving a component its collaborators. **Inversion of control** is the broader idea that framework or assembly code controls when and how components are created and invoked. A DI container can wire poorly chosen abstractions too. Evaluate the boundary by the effect of a change, not by the number of interfaces.

```mermaid
flowchart LR
    React["React client"] -->|HTTP contract| API["API and composition root"]
    API -->|Project reference| App["Application use cases and interfaces"]
    API -->|Wires concrete types| Infra["Infrastructure adapters"]
    Infra -->|Implements Application interfaces| App
    Infra -->|Maps domain types| Domain["Domain entities and rules"]
    App -->|Project reference| Domain
    Infra --> SQL["SQL Server and external providers"]
```

In LifeLink the API host has direct project references to Application and Infrastructure. Application has a direct Domain reference. Infrastructure references Application and Domain. The Domain project has no inward project dependency. React uses HTTP and SignalR instead of referencing a .NET assembly. The diagram separates a browser protocol boundary from project references. [Solution](../../LifeLink.slnx), [API project](../../LifeLink.Api/LifeLink.Api.csproj), [Application project](../../LifeLink.Application/LifeLink.Application.csproj), [Infrastructure project](../../LifeLink.Infrastructure/LifeLink.Infrastructure.csproj), [Domain project](../../LifeLink.Domain/LifeLink.Domain.csproj)

## 3. Layers, ports and adapters

| Layer | Main question | LifeLink examples |
| --- | --- | --- |
| Domain | What behavior is valid for this business concept? | `BloodRequest` state transitions, `Donation` and `RequestResponse` rules, `BloodGroupCompatibility` |
| Application | What steps implement the user’s goal? | `BloodRequestService` workflow validation, `DonationService` confirmation, `DonorAgentService` bounded orchestration |
| Infrastructure | How is a required capability performed? | `LifeLinkDbContext`, repositories, entity mappers, MailKit and Ollama adapters |
| API / presentation | How does an outside caller invoke the use case? | MVC actions, claims and status codes, Hangfire jobs, SignalR hub and host configuration |
| React client | How does a person initiate the action and see its result? | Request forms, dashboard feature components, Axios services and notification state |

A **port** describes a capability across a boundary, for example `IUnitOfWork` or `IBloodRequestNotificationScheduler`. An **adapter** connects the port to a mechanism, such as EF transactions or Hangfire. A repository provides data operations shaped for its consumers. It can expose an application-specific page contract instead of handing the application an `IQueryable` tied to a provider. A unit of work expresses which related data changes must be committed together. Not every operation requires an explicit unit-of-work transaction. [Clean Architecture guidance](https://learn.microsoft.com/dotnet/standard/modern-web-apps-azure-architecture/common-web-application-architectures)

## 4. SOLID in practice

- **Single responsibility.** Separate change drivers, such as HTTP contract, request lifecycle rules and schema mapping. One Application service can still orchestrate a multi-step use case.
- **Open/closed.** Add a transport adapter behind a stable capability when the requirements fit the contract. A new Ollama provider API should not automatically rewrite donor workflow decisions.
- **Liskov substitution.** A replacement repository or fake must honor the observable contract, including absence, cancellation and ordering. A mock that omits important behavior can give false confidence.
- **Interface segregation.** Give callers the capabilities they need. LifeLink separates notification dispatch from notification reads and state updates.
- **Dependency inversion.** The authorization of an invitation and the fact it needs a notification live in use-case code. SQL inserts and SignalR sends are delegated through contracts.

A useful analogy is an electrical outlet. The appliance expects a known connection and behavior. The power source can change behind the outlet. If the appliance depends on a particular generator’s internal controls, the abstraction no longer protects it. In software the same issue occurs if a provider’s exception contract, transaction semantics or lazy query leaks across an interface.

## 5. Entities, DTOs, commands and mapping

A **domain entity** has identity and business behavior. An **EF entity** is a persistence representation EF maps to storage. A **DTO** carries data for a boundary. A **command** expresses the caller’s requested action, while a **query** reads a projection. A **value object** can represent a concept by its values rather than identity. Recognizing that concept is useful even when a particular project uses simple enums or scalars instead.

LifeLink has both `LifeLink.Domain.Entities.BloodRequest` and `LifeLink.Infrastructure.Data.Entities.BloodRequest`. The former uses domain enums and state behavior. The latter maps status/urgency as stored strings and includes the spatial property. `BloodRequestMapper.ToEntity` and `ToDomain` convert representations. `BloodRequestRepository.AddAsync` separately creates the NTS location. API input `CreateBloodRequestRequest` becomes `CreateBloodRequestCommand` with the authenticated requester ID supplied by the server. Results use `BloodRequestResult`. The separate shapes prevent a client from assigning actor identity or EF state. [Domain entity](../../LifeLink.Domain/Entities/BloodRequest.cs), [EF entity](../../LifeLink.Infrastructure/Data/Entities/BloodRequest.cs), [mapper](../../LifeLink.Infrastructure/Mapping/BloodRequestMapper.cs), [command](../../LifeLink.Application/DTOs/BloodRequests/CreateBloodRequestCommand.cs)

A generic teaching example has an outer action call an Application port for a use case.

```csharp
public interface IRequestReader
{
    Task<RequestSummary?> FindForRequesterAsync(
        int requestId, int requesterId, CancellationToken cancellationToken);
}

public sealed record RequestSummary(int Id, string Status);

public sealed class ReadOwnRequest(IRequestReader reader)
{
    public Task<RequestSummary?> ExecuteAsync(
        int requestId, int authenticatedRequesterId, CancellationToken cancellationToken)
        => reader.FindForRequesterAsync(
            requestId, authenticatedRequesterId, cancellationToken);
}
```

The use case names the required read and carries an actor supplied by the authenticated boundary. Infrastructure can implement that read with an owner-scoped query. A test can replace `IRequestReader` without starting SQL Server. This example illustrates a seam. LifeLink’s actual `GetBloodRequestByIdAsync` includes role- and state-dependent behavior within `BloodRequestService`.

## 6. Composition root and lifetimes

The composition root is where the executable chooses implementations. In LifeLink `LifeLink.Api/Program.cs` builds middleware, selects the SQL Server provider and registers services before mapping controllers and hubs.

```csharp
builder.Services.AddScoped<IBloodRequestRepository, BloodRequestRepository>();
builder.Services.AddScoped<IRequestResponseRepository, RequestResponseRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
```

These are source registrations. `AddDbContext<LifeLinkDbContext>` defaults to scoped lifetime. Repositories resolved within the same request or job scope can use the same context and transaction. This is not permission to run parallel operations on one context. `AddHttpClient<IBloodRequestAIService,OllamaAIProvider>()` selects the typed HTTP adapter. `INotificationService` is bound to the API implementation `SignalRNotificationService`. The similarly named Application class is not the active binding. `IBloodRequestNotificationScheduler` is bound to the API-side Hangfire scheduler. Mechanism placement is pragmatic: hosting-specific adapters live near their host rather than all appearing in Infrastructure. [Data and Hangfire setup](../../LifeLink.Api/Program.cs#L189), [repository wiring](../../LifeLink.Api/Program.cs#L343), [service wiring](../../LifeLink.Api/Program.cs#L361)

## 7. Trace one write through LifeLink

1. `CreateBloodRequestPage.handleSubmit` builds a payload from form state and calls `bloodRequestService.createBloodRequest`. Axios posts to `/api/blood-requests` with the browser’s eligible auth cookie.
2. `BloodRequestsController.CreateBloodRequest` requires `RequesterOnly`, reads the caller ID from claims, and constructs `CreateBloodRequestCommand`. HTTP/identity decisions stay at this boundary. It calls `IBloodRequestService.CreateBloodRequestAsync`.
3. `BloodRequestService.CreateBloodRequestAsync` checks that the requester is active and validates city, group, hospital details, coordinates, units and urgency, then creates the domain request as Open with a UTC expiry. It invokes `IBloodRequestRepository.AddAsync`.
4. `BloodRequestRepository.AddAsync` maps to the EF entity, builds the geography point if coordinates are present, adds it to the context and calls `SaveChangesAsync`. The generated key is copied back to the domain object.
5. If coordinates are present, the service asks `IBloodRequestNotificationScheduler.EnqueueDonorNotification` to hand off outreach. The Hangfire adapter records a call with the request ID. The request has already been saved. The service logs enqueue errors and continues returning its normal result if result mapping succeeds.
6. `MapToResultAsync` reads confirmed donation count to prepare progress and returns a DTO. The controller returns `201 Created` through `CreatedAtAction`, and React uses the response for its creation feedback. The worker later reloads the request and invokes notification and email adapters. The HTTP command and asynchronous fan-out are separate execution lifetimes.

[React form](../../LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx#L168), [Axios service](../../LifeLink.Client/src/features/bloodRequests/services/bloodRequestService.js), [create action](../../LifeLink.Api/Controllers/BloodRequestsController.cs#L36), [use case](../../LifeLink.Application/Services/BloodRequestService.cs#L52), [persistence](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L21), [Hangfire adapter](../../LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs), [Hangfire guide](04-HANGFIRE-BACKGROUND-JOBS-LEARNING-GUIDE.md)

```mermaid
sequenceDiagram
    actor U as Requester
    participant P as React form and API service
    participant C as BloodRequestsController
    participant A as BloodRequestService
    participant R as BloodRequestRepository
    participant D as SQL Server
    participant H as Hangfire scheduler adapter
    U->>P: Submit request
    P->>C: POST blood requests
    C->>A: Command with authenticated requester ID
    A->>R: Save validated domain request
    R->>D: Map to entity and save
    D-->>R: Generated request ID
    R-->>A: Saved request identity
    opt Coordinates are present
        A->>H: Enqueue outreach after save
    end
    A-->>C: BloodRequestResult
    C-->>P: Created response
```

## 8. Trace a read and an external adapter

**Reviewed donors.** The React `ReviewedDonors` component calls `adminService.getReviewedDonors` to fetch the reviewed-donor endpoint. `ReviewedDonorsController.Get` uses the Admin role requirement, and validates allowed status and paging inputs through request annotations. `ReviewedDonorQueryService.GetReviewedDonorsAsync` forwards the validated query to its repository. `ReviewedDonorRepository.GetReviewedDonorsAsync` composes a raw SQL projection with filters, a total, and paging operations. The response item exposes name, blood group, place and status. This read can bypass rich domain materialization because it does not make a domain state transition. It is a separate read path using the same database. That is not evidence of a two-store CQRS system. [Admin UI](../../LifeLink.Client/src/features/admin/components/ReviewedDonors.jsx), [controller](../../LifeLink.Api/Controllers/ReviewedDonorsController.cs), [query service](../../LifeLink.Application/Services/ReviewedDonorQueryService.cs), [repository](../../LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs), [HTTP tests](../../LifeLink.Tests/Api/ReviewedDonorsTests.cs)

**Donor AI.** `DonorAIController.SendMessage` authenticates and supplies the donor account ID. `DonorAgentService.ProcessMessageAsync` decides when to ask `IDonorAgentProvider` for another model decision and when to run an allowlisted read. `OllamaDonorAgentProvider` is the infrastructure HTTP adapter. `DonorAgentToolService` uses ordinary application services under the caller’s identity. This boundary contains a volatile vendor protocol and keeps authorization, resource scope and loop termination in application code. [Orchestrator](../../LifeLink.Application/Services/DonorAgentService.cs), [provider](../../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs), [AI guide](02-LLM-OLLAMA-AGENT-LEARNING-GUIDE.md)

## 9. Trade-offs, testing and alternatives

| Choice | When it helps | Cost or limitation |
| --- | --- | --- |
| Clean Architecture-inspired monolith | Closely coupled workflows need one transaction and a simple deployment model | Shared scaling/runtime and some extra mapping and interfaces |
| Direct EF application code | Small low-risk CRUD endpoints with little invariant logic | Provider and persistence concerns can become intertwined with business policy |
| Vertical slices | Grouping by feature makes change flow easier to find | Feature boundaries still need explicit dependencies and shared policy decisions |
| Ports and adapters | Multiple transports or replaceable providers are important | Poorly chosen ports can become wrappers for every implementation detail |
| Distributed services | Independent deployment and scaling solve an observed problem | Cross-service coordination, network failures and eventual consistency become first-class concerns |

LifeLink’s Application references Microsoft.Extensions logging, options and memory caching abstractions. Domain classes include business transitions, while several validations and workflows intentionally sit in services and some entity properties remain mutable. The repository’s SQL-backed lock methods encode persistence semantics in port contracts. These are concrete implementation trade-offs, rather than a claim that the entire codebase is framework-free or a complete DDD model. No domain-event bus, transactional outbox, mediator-based pipeline or separately deployed microservices were evidenced in these guides’ inspected paths.

Domain tests can validate state transitions. Application tests can replace repository and scheduler ports. Integration tests must still validate provider semantics, actual auth and wiring. LifeLink’s reviewed-donor fixture exercises HTTP and SQLite using a custom host, while nearby donor service tests mock persistence. Read those results according to the execution boundary. [Testing guide](03-XUNIT-MOQ-TESTING-LEARNING-GUIDE.md), [EF Core guide](08-EF-CORE-LEARNING-GUIDE.md), [SQL transactions guide](09-SQL-SERVER-TRANSACTIONS-CONCURRENCY-LEARNING-GUIDE.md)

## 10. Interview preparation

### Beginner

1. **What is software architecture?** It is the set of structural decisions that determine how code, dependencies and runtime components fit together. You can see it in what must change when a requirement changes.
2. **Why separate policy from mechanism?** Policy represents business expectations, while mechanism executes them with a particular technology. A state-transition rule should survive a change to the database adapter.
3. **What is Clean Architecture?** It organizes code around business policy and keeps source dependencies pointed toward the core. Outer adapters communicate with the core through explicit contracts.
4. **What is a layer?** A layer groups code by responsibility. Domain behavior, application use cases, and HTTP and data adapters have different reasons to change.
5. **What is a dependency?** It is something code needs to compile or operate. A project reference is a compile-time dependency, while a runtime connection to SQL Server is an operational dependency.
6. **What is coupling?** It is the extent to which one part needs to know details of another. An interface can lower coupling if its contract avoids leaking unnecessary implementation details.
7. **What is cohesion?** It describes how closely responsibilities in a component belong together. A request lifecycle class is cohesive when its behavior focuses on allowed request states.
8. **What is the domain?** It is the business problem expressed in code. In LifeLink it includes requests, donors, accepted participation and confirmed donations.
9. **What is an entity?** A business concept with stable identity over time. The status of a request may change while its request ID remains the same.
10. **What is an invariant?** A condition the system is designed to preserve. For example, a confirmed donation and an accepted response represent different states with different implications.
11. **What is a use case?** A workflow that achieves a caller’s goal. It can validate input, apply policy and call external dependencies in a defined order.
12. **What is a port?** A contract for a capability entering or leaving the application. An interface to schedule donor outreach is an outbound port.
13. **What is an adapter?** It connects a port to a mechanism. LifeLink’s Hangfire scheduler adapter turns a request ID into queued work.
14. **What is a DTO?** A data-transfer shape used across a boundary. It can expose only the fields an HTTP client needs.
15. **What is a command?** A request to perform a business action. A command often contains validated or normalized inputs plus a trusted actor identity.
16. **What is a repository?** A contract and implementation for accessing persisted domain data or a projection. Its useful shape comes from what the use case needs.
17. **What is a unit of work?** A way to group related persistence operations around one business outcome. It provides a natural place to commit or roll back.
18. **What is dependency injection?** It supplies collaborators from outside the object rather than making the object build them itself. Constructor parameters make those collaborators explicit.
19. **What is a composition root?** It is the place where an executable selects implementations and assembles the object graph. LifeLink does that in the API’s Program.cs.
20. **Does a monolith preclude Clean Architecture?** A monolith describes deployment shape. A single executable can still organize responsibilities and dependency direction around its business core.

### Intermediate

1. **What is the dependency rule?** Source dependencies point toward policy and contracts. An infrastructure adapter can reference the application interface it implements without the application taking a reference back to Infrastructure.
2. **How can runtime calls point outward?** The application holds an interface whose concrete implementation was injected. Runtime dispatch calls the database adapter while compile-time references stay oriented toward the contract.
3. **How do DI and dependency inversion differ?** DI is a way to provide collaborators. Dependency inversion decides which layer owns the abstraction and which implementation depends on it.
4. **How does ASP.NET Core create a controller?** Routing selects an action and the host resolves dependencies using registered services and the request scope. The controller can receive a use-case interface instead of building the graph.
5. **When should a controller validate input?** MVC can validate transport shape and query ranges. Application code should check business preconditions that must hold regardless of how the use case is invoked.
6. **Where should business rules live?** Entity-local transitions belong with the entity when practical. Rules that require identity, multiple records or external information belong in a use case or domain service suited to those inputs.
7. **How do domain and EF entities differ?** The domain model expresses business meaning. The EF shape concerns persistence columns, relationships and translation. Separate models may need deliberate mapping and tests.
8. **Why keep identity out of client-controlled fields?** The authenticated server boundary knows the caller. Taking an actor ID directly from a request body can break the ownership model.
9. **When useful to project directly to a read DTO?** When a query is primarily a read with an explicit field contract. It can avoid materializing full domain entities and exposing unnecessary data.
10. **What is a scoped lifetime?** A service instance is reused within a request or job scope. This helps cooperating repository adapters share an EF context without making the context application-global.
11. **Why avoid returning IQueryable from a port?** It allows callers to express arbitrary provider-dependent queries, expanding the contract unexpectedly. A specific page or lookup operation makes execution and responsibility more visible.
12. **How does SRP apply to controllers?** A controller should translate transport and authorization outcomes and delegate business orchestration. It need not be a one-line method to have a clear responsibility.
13. **How does interface segregation help notification code?** An inbox reader needs list and read-state methods. A producer only needs dispatch capability, so separate ports make assumptions clearer.
14. **Why is substitutability important for fakes?** A fake must behave meaningfully when data is absent or ordering matters. Otherwise passing tests can hide a contract mismatch in production.
15. **What is coupling through exceptions?** A caller can become dependent on provider-specific error types. Translating errors where useful preserves a stable application-facing meaning.
16. **What is a bounded context?** A boundary within which a domain model and vocabulary apply. Architectural layers inside one project group responsibilities and do not by themselves establish multiple bounded contexts.
17. **What is CQRS?** It separates command and query responsibilities. Distinct DTOs or read paths can reflect this idea without separate databases or event sourcing.
18. **How do application services and background jobs interact?** Application code states that work should be scheduled through a port. A job adapter handles persistence, timing and reactivation outside the original HTTP lifetime.
19. **How do API error codes fit into architecture?** Controllers map known application outcomes to HTTP. Domain objects should not have to create ASP.NET action results to convey state errors.
20. **What is the cost of separation?** Extra DTOs, mapping and configuration can add cognitive overhead. The cost is worthwhile where the boundary prevents volatile or risky details leaking into important rules.

### Advanced

1. **How would you review architecture compliance?** Inspect project references, ownership of interfaces and samples of real workflows. Include runtime DI checks so a theoretically correct graph does not hide missing or wrong bindings.
2. **How do you distinguish event-driven behavior and event sourcing?** Asynchronous notifications consume or emit signals. Event sourcing models the authoritative state as a replayable event stream, which needs explicit storage and reconstruction semantics.
3. **Why place transaction orchestration in Application?** The use case knows which business changes must succeed together. Infrastructure can own the transaction machinery while participating repositories implement provider details.
4. **What happens when a notification is sent after commit?** Failure can leave the state committed without a delivered notification. Cross-boundary consistency needs an explicit outbox, retry or reconciliation design.
5. **Why introduce a transactional outbox?** It records notification intent in the same transaction as the state change. A dispatcher publishes at least once, so idempotency remains a separate requirement.
6. **How can contract design leak SQL semantics?** Ports such as a locked read imply isolation behavior even if they contain no SQL type. That is legitimate when needed, but an alternative adapter must prove equivalent behavior.
7. **How do you migrate a database provider safely?** Check SQL queries, geographic types, isolation, locks and index behavior. Interfaces may contain migration impact but cannot make the provider semantics equivalent.
8. **When should projections cross layers?** A query can own an application-shaped projection where business behavior is absent. It should still declare who authorizes access and which public fields are intended.
9. **How do shared-context repositories affect composition?** Transactions only cover commands that participate in that context or transaction. Scope changes can accidentally create independent DbContexts and undermine atomicity.
10. **Why avoid generic repositories automatically?** Uniform CRUD can hide domain predicates, ownership, order and locking. Use narrow abstractions where operations need specific semantics.
11. **What would justify vertical slices for LifeLink?** If related feature code becomes hard to find across many folders, group by use case while retaining clear core boundaries. Existing project references need not be copied blindly into each slice.
12. **When should you split into services?** Independent ownership, failure requirements or proven scaling needs can justify a split. Migration must address cross-service consistency and operations rather than just moving controllers.
13. **What distinguishes application-level tests and provider tests?** Application tests verify policy and orchestration with controlled interfaces. Provider tests exercise actual translation, relational constraints and transaction behavior.
14. **How can a test verify a dependency rule?** Inspect project references or use an architecture test to permit only approved dependencies. Complement it with reviews for type leakage that references alone cannot reveal.
15. **How do you handle versioned HTTP contracts?** Introduce compatible API models or explicit versions as external contracts evolve. Keep mapping close to the boundary so client compatibility does not dictate internal representation.
16. **Where would idempotency belong in this design?** The use case defines the uniqueness of an operation, while Infrastructure enforces it durably. The API can accept a stable idempotency key without choosing SQL semantics.
17. **Why is a domain event not the same as a live UI event?** A domain event records a business occurrence. A SignalR event is a transport message aimed at live clients and can be transient.
18. **How would you reduce mapping duplication without leaking EF?** Identify identical transformations and share only stable boundary logic. Keep persistence mapping and HTTP projection distinct if they evolve for different reasons.
19. **What changes when a policy spans several aggregates?** A use case may combine reads and controlled writes under a transaction or explicit coordination protocol. An entity alone cannot guarantee a cross-record rule from stale data.
20. **How would you decide whether to create a port?** Use a port when the application needs a meaningful capability boundary and will benefit from isolation or alternative implementations. Avoid adding it solely to satisfy a naming convention.

### LifeLink scenarios

1. **What is LifeLink’s actual project reference graph?** API directly references Application and Infrastructure. Infrastructure references Application and Domain. Application references Domain, and Domain has no direct project dependency.
2. **Which is the active composition root?** LifeLink.Api/Program.cs configures middleware, DI and endpoints. Use the .NET API project from the solution to trace startup.
3. **How is create-request authorization enforced?** RequesterOnly protects the action. The controller extracts the authenticated requester ID and puts it into CreateBloodRequestCommand.
4. **Where does request expiry get assigned?** BloodRequestService constructs the domain request and calculates ExpiresAt from UTC time and application options. The repository persists the result.
5. **Where is the geography point built?** BloodRequestRepository.AddAsync derives Location from the domain’s scalar coordinate pair. Infrastructure handles NTS so the domain request does not carry an NTS geometry.
6. **Why are there two classes named BloodRequest?** One expresses domain state and behavior and the other defines the EF persistence shape. BloodRequestMapper converts fields and enum representations between them.
7. **How is donor outreach scheduled without exposing Hangfire to Application?** BloodRequestService calls IBloodRequestNotificationScheduler. Startup binds it to HangfireBloodRequestNotificationScheduler, which enqueues by request ID.
8. **What happens if scheduling fails after create?** The request has been saved before enqueue. The service logs the failure and can still complete the create response. No outbox closes this window.
9. **Where does reviewed-donor validation happen?** ReviewedDonorsController uses request annotations under ApiController for recognized status and paging ranges. The query service delegates to the repository’s projection.
10. **Why does reviewed donors use a read projection?** It exposes four needed fields and uses a database verification-status column absent from the scaffolded DonorProfile entity. No domain state transition is needed.
11. **How does Application use SignalR?** It calls INotificationService from workflow code. Startup selects the API implementation, which persists the inbox notification before sending to a user group.
12. **How is Ollama kept outside donor orchestration?** DonorAgentService uses IDonorAgentProvider for decisions and application tool services for reads. The concrete OllamaDonorAgentProvider owns the HTTP and JSON protocol.
13. **How is confirmation a cross-layer transaction?** The application chooses operations using IUnitOfWork and repository ports. Infrastructure uses their shared scoped DbContext and real SQL transactions.
14. **Is Application framework-independent in every sense?** It avoids direct references to Infrastructure and EF Core. It uses Microsoft.Extensions logging, options and memory caching abstractions.
15. **Where would you add a new transport for notifications?** If the existing notification port expresses the required behavior, implement an adapter and change composition. If the outbound delivery guarantees change, define those semantics before replacing the adapter.

### Two-minute interview explanation

LifeLink is a Clean Architecture-inspired monolith. Domain expresses request, response and donation behavior. Application defines use cases and the ports they need for repositories, transaction scope and outbound actions. Infrastructure implements EF Core, SQL Server and external provider adapters. The ASP.NET Core API is the transport and composition root, and the React client uses HTTP and SignalR.

For request creation the controller converts claims and input into a command, the application validates and constructs the domain request, and the repository maps it to an EF row and saves it. The application then schedules outreach through a port bound to Hangfire. For reviewed donors an authorized read projects just the required fields, while for donation confirmation the application groups state changes behind IUnitOfWork. These boundaries help test core workflows and identify precisely where persistence, external calls and runtime guarantees differ.

## Glossary

- **Composition root** — Executable location that assembles the object graph.
- **Contract** — Expected behavior and shape of an operation.
- **Domain** — Model for the business problem and its rules.
- **Dependency inversion** — Policy owns the contracts that mechanisms implement.
- **Port / adapter** — Boundary capability and its concrete integration.
- **Projection** — Read model shaped for a specific consumer.
- **Unit of work** — Persistence boundary for coordinated changes.

## Revision checklist

- [ ] Draw compile-time reference arrows separately from runtime calls.
- [ ] Trace request creation and the reviewed-donor read without skipping layers.
- [ ] Explain the domain model, persistence entity, command and result DTO.
- [ ] Identify the composition bindings for Hangfire, SignalR and Ollama.
- [ ] Explain what a mocked interface proves and what needs a real provider test.
- [ ] Explain where operational guarantees stop after a commit.
