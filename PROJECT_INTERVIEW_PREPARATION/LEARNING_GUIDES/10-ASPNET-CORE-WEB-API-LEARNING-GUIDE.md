# Understanding ASP.NET Core Web API — LifeLink’s HTTP Contracts and Execution Pipeline

**Reading path.** Start with HTTP semantics, then trace an authenticated create request, a paged spatial read and the Admin reviewed-donor endpoint. Application source references use LifeLink’s `develop` baseline at `09c5fd5`. The separately versioned cloud configuration is covered in [guide 12](12-CICD-GITHUB-ACTIONS-AZURE-VERCEL-LEARNING-GUIDE.md).

## 1. What a Web API solves

An API gives clients a stable way to request data and commands without knowing the storage schema. In LifeLink, React submits a blood request to a server that authenticates the caller, validates the input and persists the record. SQL and the browser UI can change as long as the HTTP contract remains compatible.

An HTTP request has a method, target URL, headers and an optional body. A response has a status, headers and optional body. In `GET /api/blood-requests/42/nearby-donors?pageSize=10`, `42` identifies the parent resource and the query string describes search behavior. The server determines the search origin from the saved request. An API contract also defines error shapes, authorization, defaults and limits.

| Method | Typical semantics | LifeLink example |
| --- | --- | --- |
| GET | Read. Safe and idempotent by intended semantics | List nearby donors or read the current identity |
| POST | Submit or create. Repeated submissions can create repeated effects | Create a blood request or submit a response |
| PUT | Conventionally replace a representation. LifeLink also uses it for explicit workflow operations | Update response status or cancel a request |
| PATCH | Apply a partial change or state transition described by the endpoint | Update donor availability or mark a notification read |
| DELETE | Remove a resource or withdraw participation as defined by the contract | Withdraw a pending response |

**Safe** means the operation is intended not to change business state. **Idempotent** means repetition has the same intended effect. Status responses can differ. The verb is a contract choice, not a substitute for validating actual endpoint behavior. A cancellation-style route may reject a second call after the first transition. A request timeout does not establish whether a write committed.

## 2. From Kestrel to a controller

Kestrel is ASP.NET Core’s web server. A reverse proxy can terminate TLS or forward requests. The host builds configuration, DI and the web pipeline. **Middleware** can act on the request and call the next component, or short-circuit it, for example with a rate-limit response. **Endpoint routing** matches the path and method and selects endpoint metadata. MVC then binds inputs, applies filters and invokes the selected controller action if it can proceed.

```mermaid
flowchart LR
    B["Browser or HTTP client"] --> H["ASP.NET Core host"]
    H --> R["Routing and CORS"]
    R --> P["Rate limit, authentication and authorization"]
    P --> M["MVC binding and model validation"]
    M --> C["Controller action"]
    C --> A["Application use case"]
    A --> I["Repository or provider"]
    I --> D["SQL Server or external dependency"]
```

LifeLink’s baseline registers `AddControllers`, OpenAPI, Swagger, SignalR, health checks, EF Core and application dependencies in `LifeLink.Api/Program.cs`. The explicit request pipeline performs HTTPS redirection, routing, the `ReactClient` CORS policy, rate limiting, authentication and authorization in that order and mounts the Hangfire dashboard. It maps controllers, the notifications hub and health endpoints. `MapOpenApi` and Swagger/Swagger UI are inside the Development block. Order matters: the chosen endpoint metadata informs per-route limiting and authorization. Swagger is interactive API tooling and OpenAPI is the description, not the access-control mechanism. [Startup registrations](../../LifeLink.Api/Program.cs#L35), [pipeline](../../LifeLink.Api/Program.cs#L424), [ASP.NET Core middleware](https://learn.microsoft.com/aspnet/core/fundamentals/middleware/?view=aspnetcore-10.0)

## 3. Routing, binding, validation and response shapes

`[Route]` on a controller supplies a route prefix; `[HttpGet]` or another method attribute adds the verb and optional route suffix. A constraint such as `{id:int}` participates in route selection. A numeric input can still fail positivity or ownership checks. `[FromBody]` uses an input formatter to read JSON. `[FromQuery]` binds URL options. Route parameters, claims and request DTOs have different trust boundaries. Claims should supply authenticated identity, rather than accepting a user identifier from the body.

`[ApiController]` makes invalid model state produce an automatic client error before the action under MVC defaults. Application invariants still need service checks, for example requiring an active requester, an existing city and a valid coordinate pair. A `CancellationToken` action parameter represents the aborted-request signal and should be propagated to dependencies. If a transaction already committed it cannot be undone by canceling an HTTP fetch.

| Status | Meaning you can explain | Concrete example |
| --- | --- | --- |
| 200 | Successful read or action with a result | `GetNearbyDonors` returns a page |
| 201 | Resource created | `CreateBloodRequest` returns `CreatedAtAction` with the route to its detail endpoint |
| 204 | Success without a body | Mark an individual notification read |
| 400 | Invalid binding, validation or semantic input mapped to a client error | Nearby radius out of range |
| 401 / 403 | Protected request lacks a valid identity / an authenticated caller lacks an allowed policy or permission | Donor accessing an Admin endpoint gives 403 |
| 404 | Route/resource missing or scoped resource intentionally hidden | Nearby search for a request inaccessible to the requester |
| 409 | Current workflow state conflicts with the command | Response acceptance on a request that is no longer accepting updates |
| 429 | Request limit reached | Named auth limiter or the global fixed window |
| 502 / 503 / 504 | Handled invalid upstream response, dependency unavailability or upstream timeout, respectively | AI controller mappings for selected Ollama failures |

LifeLink actions often return `IActionResult` and map known failures explicitly; `ReviewedDonorsController.Get` returns `Task<PagedResult<ReviewedDonorResponse>>`. Validation errors from MVC and hand-built `{ message }` responses are distinct contracts. The baseline does not show a unified application-wide exception-to-ProblemDetails middleware. Unexpected exceptions should be diagnosed separately from the mapped business cases. [Controller Web API](https://learn.microsoft.com/aspnet/core/web-api/?view=aspnetcore-10.0)

## 4. Security and cross-cutting behavior

- **Authentication and authorization.** Startup’s JWT bearer handler gets the candidate token from the `LifeLinkAuth` cookie and validates issuer, audience, key and lifetime. Endpoint role policies include `RequesterOnly`, `DonorOnly` and `AdminOnly`. Some controllers use role attributes. A service scopes operations to the principal’s records after the policy check. [JWT guide](06-JWT-AUTHENTICATION-LEARNING-GUIDE.md)
- **CORS.** A browser origin comprises scheme, host and port. The baseline permits the HTTPS localhost React origin with credentials. CORS governs cross-origin browser access. It is not API authentication. State-changing requests that carry browser cookies require a deliberate CSRF design. The deployment branch adds origin/referrer checks and same-origin proxy routing.
- **Rate limiting.** Startup has a global per-IP fixed window and named fixed-window policies on login, forgot/reset password and requester registration. These protect different workload boundaries. The handler returns 429 with a JSON retry message and `Retry-After`. It uses lease retry metadata where supplied and falls back to 60 seconds. Proxy IP interpretation and process-local limiters affect effective behavior across instances. [Limiter registration](../../LifeLink.Api/Program.cs#L88)
- **Cancellation and DI.** Request/worker service scopes hold the scoped DbContext. Actions pass the token through Application and Infrastructure. Dependency injection keeps controller tests and adapter replacement practical. [Architecture guide](07-CLEAN-ARCHITECTURE-LEARNING-GUIDE.md)

| Fixed-window policy | Baseline permit limit per IP |
| --- | --- |
| Global | 300 requests per minute |
| Login | 5 attempts per 5 minutes |
| Forgot password | 3 attempts per hour |
| Reset password | 10 attempts per 15 minutes |
| Requester registration | 5 attempts per hour |

Each configured limiter has a zero queue limit, so an exhausted bucket rejects instead of waiting. These source settings are per-instance configuration. No distributed limiter or deployed traffic measurements were verified.

## 5. Write trace — create a blood request

1. React’s `CreateBloodRequestPage.handleSubmit` builds the form payload and `bloodRequestService.createBloodRequest` posts it to `/api/blood-requests`. Axios enables credentials.
2. Routing selects `BloodRequestsController.CreateBloodRequest`. `RequesterOnly` requires the correct role. MVC binds `CreateBloodRequestRequest` and the action resolves the requester ID from `sub` or `NameIdentifier`. It builds `CreateBloodRequestCommand` using that identity.
3. `BloodRequestService.CreateBloodRequestAsync` validates the active requester, city, blood group, hospital information, coordinate pair, units and urgency. It creates a domain request with an Open state and UTC expiry.
4. `BloodRequestRepository.AddAsync` maps the domain object to EF, creates the geography point where appropriate, saves it and copies the ID back. The service attempts Hangfire outreach enqueue after persistence if both coordinates are available. An enqueue failure is logged and does not reverse the saved row.
5. The service builds `BloodRequestResult` and the controller responds with its created representation and generated Location. Its `ArgumentException` mapping is 400. A separate worker can later perform the actual donor outreach.

Actual action excerpt:

```csharp
var result = await _bloodRequestService
    .CreateBloodRequestAsync(command, cancellationToken);

return CreatedAtAction(
    nameof(GetBloodRequestById),
    new { id = result.Id },
    result);
```

The response communicates the new resource and how to address it. It does not communicate whether later notifications were delivered. [Controller](../../LifeLink.Api/Controllers/BloodRequestsController.cs#L36), [service](../../LifeLink.Application/Services/BloodRequestService.cs#L52), [repository](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L21), [Hangfire guide](04-HANGFIRE-BACKGROUND-JOBS-LEARNING-GUIDE.md)

```mermaid
sequenceDiagram
    participant B as React client
    participant P as HTTP pipeline
    participant C as BloodRequestsController
    participant A as BloodRequestService
    participant S as SQL Server
    participant H as Hangfire adapter
    B->>P: POST blood requests with cookie and JSON
    P->>C: Authorized and bound request
    C->>A: Command with authenticated requester ID
    A->>S: Save request through repository
    S-->>A: Persisted ID
    opt Coordinates supplied
        A->>H: Enqueue outreach after saving
    end
    A-->>C: Result DTO
    C-->>B: 201 and Location
```

## 6. Read traces — nearby donors and reviewed donors

**Nearby donors.** `GET /api/blood-requests/{id:int}/nearby-donors` is requester-only. The action binds optional query arguments with defaults of 20 km, page 1 and size 10. It derives the caller ID from claims and uses `BloodRequestService.GetBloodRequestByIdAsync` to retrieve the owned record. Missing/inaccessible requests give 404. Absent coordinates give 400. `DonorService.GetNearbyDonorsAsync` validates the bounds and invokes the repository. SQL filters eligible donors, orders by geography distance and ID, and returns a count and page. The controller projects only donor ID, city ID, group and rounded distance into `NearbyDonorResponse`, wrapped by `NearbyDonorsPagedResponse` with paging metadata. [Action](../../LifeLink.Api/Controllers/BloodRequestsController.cs#L293), [geospatial guide](01-GEOSPATIAL-LEARNING-GUIDE.md)

**Reviewed donors.** `GET /api/admin/donors/reviewed` requires Admin. MVC annotations accept `Accepted`/`Rejected` statuses and enforce positive paging with at most 100 rows. `ReviewedDonorQueryService.GetReviewedDonorsAsync` forwards the query to the repository. Composable SQL reads existing review status, maps public Accepted to stored Verified, filters before counting/paging and projects name, group, place and status. A loopback HTTP fixture exercises route authorization, rejected parameters and the response contract using synthetic auth and SQLite. It does not run the production JWT or deployment proxy. The inspected deployment ref predates this feature. [Controller](../../LifeLink.Api/Controllers/ReviewedDonorsController.cs), [repository](../../LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs), [HTTP fixture](../../LifeLink.Tests/Api/ReviewedDonorsTests.cs)

## 7. Status and dependency diagnostics

LifeLink maps separate liveness and readiness health endpoints through `MapLifeLinkHealthChecks`. `/health/live` selects the self check tagged `live`. `/health` runs all registered checks, which are self and SQL connectivity in the baseline. `SqlServerHealthCheck.CheckHealthAsync` uses `DbContext.Database.CanConnectAsync`. The response writer supplies status information. SQL connectivity is useful during diagnosis. It does not verify stored procedures, data integrity, Hangfire lag, SMTP, Ollama, or SignalR delivery. [Health mapping](../../LifeLink.Api/Health/HealthCheckEndpointExtensions.cs), [SQL check](../../LifeLink.Api/Health/SqlServerHealthCheck.cs)

For debugging, trace one request boundary at a time. A route mismatch differs from model validation. A 401 can mean no accepted credential. A 403 can mean policy or origin rejection on the deployment line. An API success followed by a stale UI can indicate a later fetch failure or missed notification rather than a failed write. Test explicitly with synthetic actors and approved infrastructure. Prefer request IDs, endpoint outcomes and sanitized logs over cookie values or raw sensitive fields.

## 8. Trade-offs and improvements

| Choice | Why it fits | Cost or limit |
| --- | --- | --- |
| MVC controllers | Route attributes, policy and binding are visible at the boundary | Some claim extraction and error mappings repeat across controllers |
| Minimal APIs | Smaller surface for straightforward endpoints | Need clear conventions as validation, policies and feature groups grow |
| DTOs and application services | Stable client contracts and testable orchestration | More mapping and interface decisions |
| ProblemDetails consistently | Makes client failure handling predictable | Requires migration of existing error contracts and deliberate production filtering |
| Separate health endpoints | Distinguishes host availability from required dependency readiness | Probe scope and host integration must reflect operational needs |

LifeLink demonstrates SQL-side paging, explicit permissions and endpoint-specific error translation. No application-wide API versioning, uniform exception response, or verified production request telemetry was established. A useful next test would exercise the actual JWT cookie and proxy with an owner-scoped read, complementing the SQLite Admin fixture. [Testing guide](03-XUNIT-MOQ-TESTING-LEARNING-GUIDE.md)

## 9. Interview preparation

### Beginner

1. **What is a Web API?** It is a contract through which applications call operations over the web. LifeLink’s React client can create a request without knowing how SQL Server stores it.
2. **What is HTTP?** HTTP defines request and response semantics between clients and servers. A method, URL and set of headers describe the request.
3. **What is an endpoint?** It is a matched operation with a route, method and associated metadata. The same path can target different actions based on the method.
4. **What is a controller?** It groups actions and adapts HTTP inputs to application operations. LifeLink keeps broad workflow orchestration in services.
5. **What is an action?** It is the callable MVC operation that handles the selected endpoint. It can return an HTTP result or an object for serialization.
6. **What is REST?** It is an architectural style centered on resources, representations and a uniform interface. An HTTP JSON endpoint can use many REST conventions without implementing every REST constraint.
7. **What is a resource?** It is a domain concept addressed through an API. A blood request can be identified by its route ID.
8. **What is a representation?** It is the API’s serialized view of a resource, such as JSON fields for the request’s progress. It can omit storage details.
9. **What is JSON?** It is a textual data format for objects, arrays and primitive values. ASP.NET Core parses and serializes it through configured formatters.
10. **What is a route parameter?** It is a value embedded in the URL path, such as a blood request ID. Matching the route does not authorize access to that ID.
11. **What is a query parameter?** It is an option in the URL query string, such as a page number. It frequently controls filtering and pagination.
12. **What is a request body?** It is content transmitted with the HTTP request. A POST can contain JSON that MVC binds to a request DTO.
13. **What is a status code?** It is a protocol-level result category. Clients should use the code and documented body rather than parse status meaning from a human-facing message.
14. **What is GET used for?** GET retrieves a representation or view of state. A link that retrieves a page should not also perform a hidden mutation.
15. **What is POST used for?** POST submits a representation or command for processing. Repeating a creation POST may cause a duplicate unless the app defines protection.
16. **What is the difference between PUT and PATCH?** PUT conventionally replaces a representation, while PATCH describes changes. Verify each endpoint’s actual contract because application workflow routes can use these verbs pragmatically.
17. **What is middleware?** It is a component in the request pipeline that can inspect, modify, continue or stop a request. Authentication and rate limiting are examples.
18. **What is dependency injection?** The host supplies service implementations required by a component. The controller can depend on a use-case interface and leave construction to startup.
19. **What is model binding?** MVC obtains and converts HTTP input into action parameters and DTOs. It can flag malformed values before the action executes.
20. **What is OpenAPI?** It is a machine-readable description of HTTP endpoints and schemas. Swagger UI is one way to explore and invoke described operations.

### Intermediate

1. **What does ApiController add?** It adds API behavior conventions including automatic invalid-model-state responses and binding inference. Business validation still belongs in the relevant service.
2. **Why use ControllerBase?** It provides HTTP action result helpers without MVC view-rendering features. This fits JSON actions used by an independent React app.
3. **What does CreatedAtAction do?** It returns a created response and generates a Location using route information for another action. It should point at an appropriate resource representation.
4. **How does routing differ from authorization?** Routing selects the endpoint matching request metadata. Authorization checks whether the authenticated principal may execute that endpoint.
5. **Why put CORS after routing?** CORS processing can apply the intended policy to the selected route and deal with preflights before normal execution. It does not act as an ownership check.
6. **What are authentication and authorization?** Authentication establishes a principal. Authorization decides whether an action is allowed for that principal and resource.
7. **What is the difference between 401 and 403?** A protected request without a valid identity generally gets 401. A valid identity without permission normally receives 403.
8. **Why might a private resource return 404?** The application can hide the existence of a record that is not visible to the caller. This is an explicit resource contract and differs from a failed role policy.
9. **What makes an API operation idempotent?** Repetition preserves the intended final effect. A repeat may still return a different response if the first operation already changed the state.
10. **Why use DTOs rather than serializing entities?** DTOs allow explicit field and validation choices and prevent API clients from depending on table internals. They also make accidental data exposure less likely.
11. **Why pass cancellation tokens down to EF Core?** It allows unnecessary work to stop when the request aborts. Cancellation is best-effort at the dependency and cannot undo already committed writes.
12. **What is an API filter?** It runs in a selected MVC lifecycle stage around actions, result processing or similar concerns. Middleware applies at the broader HTTP pipeline level.
13. **What is a preflight?** Browsers may issue OPTIONS before a cross-origin fetch to determine allowed behavior. The actual API request and its auth decision are separate.
14. **Why use credentialed CORS carefully?** Browser cookie-based calls need explicit compatible origin and credential rules. A permissive browser access policy should not replace server authorization or CSRF controls.
15. **How can an API expose a predictable error shape?** Define a documented contract such as ProblemDetails and map known errors consistently. Clients can then distinguish validation details, permission errors and retryable failures.
16. **Why cap the page size?** It limits result materialization and network/UI cost for one request. Query filters and stable ordering are still required.
17. **What does Retry-After communicate?** It tells the client when to try again after throttling or temporary unavailability. It lets callers avoid unnecessary repeated requests.
18. **What is the difference between liveness and readiness?** Liveness asks if the host is running. Readiness asks whether enough required dependencies are available for the responsibilities the probe represents.
19. **Should a controller translate every exception to 400?** No. Invalid user input and server/provider faults represent different failure classes. Incorrectly returning 400 can hide outages from observability.
20. **What is a scoped dependency?** It is reused throughout the current request or job scope. That is useful for an EF context but does not make it safe to share across concurrent requests.

### Advanced

1. **How would you verify pipeline ordering?** Inspect Startup and exercise valid and invalid route, origin and identity combinations in a fixture that uses the intended host. A stubbed action test cannot prove middleware order.
2. **When can a timeout produce a duplicate write?** A client can give up after the server commits and then retry. An idempotency key or a durable uniqueness rule can make retries safe when required.
3. **How do consistent HTTP contracts help frontend maintenance?** Stable field and error conventions allow one API client to handle common failures. Inconsistent error names encourage duplicated fallback branches and obscure diagnostics.
4. **How would you introduce a breaking API change?** Identify current callers, version or introduce a compatible transition, and check old and new consumer tests. Roll deployment forward in an order that preserves interoperability.
5. **What is the cost of offset pagination?** SQL may need to sort and skip a growing number of records. Count and page statements also can observe different committed snapshots.
6. **How would you evaluate an expensive API endpoint?** Observe actual SQL, connection time, result volume and status outcomes on representative test data. Separate browser delay, middleware overhead and provider work.
7. **Why validate ownership inside the service?** Endpoint role authorization protects a capability class. The service knows which record belongs to the authenticated account and which transitions are legal.
8. **How would you distinguish 429 from dependency overload?** Use rate-limit policy telemetry and downstream timings to see whether the app blocked a request before execution. A saturated dependency can still cause errors for requests the limiter admits.
9. **What changes when rate limiting behind a proxy?** The visible IP may be the proxy, affecting bucket selection. Configure trusted forwarding deliberately and verify actual traffic boundaries through the deployed topology.
10. **What does a health probe miss?** A DB connection does not prove schema, query correctness or mail, model and worker functionality. Probe coverage should match the operational question.
11. **Why separate readiness from dependency smoke checks?** Continuous readiness should be cheap and focused. Post-deploy smoke tests can verify particular workflows that are too expensive or invasive to run continually.
12. **How would you secure OpenAPI tooling in production?** Expose it only deliberately and under appropriate controls if needed. The development-only branch in LifeLink is a configuration choice, not a promise that API routes are hidden.
13. **How do source code and successful production calls differ as evidence?** Source shows what is configured. Browser, HTTP and deployment logs are needed to establish that dependencies, routing and policies behave that way for a running release.
14. **How would you handle cancellation after authorization?** Pass the token into dependencies and classify request-aborted work separately in logs. Design operations so externally observable effects are safe if the user disconnects after commit.
15. **When use minimal APIs instead of controllers?** They can make small endpoints concise when dependency and validation conventions remain clear. Controllers can aid discoverability for larger groups of related actions.
16. **How would you test a CORS/credential regression?** Use a browser or controlled preflight and authenticated request against the intended HTTPS origin pair. A successful unauthenticated curl call alone does not test cookie policy.
17. **Why are synthetic role tests narrower than full login tests?** They exercise authorization decisions against supplied principals. They omit credential issuance, cookie attributes, JWT validation and proxy behavior unless the test hosts those components.
18. **What does a raw model-binding error expose to clients?** Default MVC validation can return a structured problem response distinct from application errors. Clients should account for both if the API has not unified them.
19. **How would you add correlation for a queued operation?** Carry a stable business identifier and use request/job correlation in logs. The API 201 and later Hangfire outcome need independent visibility.
20. **How would you preserve privacy in API logs?** Prefer method, route template, status, timing and correlation IDs. Redact cookies, credentials and unnecessary descriptions or personal request data.

### LifeLink scenarios

1. **Where is the API composed?** LifeLink.Api/Program.cs registers MVC, DI, auth, rate limiting, health checks and external adapters. It maps controllers, a SignalR hub and the Hangfire dashboard.
2. **What endpoint creates a blood request?** POST /api/blood-requests reaches BloodRequestsController.CreateBloodRequest under RequesterOnly. The action creates a command using the authenticated requester ID.
3. **What does a successful create return?** CreatedAtAction returns 201, the result DTO and a Location pointing to the details action. Donor outreach is queued separately when coordinates are present.
4. **Who validates creation details?** MVC binds the request DTO. BloodRequestService validates the active requester, city, group and hospital-related fields before saving.
5. **What is the origin of nearby donor search?** The controller loads the accessible request and uses its saved hospital coordinates. It does not take coordinates supplied as query parameters for that search route.
6. **What happens with invalid nearby page or radius?** Service argument validation is translated to 400 by the nearby action. Some malformed request values are rejected by model binding earlier.
7. **How does the API limit public nearby data?** It projects a nearby donor response with donor ID, city ID, blood group and rounded distance. The internal repository result has additional fields.
8. **What route exercises Admin read pagination?** GET /api/admin/donors/reviewed accepts status, page number and page size. MVC annotations validate the public contract before query orchestration.
9. **What does the reviewed-donor HTTP fixture verify?** It checks role outcomes and filtered, paginated JSON in a loopback host with SQLite. It does not verify production branch availability or browser cookie validation.
10. **Why can a valid requester get 404?** For nearby search the action reads a request visible to that authenticated requester. An inaccessible record produces the same 404 as a missing record.
11. **What is the global rate limit in the code?** The baseline uses 300 requests per minute per IP with no queue. Auth routes can also carry stricter named fixed-window policies.
12. **How are API documentation endpoints exposed?** MapOpenApi, Swagger and Swagger UI run in the Development branch of startup. A deployed process must be checked independently for effective environment settings.
13. **Which health endpoints are mapped?** /health aggregates registered checks including SQL connectivity, while /health/live filters to the self check tagged live. Neither is a full workflow test.
14. **How are Ollama dependency errors surfaced?** AI actions map selected transport failures, invalid results and upstream timeouts to 503, 502 and 504 respectively. The mapping differs from ordinary input validation.
15. **Which source version contains the reviewed-donor endpoint?** It is in the develop-derived application baseline used by the docs. The inspected Azure/Vercel deployment ref predates the endpoint and its integration fixture.

### Two-minute interview explanation

LifeLink is a controller-based ASP.NET Core API with Application services behind DI. The request goes through routing, CORS, rate limiting, JWT authentication and endpoint authorization. MVC binds and validates the transport shape. The controller derives account identity from claims, then the use case enforces record ownership and workflow behavior. Request creation returns 201 once the record is saved, with nearby outreach scheduled separately. Nearby search interprets a chosen request and performs server-side filtering and paging. Reviewed donors is an Admin-only projected read, with an isolated HTTP test fixture. I can explain those paths from source while treating deployment proxy behavior and real JWT browser tests as separate verification.

## Glossary

- **Action** — MVC handler for a selected endpoint.
- **Model binding** — Converting HTTP input into action values.
- **Middleware** — Component in the HTTP request pipeline.
- **Policy** — Authorization requirement applied to an endpoint.
- **Projection** — Result shape exposing selected data.
- **ProblemDetails** — Standardized HTTP error representation.
- **Readiness** — Evidence that required dependencies meet a specified probe contract.

## Revision checklist

- [ ] Trace an HTTP request through middleware, action binding and the application use case.
- [ ] Explain 201, 400, 401, 403, 404, 409 and 429 using repository examples.
- [ ] Distinguish role policy from resource ownership.
- [ ] Explain saved search coordinates and SQL-side paging.
- [ ] Explain what health and the reviewed-donor fixture do and do not establish.
