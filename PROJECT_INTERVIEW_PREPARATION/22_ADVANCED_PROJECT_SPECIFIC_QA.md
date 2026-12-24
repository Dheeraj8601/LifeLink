# Advanced project-specific Q&A

These 75 questions are anchored to the develop source or identified deployment evidence. Expert questions test how to reason from source, confirm outcomes, and make operational decisions. Treat proposed designs as interview discussion until their implementation is verified.

<a id="a01"></a>

## A01

### Question

What lifecycle would you show to demonstrate value without implying a medical eligibility check?

### Difficulty

Advanced

### Concept

Software coordination and clinical verification are separate boundaries.

### Detailed Answer

Show recruitment, verified availability, distance-ranked discovery, response or invitation, and owner confirmation. These are software states. Real donation suitability and compatibility still require independent clinical procedures.

### Project Implementation

The README describes the project scope. The compatibility helper supplies software matching and DonationService records confirmations.

### Source Code Reference

[README.md](../README.md) · [LifeLink.Domain/Services/BloodGroupCompatibility.cs](../LifeLink.Domain/Services/BloodGroupCompatibility.cs) · [LifeLink.Application/Services/DonationService.cs](../LifeLink.Application/Services/DonationService.cs)

### Why This Approach?

A precise scope limits misleading product claims and makes the engineering decisions meaningful.

### Alternatives

A clinical integration would add professional workflows, validated terminology and regulated data handling.

### Real-World Scenario

A candidate is compatible in the search and later fails a clinical check.

### Follow-up Questions

Does the software confirm medical eligibility?

It tracks coordination criteria and administrative review.

### Interview-Ready Answer

I demo the journey from posting a request to reconciling software confirmations, with clinical screening outside the system.

---

<a id="a02"></a>

## A02

### Question

Which facts support an honest outcome statement for the resume?

### Difficulty

Advanced

### Concept

Scope metrics and measured impact describe different kinds of evidence.

### Detailed Answer

The audit verified controller actions, data entities, test declarations, deploy steps and bundle output. It lacks adoption, time-saved and live performance outcomes. Git author labels support commit attribution once the interviewee confirms their identity.

### Project Implementation

Use the source ledger and history evidence rather than estimates.

### Source Code Reference

[archive/METRICS_AND_EVIDENCE.md](archive/METRICS_AND_EVIDENCE.md) · [archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md)

### Why This Approach?

Verified scope lets you quantify engineering breadth without manufacturing business impact.

### Alternatives

A monitored deployment could add conversion and time-to-confirmation rates once measurement definitions exist.

### Real-World Scenario

Someone proposes claiming a 40 percent response improvement based on adding caches.

### Follow-up Questions

What is a stronger claim?

Describe the SQL spatial query, deterministic paging and the covered workflows.

### Interview-Ready Answer

I explain the result as implemented capabilities and verified counts, and I reserve outcome claims for measured data.

---

<a id="a03"></a>

## A03

### Question

What distinguishes public sign-up from admin approval in the product model?

### Difficulty

Advanced

### Concept

Account creation, authentication and business eligibility can be separate gates.

### Detailed Answer

Donor registration records identity and profile data. Administrative verification is a distinct state and verified availability matters in matching. A valid donor identity can therefore exist before it becomes eligible for discovery or participation.

### Project Implementation

DonorController registers profiles, AdminController handles reviews and the donor repository applies eligibility filters.

### Source Code Reference

[LifeLink.Api/Controllers/DonorController.cs](../LifeLink.Api/Controllers/DonorController.cs) · [LifeLink.Api/Controllers/AdminController.cs](../LifeLink.Api/Controllers/AdminController.cs) · [LifeLink.Infrastructure/Repositories/DonorRepository.cs](../LifeLink.Infrastructure/Repositories/DonorRepository.cs)

### Why This Approach?

Separating registration from review gives administrators control without mixing permissions into account existence.

### Alternatives

Invite-only enrollment reduces misuse but limits self-service and adds operational workload.

### Real-World Scenario

A newly registered donor can sign in and awaits review before appearing in nearby results.

### Follow-up Questions

Does an Admin verification guarantee clinical suitability?

Administrative status is an application field.

### Interview-Ready Answer

Registration gives the user an account, while verification affects participation and matching.

---

<a id="a04"></a>

## A04

### Question

Why is urgency stored independently of request status?

### Difficulty

Advanced

### Concept

Priority and workflow state model orthogonal facts.

### Detailed Answer

Urgency says how time-sensitive a need is. Status describes whether it is open, partially fulfilled, completed, expired or otherwise closed under domain rules. A single enum for both dimensions would produce invalid combinations and duplicate transition logic.

### Project Implementation

BloodRequest and DTO mapping carry status and urgency as distinct values.

### Source Code Reference

[LifeLink.Domain/Entities/BloodRequest.cs](../LifeLink.Domain/Entities/BloodRequest.cs) · [LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs) · [LifeLink.Api/Controllers/BloodRequestsController.cs](../LifeLink.Api/Controllers/BloodRequestsController.cs)

### Why This Approach?

Independent dimensions let display and scheduling policy evolve without conflating them with fulfillment.

### Alternatives

A computed priority score could combine urgency and age, while preserving the underlying status.

### Real-World Scenario

A Critical request remains Critical as it enters partial fulfillment.

### Follow-up Questions

Where is expiration derived?

Inspect expiration options, creation and the recurring job.

### Interview-Ready Answer

Urgency describes priority, and status describes progress. The application has separate rules for each.

---

<a id="a05"></a>

## A05

### Question

How should an interviewer distinguish a requester role from resource ownership?

### Difficulty

Advanced

### Concept

Role-based authorization grants a class of actions. Object-level authorization narrows each action to the proper resource.

### Detailed Answer

Two requesters can share the same role and must not approve each other’s responses. The API checks the role first. The service checks owner IDs against the authenticated principal before performing the operation.

### Project Implementation

BloodRequestsController has requester-only paths. RequestResponseService loads the owning request before changing response status.

### Source Code Reference

[LifeLink.Api/Controllers/BloodRequestsController.cs](../LifeLink.Api/Controllers/BloodRequestsController.cs#L242) · [LifeLink.Application/Services/RequestResponseService.cs](../LifeLink.Application/Services/RequestResponseService.cs#L170)

### Why This Approach?

Checking ownership in the use case secures alternative callers and captures current data state.

### Alternatives

Policy handlers can centralize repeated resource rules if controller and service responsibilities remain clear.

### Real-World Scenario

Requester A supplies a response attached to requester B’s request.

### Follow-up Questions

Does a hidden button enforce this?

Client route guards are presentation policy and the server owns enforcement.

### Interview-Ready Answer

The role permits the kind of action. The ownership check decides whether the caller can act on that specific request.

---

<a id="a06"></a>

## A06

### Question

Why model an invitation separately from a response?

### Difficulty

Advanced

### Concept

Similar entities can have different initiators and transition authority.

### Detailed Answer

The donor initiates a response to a listed request. The requester initiates a targeted invitation. Ownership, who may accept, and who receives notifications differ. An accepted record in either flow can later support a donation.

### Project Implementation

DonorInvitationService and RequestResponseService enforce separate definitions and share commitment checks.

### Source Code Reference

[LifeLink.Application/Services/DonorInvitationService.cs](../LifeLink.Application/Services/DonorInvitationService.cs) · [LifeLink.Application/Services/RequestResponseService.cs](../LifeLink.Application/Services/RequestResponseService.cs) · [LifeLink.Domain/Entities/DonorInvitation.cs](../LifeLink.Domain/Entities/DonorInvitation.cs) · [LifeLink.Domain/Entities/RequestResponse.cs](../LifeLink.Domain/Entities/RequestResponse.cs) · [LifeLink.Application/Services/DonationService.cs](../LifeLink.Application/Services/DonationService.cs)

### Why This Approach?

Distinct workflows avoid ambiguous status and preserve who took which action.

### Alternatives

A generalized participation entity could share rules with an explicit initiation type and stricter conditional logic.

### Real-World Scenario

An owner targets an eligible donor who has not seen the open request list.

### Follow-up Questions

Where do the paths converge?

Shared donor commitment guards and accepted participation checks.

### Interview-Ready Answer

Invitations and responses have different initiators and state transitions. Both connect to the same donation process.

---

<a id="a07"></a>

## A07

### Question

What happens to remaining units when a donation is disputed?

### Difficulty

Advanced

### Concept

Disputed events should be excluded from authoritative completion counts.

### Detailed Answer

A dispute changes donation confirmation state. Fulfillment is derived from confirmed donations, so disputed or pending records do not add confirmed units. Access rules and transaction scope matter to prevent inconsistent updates.

### Project Implementation

DonationService.UpdateDonationConfirmationAsync validates owner and consults GetConfirmedDonationCountAsync.

### Source Code Reference

[LifeLink.Application/Services/DonationService.cs](../LifeLink.Application/Services/DonationService.cs#L163) · [LifeLink.Infrastructure/Repositories/DonationRepository.cs](../LifeLink.Infrastructure/Repositories/DonationRepository.cs) · [LifeLink.Domain/Entities/Donation.cs](../LifeLink.Domain/Entities/Donation.cs) · [LifeLink.Domain/Entities/BloodRequest.cs](../LifeLink.Domain/Entities/BloodRequest.cs)

### Why This Approach?

Counting confirmed results makes progress auditable from workflow records.

### Alternatives

A denormalized completed-count column can accelerate reads but must be updated atomically or reconciled.

### Real-World Scenario

A donor says they completed a donation and the requester disputes it.

### Follow-up Questions

Does the donor action alone count as confirmed?

It begins the two-party process.

### Interview-Ready Answer

Disputed donations remain records of coordination and do not contribute to confirmed progress.

---

<a id="a08"></a>

## A08

### Question

Why could reopening a request need to re-evaluate prior progress?

### Difficulty

Advanced

### Concept

Lifecycle restoration can preserve valid history while renewing availability.

### Detailed Answer

If the request expired with confirmed donations, reopening should use the persisted confirmed count rather than reset the need. It also requires current ownership and a valid domain transition. The notification scheduler can restart outreach after commit.

### Project Implementation

ReopenBloodRequestAsync obtains a locked request, reads confirmed donations and updates the request.

### Source Code Reference

[LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L453) · [LifeLink.Domain/Entities/BloodRequest.cs](../LifeLink.Domain/Entities/BloodRequest.cs) · [LifeLink.Infrastructure/Repositories/DonationRepository.cs](../LifeLink.Infrastructure/Repositories/DonationRepository.cs) · [LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs](../LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs)

### Why This Approach?

Preserving confirmed history prevents a reopened workflow from implying already supplied units are still needed.

### Alternatives

Create a replacement request and link old progress explicitly, with extra reconciliation and UX complexity.

### Real-World Scenario

A three-unit request expires after two confirmed donations.

### Follow-up Questions

How do you prevent two simultaneous reopen operations?

Use request locking and a transition rule that checks the newly observed state.

### Interview-Ready Answer

Reopen refreshes the lifecycle while recomputing the remaining need from confirmed history.

---

<a id="a09"></a>

## A09

### Question

How does an Axios interceptor centralize session expiry handling?

### Difficulty

Advanced

### Concept

A shared transport layer can normalize cross-cutting HTTP failures.

### Detailed Answer

The client sends credentials and normalizes error metadata. A 401 on an authenticated API request emits an event that the auth layer can react to. Login is excluded so wrong credentials stay in the form workflow.

### Project Implementation

apiClient.js has the interceptor and AuthContext contains the session state logic.

### Source Code Reference

[LifeLink.Client/src/core/api/apiClient.js](../LifeLink.Client/src/core/api/apiClient.js) · [LifeLink.Client/src/features/authentication/context/AuthContext.jsx](../LifeLink.Client/src/features/authentication/context/AuthContext.jsx)

### Why This Approach?

Centralizing shared behavior keeps feature clients smaller and prevents divergent logout handling.

### Alternatives

A typed client could return discriminated errors to each caller, trading central behavior for explicit control.

### Real-World Scenario

One dashboard data request returns 401 after the cookie expires.

### Follow-up Questions

How can parallel 401s affect UX?

Make session invalidation idempotent and avoid repeated redirects or notices.

### Interview-Ready Answer

The HTTP client standardizes errors and signals session loss while keeping invalid-login feedback local.

---

<a id="a10"></a>

## A10

### Question

When can route guards alone create a false sense of security?

### Difficulty

Advanced

### Concept

Browser code runs in a user-controlled environment and cannot enforce server policy.

### Detailed Answer

Route guards hide or redirect an unauthorized screen. A direct call to an API still has to be checked against the authenticated role and the specific resource. Backend rules remain the authoritative access boundary.

### Project Implementation

ProtectedRoute filters permitted roles while controllers and services enforce access.

### Source Code Reference

[LifeLink.Client/src/routes/ProtectedRoute.jsx](../LifeLink.Client/src/routes/ProtectedRoute.jsx) · [LifeLink.Client/src/routes/AppRoutes.jsx](../LifeLink.Client/src/routes/AppRoutes.jsx) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Api/Controllers/BloodRequestsController.cs](../LifeLink.Api/Controllers/BloodRequestsController.cs) · [LifeLink.Application/Services/RequestResponseService.cs](../LifeLink.Application/Services/RequestResponseService.cs)

### Why This Approach?

Separating presentation and authorization keeps UI behavior useful without trusting it for enforcement.

### Alternatives

A server-rendered application can gate page generation earlier but must still authorize API actions.

### Real-World Scenario

A donor visits a requester route manually.

### Follow-up Questions

How would you test the API rule?

Send synthetic authenticated roles in a controlled integration suite and verify denial.

### Interview-Ready Answer

React protects navigation. The API protects data and actions.

---

<a id="a11"></a>

## A11

### Question

Why keep the donor list and nearby donor domain behavior out of React?

### Difficulty

Advanced

### Concept

Business outcomes should match across clients and background callers.

### Detailed Answer

The backend has access to current verification, cooldown, compatible groups, other commitments and location data. It can combine those predicates in SQL and can reuse them when needed by jobs. The UI sends search inputs and displays permitted results.

### Project Implementation

DonorService and DonorRepository implement matching. The requester dashboard drives the client interaction.

### Source Code Reference

[LifeLink.Application/Services/DonorService.cs](../LifeLink.Application/Services/DonorService.cs#L215) · [LifeLink.Infrastructure/Repositories/DonorRepository.cs](../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L308) · [LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs) · [LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx](../LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx)

### Why This Approach?

Server-side evaluation reduces sensitive payload and prevents divergence across views.

### Alternatives

Client filtering is reasonable for already-authorized presentation data but cannot replace server eligibility or distance-based paging.

### Real-World Scenario

An admin changes a donor’s verification while a requester refreshes results.

### Follow-up Questions

Why does the job have its own radius?

It is a separate outreach path with a 50 km configuration constant in the job source.

### Interview-Ready Answer

The server applies eligibility where the authoritative data lives, while React presents a bounded result.

---

<a id="a12"></a>

## A12

### Question

What happens when a list refresh and a live notification arrive together?

### Difficulty

Advanced

### Concept

Multiple async inputs can deliver snapshots and deltas out of order.

### Detailed Answer

The inbox fetch and live handlers can overlap. Using stable IDs for deduplication and revision-driven refetch for workflow state supports convergence. Connection recovery should consider whether a stale in-flight fetch can replace a newer view.

### Project Implementation

NotificationContext loads and maps persisted notifications and handles events. Dashboard surfaces respond to revision values.

### Source Code Reference

[LifeLink.Client/src/features/notifications/context/NotificationContext.jsx](../LifeLink.Client/src/features/notifications/context/NotificationContext.jsx) · [LifeLink.Client/src/core/signalr/notificationService.js](../LifeLink.Client/src/core/signalr/notificationService.js) · [LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx](../LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx)

### Why This Approach?

Separate durable reads from rapid events and reason about request ordering explicitly.

### Alternatives

A state cache with versioned events can merge updates deterministically. Refetching is simpler but can increase traffic.

### Real-World Scenario

A donor notification arrives while the browser is loading its initial inbox.

### Follow-up Questions

How would you reproduce race behavior?

Build a client test with delayed responses and reordered event delivery.

### Interview-Ready Answer

I treat live events as timely signals and the API snapshot as the authority, then test convergence under reordering.

---

<a id="a13"></a>

## A13

### Question

Why can the frontend bundle succeed while ESLint fails?

### Difficulty

Advanced

### Concept

Transpilation and linting enforce different contracts.

### Detailed Answer

Vite can parse and package JavaScript even when project lint rules flag React hooks or module export patterns. The audit recorded a passing Vite build and 14 ESLint errors, including set-state-in-effect, purity and Fast Refresh rules.

### Project Implementation

Client package scripts define independent lint and build commands. The audit recorded their outputs.

### Source Code Reference

[LifeLink.Client/package.json](../LifeLink.Client/package.json) · [archive/TESTING_AND_QUALITY.md](archive/TESTING_AND_QUALITY.md) · [LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx](../LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx) · [LifeLink.Client/src/features/donorAgent/components/DonorAIAssistant.jsx](../LifeLink.Client/src/features/donorAgent/components/DonorAIAssistant.jsx)

### Why This Approach?

Separate checks keep correctness signals visible even when syntax is valid.

### Alternatives

A CI workflow can enforce both independently. A pre-commit hook can also help but is less authoritative than a remote gate.

### Real-World Scenario

A deployment artifact exists although lint reports state updates from effects.

### Follow-up Questions

What outcome should you report?

Separate the build pass from the lint result.

### Interview-Ready Answer

A clean bundle means Vite packaged the code. I report lint as its own quality check.

---

<a id="a14"></a>

## A14

### Question

Why would you consider request cancellation for competing client searches?

### Difficulty

Advanced

### Concept

Cancellation and result ordering prevent stale completion from dominating newer intent.

### Detailed Answer

A user who changes radius rapidly may start overlapping reads. Cancellation reduces wasted work and a request sequence or stable query key protects latest-result semantics. Propagate CancellationToken through API and EF as appropriate.

### Project Implementation

The API exposes cancellation parameters and passes them to the service and repository. Compare dashboard requests and Axios client behavior before claiming complete browser cancellation.

### Source Code Reference

[LifeLink.Api/Controllers/BloodRequestsController.cs](../LifeLink.Api/Controllers/BloodRequestsController.cs#L293) · [LifeLink.Application/Services/DonorService.cs](../LifeLink.Application/Services/DonorService.cs#L215) · [LifeLink.Infrastructure/Repositories/DonorRepository.cs](../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L308) · [LifeLink.Client/src/core/api/apiClient.js](../LifeLink.Client/src/core/api/apiClient.js) · [LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx](../LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx)

### Why This Approach?

Both server cost and stale views matter when users can trigger bursts.

### Alternatives

Debounce reduces unnecessary requests. A query library can dedupe and track cancellation centrally.

### Real-World Scenario

A wider-radius response returns after the user narrowed the search.

### Follow-up Questions

Does server cancellation undo writes?

Cancellation is cooperative, and committed work still needs normal idempotency and retry handling.

### Interview-Ready Answer

For interactive reads I would combine stable query keys, cancellation and latest-result checks.

---

<a id="a15"></a>

## A15

### Question

How would you decompose the dashboard without breaking existing flows?

### Difficulty

Advanced

### Concept

Cohesive components own one user concern and reuse explicit contracts.

### Detailed Answer

Identify component boundaries around response, invitation, donation and request state. Keep shared session and notifications in contexts, and migrate each workflow with contract tests. Avoid lifting unrelated modal state into a single global store.

### Project Implementation

DashboardPage, existing workflow components and two contexts provide the extraction seams.

### Source Code Reference

[LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx](../LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx) · [LifeLink.Client/src/features/notifications/context/NotificationContext.jsx](../LifeLink.Client/src/features/notifications/context/NotificationContext.jsx) · [LifeLink.Client/src/features/authentication/context/AuthContext.jsx](../LifeLink.Client/src/features/authentication/context/AuthContext.jsx) · [LifeLink.Client/src/routes/AppRoutes.jsx](../LifeLink.Client/src/routes/AppRoutes.jsx)

### Why This Approach?

Incremental extraction lets the team retain behavior and trim coupling as features evolve.

### Alternatives

A complete rewrite could offer a cleaner architecture but raises regression cost. Query caching can be introduced feature by feature.

### Real-World Scenario

A change in notification routing unexpectedly refreshes an unrelated donor view.

### Follow-up Questions

How would you verify no regression?

Use a scenario matrix for both roles and synthetic notification events.

### Interview-Ready Answer

I would extract one workflow boundary at a time and test the existing role-specific paths before replacing orchestration.

---

<a id="a16"></a>

## A16

### Question

What does it mean to use JavaScript date values for time-sensitive request UI?

### Difficulty

Advanced

### Concept

Stored times and user-local presentation need a consistent clock model.

### Detailed Answer

Expiration must be enforced server-side. The UI can show a countdown from the API’s timestamp, but browser clocks drift and timezone formatting varies. A relative timer is a display aid and an expired state may need server refetch.

### Project Implementation

BloodRequestService and expiration options govern timestamps. Dashboard and request pages render the workflow state.

### Source Code Reference

[LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs) · [LifeLink.Application/Options/BloodRequestExpirationOptions.cs](../LifeLink.Application/Options/BloodRequestExpirationOptions.cs) · [LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx](../LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx) · [LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx](../LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx)

### Why This Approach?

Authoritative state avoids accepting late writes because a browser timer is misleading.

### Alternatives

Use a server-provided current time offset or periodic refresh for precise countdown UX.

### Real-World Scenario

A user resumes a suspended laptop after the deadline.

### Follow-up Questions

Can the browser allow a stale action?

It can display one until refresh, and the API must enforce the latest state.

### Interview-Ready Answer

The server owns expiration. The browser translates it into a useful display and handles stale interactions gracefully.

---

<a id="a17"></a>

## A17

### Question

Why should an endpoint return 409 for some business-rule failures?

### Difficulty

Advanced

### Concept

HTTP conflicts communicate that the operation fails against current resource state.

### Detailed Answer

A valid request may conflict with existing commitment, lifecycle status or uniqueness. A conflict response can tell the client to refresh or choose another action. Invalid data and unauthorized access require separate handling.

### Project Implementation

Inspect status mappings in BloodRequestsController and DonorInvitationsController and service exceptions.

### Source Code Reference

[LifeLink.Api/Controllers/BloodRequestsController.cs](../LifeLink.Api/Controllers/BloodRequestsController.cs) · [LifeLink.Api/Controllers/DonorInvitationsController.cs](../LifeLink.Api/Controllers/DonorInvitationsController.cs) · [LifeLink.Application/Services/RequestResponseService.cs](../LifeLink.Application/Services/RequestResponseService.cs) · [LifeLink.Application/Services/DonorInvitationService.cs](../LifeLink.Application/Services/DonorInvitationService.cs)

### Why This Approach?

Precise status contracts make client behavior and support diagnosis clearer.

### Alternatives

A unified problem-details response can preserve status and add stable error codes. Returning 400 for every conflict loses machine-readable meaning.

### Real-World Scenario

Two people attempt to act on a request after a status transition.

### Follow-up Questions

What about race conflicts at SQL?

Translate expected database constraint failures at the boundary and log unexpected database errors.

### Interview-Ready Answer

If the input makes sense but the current state prevents the action, a conflict response explains the difference.

---

<a id="a18"></a>

## A18

### Question

How are repeated registration attempts handled across concurrent requests?

### Difficulty

Advanced

### Concept

A uniqueness constraint closes the race between checking and inserting.

### Detailed Answer

Services can check for an existing normalized email to return a friendly error. Concurrent requests can both pass a precheck. The unique email index provides the database boundary and the repository or application maps duplicate persistence results.

### Project Implementation

LifeLinkDbContext declares the unique email index. Auth and donor flows use registration checks and repository handling.

### Source Code Reference

[LifeLink.Infrastructure/Data/LifeLinkDbContext.cs](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs#L304) · [LifeLink.Application/Services/DonorService.cs](../LifeLink.Application/Services/DonorService.cs#L159) · [LifeLink.Infrastructure/Repositories/AuthRepository.cs](../LifeLink.Infrastructure/Repositories/AuthRepository.cs) · [LifeLink.Api/Controllers/AuthController.cs](../LifeLink.Api/Controllers/AuthController.cs#L140) · [LifeLink.Api/Controllers/DonorController.cs](../LifeLink.Api/Controllers/DonorController.cs#L49)

### Why This Approach?

Defense at both layers improves UX and maintains data integrity.

### Alternatives

Relying on the unique constraint alone is viable if duplicate-key exceptions are classified accurately.

### Real-World Scenario

Two browser submissions race for the same email.

### Follow-up Questions

Why normalize consistently?

Prechecks and unique enforcement should agree on address identity, collation and trimming.

### Interview-Ready Answer

The precheck improves feedback. The unique database index resolves the race.

---

<a id="a19"></a>

## A19

### Question

How do lock hints help enforce the cross-request donor commitment rule?

### Difficulty

Expert

### Concept

A lock can serialize a check-and-write sequence that would otherwise race.

### Detailed Answer

Response and invitation acceptance can both observe that a donor is free. Taking an update lock on the shared donor row within a real transaction serializes competing decisions using that lock key. The active-commitment check runs before applying acceptance.

### Project Implementation

LockDonorForCommitmentAsync uses interpolated SQL with lock hints. Both service acceptance paths call it.

### Source Code Reference

[LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs](../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs#L197) · [LifeLink.Application/Services/RequestResponseService.cs](../LifeLink.Application/Services/RequestResponseService.cs#L257) · [LifeLink.Application/Services/DonorInvitationService.cs](../LifeLink.Application/Services/DonorInvitationService.cs#L253) · [LifeLink.Infrastructure/Repositories/UnitOfWork.cs](../LifeLink.Infrastructure/Repositories/UnitOfWork.cs)

### Why This Approach?

A stable contention key connects rules across participation tables.

### Alternatives

A reservation table with a unique active slot or optimistic retries can enforce a similar rule with different contention trade-offs.

### Real-World Scenario

One donor tries to accept an invitation while another requester accepts their existing response.

### Follow-up Questions

What test proves it?

Race both actions on synthetic SQL Server fixtures and verify at most one active commitment.

### Interview-Ready Answer

Both paths use the same donor lock and recheck shared commitments within the transaction.

---

<a id="a20"></a>

## A20

### Question

What does a unique request and donor pair protect, and where does it stop?

### Difficulty

Advanced

### Concept

Unique indexes enforce row-level key integrity independent of request timing.

### Detailed Answer

Pair uniqueness prevents duplicate records of the same type for one donor and request. It does not enforce an aggregate cap across requests or separate tables. Service transaction checks handle those cross-record rules.

### Project Implementation

The EF model configures unique pairs for donations, invitations and responses. Services check active commitments separately.

### Source Code Reference

[LifeLink.Infrastructure/Data/LifeLinkDbContext.cs](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs#L139) · [LifeLink.Application/Services/RequestResponseService.cs](../LifeLink.Application/Services/RequestResponseService.cs#L257) · [LifeLink.Application/Services/DonorInvitationService.cs](../LifeLink.Application/Services/DonorInvitationService.cs#L253) · [LifeLink.Application/Services/DonationService.cs](../LifeLink.Application/Services/DonationService.cs#L88)

### Why This Approach?

Constraints and transaction guards address different invariants with clear ownership.

### Alternatives

An active reservation table could represent cross-table exclusivity as a schema-level unique key.

### Real-World Scenario

A donor has one response and one invitation on separate requests.

### Follow-up Questions

Can both records exist legitimately?

The data model permits different record types, and acceptance rules determine commitment.

### Interview-Ready Answer

The pair constraint prevents duplicates in one table. The service enforces participation rules spanning tables.

---

<a id="a21"></a>

## A21

### Question

How does parameter binding protect lock queries and stored procedure calls?

### Difficulty

Advanced

### Concept

Parameterization separates SQL structure from values.

### Detailed Answer

LINQ query values and FromSqlInterpolated parameters are bound by EF. Admin repository methods use fixed stored procedure names and pass input values through parameters. Statement structure and access privileges still need review.

### Project Implementation

RequestResponseRepository binds the donor ID in its lock query. AdminRepository parameterizes review operations.

### Source Code Reference

[LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs](../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs#L197) · [LifeLink.Infrastructure/Repositories/AdminRepository.cs](../LifeLink.Infrastructure/Repositories/AdminRepository.cs) · [LifeLink.Infrastructure/Repositories/DonorRepository.cs](../LifeLink.Infrastructure/Repositories/DonorRepository.cs)

### Why This Approach?

Fixed query text plus bound input makes behavior predictable and reviewable.

### Alternatives

Stored procedures can expose a narrow permission surface. LINQ avoids some raw SQL and uses provider translation.

### Real-World Scenario

A review reason contains punctuation entered by an admin.

### Follow-up Questions

Does every stored procedure guarantee safe SQL?

Review procedure internals and permissions, especially if dynamic SQL is introduced.

### Interview-Ready Answer

The inspected paths bind values and use fixed SQL structures. I’d review procedure code and privileges as separate controls.

---

<a id="a22"></a>

## A22

### Question

How would you reason about paging consistency during concurrent updates?

### Difficulty

Advanced

### Concept

Offset pagination observes a window over a changing ordered set.

### Detailed Answer

A deterministic secondary sort stabilizes ties, but adding or removing earlier rows can shift later pages. Count and page queries can see different snapshots, depending on isolation. Cursor paging can reduce some shifts.

### Project Implementation

DonorRepository and ReviewedDonorRepository sort and apply Skip and Take, with separate counts.

### Source Code Reference

[LifeLink.Infrastructure/Repositories/DonorRepository.cs](../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L308) · [LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs](../LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs#L45) · [LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs](../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs)

### Why This Approach?

Offset paging is straightforward for shallow dashboards and exact totals.

### Alternatives

Keyset paging uses a distance/ID or status/time/ID cursor, with more complex filters and weaker arbitrary access.

### Real-World Scenario

A reviewed donor changes status while an admin moves from page one to page two.

### Follow-up Questions

Can strict consistency be warranted?

Yes for exports or reconciliation, using snapshot semantics or versioning.

### Interview-Ready Answer

A stable sort solves tie order. It does not freeze a dataset that changes between requests.

---

<a id="a23"></a>

## A23

### Question

What does JWT lifetime validation mean during incidents involving stale roles?

### Difficulty

Advanced

### Concept

A self-contained token can outlive a change in the underlying user record.

### Detailed Answer

The API validates a signed role claim and expiration. An account or role change may not invalidate a previously issued token immediately unless the application consults current state or maintains a revocation mechanism. Resource services can still apply additional checks.

### Project Implementation

JwtTokenService issues claims and Program configures validation. AuthController clears the cookie on logout.

### Source Code Reference

[LifeLink.Infrastructure/Security/JwtTokenService.cs](../LifeLink.Infrastructure/Security/JwtTokenService.cs) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Api/Controllers/AuthController.cs](../LifeLink.Api/Controllers/AuthController.cs#L93)

### Why This Approach?

Short token lifetime limits stale authorization exposure with low per-request lookup cost.

### Alternatives

Central sessions or revocation checks tighten invalidation while adding storage and availability dependencies.

### Real-World Scenario

An Admin account loses privileges while an earlier session remains open.

### Follow-up Questions

What evidence shows token revocation?

No server-side revocation workflow was observed.

### Interview-Ready Answer

The validated token carries issuance-time roles. I’d discuss its lifetime and any needed rapid revocation control.

---

<a id="a24"></a>

## A24

### Question

What is the difference between CORS and request-origin protection here?

### Difficulty

Expert

### Concept

CORS controls whether browsers expose cross-origin responses. Origin checks can reject unwanted state-changing requests.

### Detailed Answer

Develop uses a credentialed localhost CORS origin. Deployment startup builds a trusted-origin set and validates Origin or Referer for unsafe methods, while the cookie differs by branch. These controls address different parts of browser behavior.

### Project Implementation

Compare Program.cs on develop and on deployment/azure-vercel. Inspect AuthController cookie options in each branch.

### Source Code Reference

[LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Api/Controllers/AuthController.cs](../LifeLink.Api/Controllers/AuthController.cs) · [archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md)

### Why This Approach?

Branch-aware policy review avoids treating browser response restrictions as complete write protection.

### Alternatives

A dedicated antiforgery token adds a per-request credential. SameSite and origin validation provide different layers and trade-offs.

### Real-World Scenario

After enabling a new frontend domain, posts fail while read requests continue.

### Follow-up Questions

How would you verify intended policy?

Test the documented origin matrix with synthetic users in an authorized environment.

### Interview-Ready Answer

CORS and write-origin validation are separate controls. I check both alongside cookie policy.

---

<a id="a25"></a>

## A25

### Question

What privacy requirement does the public donor lookup raise?

### Difficulty

Advanced

### Concept

Data minimization gives callers only the fields needed for an authorized task.

### Detailed Answer

The public lookup returns a donor domain object with identity linkage, blood group, coordinates, availability and last donation date fields. Review who needs those fields and whether a constrained public DTO or authorization rule better fits the product.

### Project Implementation

DonorController.GetDonorById returns the object from DonorService. Donor defines the exposed properties.

### Source Code Reference

[LifeLink.Api/Controllers/DonorController.cs](../LifeLink.Api/Controllers/DonorController.cs#L29) · [LifeLink.Domain/Entities/Donor.cs](../LifeLink.Domain/Entities/Donor.cs) · [LifeLink.Application/Services/DonorService.cs](../LifeLink.Application/Services/DonorService.cs#L52)

### Why This Approach?

A DTO can establish an explicit and stable exposure boundary rather than inheriting fields from the domain.

### Alternatives

An authenticated owner/admin-only route offers stricter exposure but changes client access patterns.

### Real-World Scenario

A public page needs display-level information and has no need for precise coordinates.

### Follow-up Questions

How would you verify the contract?

Add access-matrix and serialized-field assertions using synthetic records.

### Interview-Ready Answer

I’d review the public donor DTO surface and limit it to fields required for the authorized use case.

---

<a id="a26"></a>

## A26

### Question

Why might per-IP throttling need reverse-proxy review?

### Difficulty

Advanced

### Concept

The limiter key is only as reliable as the resolved client identity.

### Detailed Answer

If the API observes a proxy address, many users can share a rate-limit partition. Forwarded headers can restore the expected client identity when configured for the trusted ingress. The rollout must verify that trust boundaries and header order match the hosting environment.

### Project Implementation

Program derives its key from RemoteIpAddress. Deployment startup enables forwarded-header processing before rate limiting.

### Source Code Reference

[LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Api/Controllers/AuthController.cs](../LifeLink.Api/Controllers/AuthController.cs) · [archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md)

### Why This Approach?

An accurate partition improves fairness while keeping proxy infrastructure in the threat model.

### Alternatives

An edge limiter can partition at ingress. A user-ID limiter can complement it after authentication.

### Real-World Scenario

Several users report 429s when requests pass through one edge origin.

### Follow-up Questions

What would you measure?

Compare sanitized ingress identities and rate-limit counters in the permitted environment.

### Interview-Ready Answer

Per-IP limits need a trustworthy client address. I’d validate proxy configuration and partition behavior first.

---

<a id="a27"></a>

## A27

### Question

Why can DateOnly be appropriate for donor cooldown persistence?

### Difficulty

Advanced

### Concept

Calendar-day rules differ from elapsed timestamp intervals.

### Detailed Answer

The policy adds configured calendar days to the last donation date and uses that deadline when deciding whether availability is allowed. A timestamp-based rule could produce different outcomes at timezone boundaries.

### Project Implementation

DonorCooldownPolicy calculates eligibility. DonorService and DonorCooldownRepository apply cooldown and availability rules.

### Source Code Reference

[LifeLink.Application/Services/DonorCooldownPolicy.cs](../LifeLink.Application/Services/DonorCooldownPolicy.cs) · [LifeLink.Application/Options/DonorCooldownOptions.cs](../LifeLink.Application/Options/DonorCooldownOptions.cs) · [LifeLink.Application/Services/DonorService.cs](../LifeLink.Application/Services/DonorService.cs#L286) · [LifeLink.Infrastructure/Repositories/DonorCooldownRepository.cs](../LifeLink.Infrastructure/Repositories/DonorCooldownRepository.cs)

### Why This Approach?

A date-only representation expresses a calendar policy with fewer time-of-day ambiguities.

### Alternatives

If the business defines an exact-hour window, store a UTC instant and calculate against a TimeProvider.

### Real-World Scenario

A donor becomes eligible on the configured calendar boundary.

### Follow-up Questions

What test targets this?

Compare immediately before, on and after the boundary using controlled dates.

### Interview-Ready Answer

I use the application’s date-based cooldown rule and test the boundary rather than inferring hours from the UI.

---

<a id="a28"></a>

## A28

### Question

How do you stop an admin query from returning unnecessary donor fields?

### Difficulty

Advanced

### Concept

A projection can enforce both network efficiency and field-level exposure.

### Detailed Answer

Select the exact four fields required by the reviewed table and apply filter and paging before materializing items. Keep management routes protected and avoid serializing complete tracked entities.

### Project Implementation

ReviewedDonorRepository projects the DTO and ReviewedDonorsTests asserts the response shape.

### Source Code Reference

[LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs](../LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs) · [LifeLink.Api/Controllers/ReviewedDonorsController.cs](../LifeLink.Api/Controllers/ReviewedDonorsController.cs) · [LifeLink.Tests/Api/ReviewedDonorsTests.cs](../LifeLink.Tests/Api/ReviewedDonorsTests.cs#L76)

### Why This Approach?

A narrow contract is easier to audit and limits unrelated future fields from leaking automatically.

### Alternatives

An API query language can support caller-selected fields but increases access and query-cost controls.

### Real-World Scenario

A new profile property is added and should not suddenly appear in admin list results.

### Follow-up Questions

Where should the projection run?

In the EF query so SQL returns only the required columns.

### Interview-Ready Answer

The query projects four display fields and the HTTP fixture asserts that contract.

---

<a id="a29"></a>

## A29

### Question

How do you protect a password reset against overlapping consumption attempts?

### Difficulty

Expert

### Concept

An atomic conditional write can consume a one-time capability exactly once in storage.

### Detailed Answer

Updating the password and clearing the reset hash in one statement conditioned on matching hash and expiry prevents two requests from independently consuming the same row. A second attempt should see no matching row after the first update.

### Project Implementation

AuthRepository.ResetPasswordAsync uses ExecuteUpdateAsync with conditions. AuthService passes the derived token value and password hash.

### Source Code Reference

[LifeLink.Infrastructure/Repositories/AuthRepository.cs](../LifeLink.Infrastructure/Repositories/AuthRepository.cs#L69) · [LifeLink.Application/Services/AuthService.cs](../LifeLink.Application/Services/AuthService.cs#L165) · [LifeLink.Infrastructure/Security/AspNetPasswordHasher.cs](../LifeLink.Infrastructure/Security/AspNetPasswordHasher.cs)

### Why This Approach?

One database statement avoids a read-then-write window and simplifies the race invariant.

### Alternatives

A separate token table could use a transaction to mark consumption and record history, with more rows and cleanup.

### Real-World Scenario

Two identical reset form submissions reach the server seconds apart.

### Follow-up Questions

What about overlapping token issuance?

Define whether the newest issuance supersedes earlier URLs and handle that in storage.

### Interview-Ready Answer

The update checks validity and clears the token at the same time, so successful consumption changes what later requests can match.

---

<a id="a30"></a>

## A30

### Question

Why should a SQL schema review include handwritten procedures and Hangfire objects?

### Difficulty

Advanced

### Concept

An ORM model represents only the shapes its context maps.

### Detailed Answer

DbContext relationships and indexes document app entities. Admin actions invoke named SQL procedures, and Hangfire has separate persistence and locking objects. Deployment can have the correct EF model yet fail a procedure call or job bootstrap.

### Project Implementation

LifeLinkDbContext, AdminRepository and Program show three distinct schema concerns. The deployment ref includes an EF baseline and SQL export.

### Source Code Reference

[LifeLink.Infrastructure/Data/LifeLinkDbContext.cs](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs) · [LifeLink.Infrastructure/Repositories/AdminRepository.cs](../LifeLink.Infrastructure/Repositories/AdminRepository.cs) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md)

### Why This Approach?

Schema inventory should reflect runtime dependencies and permission needs.

### Alternatives

Automated schema checks can assert essential tables, indexes and procedures. Broader schema comparison tools help migration review.

### Real-World Scenario

New hosting returns city lists but admin statistics raise a SQL error.

### Follow-up Questions

What would you verify first?

Required procedure existence, permissions and deployed schema version.

### Interview-Ready Answer

I review application tables, required procedures and Hangfire storage as separate dependencies.

---

<a id="a31"></a>

## A31

### Question

Why is the transaction opened in an application orchestration path?

### Difficulty

Advanced

### Concept

Transaction scope should follow the business invariant it protects.

### Detailed Answer

A repository knows how a single entity is loaded or saved. A use case knows whether request, donor and donation updates must commit as a unit. Opening the unit of work around those decisions protects the whole invariant rather than individual writes.

### Project Implementation

DonationService and BloodRequestService pass workflow delegates to ExecuteInTransactionAsync.

### Source Code Reference

[LifeLink.Application/Services/DonationService.cs](../LifeLink.Application/Services/DonationService.cs#L163) · [LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L291) · [LifeLink.Infrastructure/Repositories/UnitOfWork.cs](../LifeLink.Infrastructure/Repositories/UnitOfWork.cs)

### Why This Approach?

The boundary follows a business command and allows multiple repositories to share context.

### Alternatives

A command pipeline can provide a transaction convention. It needs opt-outs for external calls and read-only work.

### Real-World Scenario

Confirming a donation must record completion and update progress together.

### Follow-up Questions

Where should external sending happen?

After commit or through durable publication intent, depending on the workflow.

### Interview-Ready Answer

The service coordinates the aggregate updates and repositories participate in the same transaction.

---

<a id="a32"></a>

## A32

### Question

How would you inspect potential deadlocks between invitation and response operations?

### Difficulty

Expert

### Concept

Deadlock risk appears when transactions acquire shared resources in inconsistent order.

### Detailed Answer

List each operation’s request, invitation, response and donor locks in acquisition order, then compare overlapping paths. Capture actual deadlock graphs with synthetic concurrent SQL tests. Adopt consistent lock order or narrow contention scope if evidence warrants a change.

### Project Implementation

Response acceptance, invitation acceptance and confirmation acquire overlapping records through their services and repositories.

### Source Code Reference

[LifeLink.Application/Services/RequestResponseService.cs](../LifeLink.Application/Services/RequestResponseService.cs#L199) · [LifeLink.Application/Services/DonorInvitationService.cs](../LifeLink.Application/Services/DonorInvitationService.cs#L204) · [LifeLink.Application/Services/DonationService.cs](../LifeLink.Application/Services/DonationService.cs#L175) · [LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs](../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs) · [LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs](../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs#L197) · [LifeLink.Infrastructure/Repositories/DonorInvitationRepository.cs](../LifeLink.Infrastructure/Repositories/DonorInvitationRepository.cs)

### Why This Approach?

A lock-order review catches design risk. Real execution plans and locks establish whether it occurs.

### Alternatives

A dedicated reservation row can simplify shared contention keys. Optimistic concurrency can change retry and conflict behavior.

### Real-World Scenario

Two workflows touch the same donor and related request at once.

### Follow-up Questions

How should deadlock retries work?

Retry the full idempotent command with bounded backoff and verify outcome before repeating side effects.

### Interview-Ready Answer

I’d map lock order and use SQL Server deadlock evidence before changing transaction design.

---

<a id="a33"></a>

## A33

### Question

Which responsibilities sit in domain models versus services?

### Difficulty

Advanced

### Concept

An entity enforces local invariants while a service coordinates cross-entity state and I/O.

### Detailed Answer

Transitions that only need a request or response belong close to the entity. Checking actor identity, loading related rows and publishing notifications need application orchestration. Separating those keeps state logic testable without an infrastructure process.

### Project Implementation

BloodRequest and RequestResponse expose transitions. BloodRequestService and RequestResponseService enforce workflow coordination.

### Source Code Reference

[LifeLink.Domain/Entities/BloodRequest.cs](../LifeLink.Domain/Entities/BloodRequest.cs) · [LifeLink.Domain/Entities/RequestResponse.cs](../LifeLink.Domain/Entities/RequestResponse.cs) · [LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs) · [LifeLink.Application/Services/RequestResponseService.cs](../LifeLink.Application/Services/RequestResponseService.cs) · [LifeLink.Tests/Domain/BloodRequestTests.cs](../LifeLink.Tests/Domain/BloodRequestTests.cs)

### Why This Approach?

Local rules can be evaluated in plain unit tests, and dependencies remain explicit for orchestration.

### Alternatives

A fully anemic model centralizes orchestration but can duplicate transitions. A richer aggregate reduces duplication at the cost of larger invariants.

### Real-World Scenario

Cancelling a request needs both local state checks and related participant effects.

### Follow-up Questions

Can all invariants be methods on an entity?

Rules that require committed database state need a cross-entity consistency strategy.

### Interview-Ready Answer

The domain owns valid transitions, while services load context, enforce ownership and coordinate persistence and events.

---

<a id="a34"></a>

## A34

### Question

What role do domain-to-persistence mappers play?

### Difficulty

Advanced

### Concept

Mapping separates storage representation from workflow concepts.

### Detailed Answer

EF entities carry database-facing columns and associations. Domain models express transitions and behavior without requiring the database representation everywhere. Mapper round-trip assumptions matter for enums, legacy values and nullability.

### Project Implementation

Infrastructure mapping is used by request, donation and response repositories. Mapper tests cover selected conversions.

### Source Code Reference

[LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs](../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs) · [LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs](../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs) · [LifeLink.Infrastructure/Repositories/DonationRepository.cs](../LifeLink.Infrastructure/Repositories/DonationRepository.cs) · [LifeLink.Tests/LifeLink.Tests.csproj](../LifeLink.Tests/LifeLink.Tests.csproj)

### Why This Approach?

The separation makes workflow objects easier to test and avoids exposing EF shape as the service contract.

### Alternatives

Mapping domain types directly with EF reduces duplicate types but couples persistence conventions to the domain.

### Real-World Scenario

An enum changes in C# while a database column still contains older string values.

### Follow-up Questions

What test would you add?

Round-trip supported legacy states and assert failure or migration behavior for unexpected values.

### Interview-Ready Answer

Mappers translate database representation into explicit domain states. I verify the translations and legacy compatibility.

---

<a id="a35"></a>

## A35

### Question

Why is one model adapter contract per AI workflow useful?

### Difficulty

Advanced

### Concept

Different use cases can share transport while requiring different response contracts.

### Detailed Answer

Request extraction expects structured form data. Donor assistance expects either a tool decision or final answer, with server-managed scope. A single generic response would blur validation and failure behavior.

### Project Implementation

Program registers IBloodRequestAIService with OllamaAIProvider and IDonorAgentProvider with OllamaDonorAgentProvider.

### Source Code Reference

[LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Infrastructure/AI/OllamaAIProvider.cs](../LifeLink.Infrastructure/AI/OllamaAIProvider.cs) · [LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs](../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs) · [LifeLink.Application/Services/DonorAgentService.cs](../LifeLink.Application/Services/DonorAgentService.cs)

### Why This Approach?

Typed boundaries keep calling code focused and make substitution possible without merging workflow responsibilities.

### Alternatives

A shared internal Ollama transport client could remove request duplication. A generic API contract would need explicit per-use-case validation.

### Real-World Scenario

One provider starts returning a shape only the donor workflow understands.

### Follow-up Questions

How would you share code safely?

Extract HTTP request mechanics while preserving distinct result validation at each adapter.

### Interview-Ready Answer

I would reuse transport details, while the two contracts keep independent parsing and business behavior.

---

<a id="a36"></a>

## A36

### Question

When would an outbox be preferable to directly enqueueing Hangfire jobs?

### Difficulty

Expert

### Concept

The dual-write problem appears when state and message publication resolve independently.

### Detailed Answer

Writing the request and an outbox record within one SQL transaction creates a durable publication intent. A worker can claim, retry and record dispatch status. It still needs recipient or message deduplication because delivery can repeat.

### Project Implementation

CreateBloodRequestAsync persists then schedules. The stated outbox is a proposed evolution.

### Source Code Reference

[LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L143) · [LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs](../LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs) · [LifeLink.Infrastructure/Repositories/UnitOfWork.cs](../LifeLink.Infrastructure/Repositories/UnitOfWork.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs)

### Why This Approach?

It narrows the lost-enqueue window at the cost of a new queue-like table and monitoring.

### Alternatives

A periodic reconciliation scan is easier to add but needs a gap-detection rule and can delay delivery.

### Real-World Scenario

A failure occurs after saving a request but before enqueuing outreach.

### Follow-up Questions

Do you need a broker for the outbox?

A SQL-backed dispatcher can suffice for the current architecture.

### Interview-Ready Answer

An outbox would make request state and the intent to enqueue atomic, while retry remains an explicit operational concern.

---

<a id="a37"></a>

## A37

### Question

When would you extract Hangfire into a separate process?

### Difficulty

Advanced

### Concept

Independent workloads can justify separate deployment and resource budgets.

### Detailed Answer

Background recipients and periodic sweeps can compete with API instances for CPU, SQL connections and startup resources. A worker process could scale deliberately while retaining shared modules and SQL storage. Measure queue age and interactive latency before choosing.

### Project Implementation

Program hosts the worker and recurring registration in the API. The background job types form extraction points.

### Source Code Reference

[LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs)

### Why This Approach?

Separating worker capacity can protect request latency and allow independent restarts.

### Alternatives

Tune worker count and SQL queries first if contention is limited. A separate process adds deployment and health management.

### Real-World Scenario

Periodic expiry briefly saturates the database connection pool.

### Follow-up Questions

Which metrics justify splitting?

Queue lag, SQL connection pressure, worker CPU and API latency at consistent traffic levels.

### Interview-Ready Answer

I would measure interference first, then separate workers if job load needs its own capacity and release cycle.

---

<a id="a38"></a>

## A38

### Question

Why is net new service decomposition not the first scaling change here?

### Difficulty

Advanced

### Concept

Independent deployability is valuable when paired with clear ownership and boundaries.

### Detailed Answer

Request progress depends on responses, invitations and donations crossing several tables. Splitting these services early trades local consistency for durable messaging, sagas and reconciliation. Start with observed read or worker bottlenecks.

### Project Implementation

DonationService and BloodRequestService use shared SQL units of work and lock common records.

### Source Code Reference

[LifeLink.Application/Services/DonationService.cs](../LifeLink.Application/Services/DonationService.cs) · [LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs) · [LifeLink.Infrastructure/Repositories/UnitOfWork.cs](../LifeLink.Infrastructure/Repositories/UnitOfWork.cs) · [LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs](../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs)

### Why This Approach?

Keep the most consistency-sensitive operations local while creating scaling seams where the work is independent.

### Alternatives

A separate search read model can be scaled independently with eventual consistency, while confirmation stays in the transactional core.

### Real-World Scenario

Matching traffic grows much faster than confirmation traffic.

### Follow-up Questions

What architecture artifact would you add?

Write an ADR with evidence, options, costs and rollback triggers.

### Interview-Ready Answer

I’d let scaling evidence drive extraction and keep strongly coupled confirmation invariants in one consistency boundary.

---

<a id="a39"></a>

## A39

### Question

How should readiness reflect startup ordering and dependencies?

### Difficulty

Advanced

### Concept

A process can be healthy yet unable to serve a class of traffic.

### Detailed Answer

Once serving, liveness covers the process and readiness includes SQL connectivity. Hangfire recurring registration uses SQL before the host begins serving, so a bootstrap failure may keep both routes unavailable. Observability during startup is therefore separate from steady-state probes.

### Project Implementation

Program registers recurring work before app.Run. HealthCheckEndpointExtensions and SqlServerHealthCheck define the probe scopes.

### Source Code Reference

[LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Api/Health/HealthCheckEndpointExtensions.cs](../LifeLink.Api/Health/HealthCheckEndpointExtensions.cs) · [LifeLink.Api/Health/SqlServerHealthCheck.cs](../LifeLink.Api/Health/SqlServerHealthCheck.cs)

### Why This Approach?

Matching probes to traffic needs prevents routing to unusable instances while preserving useful restart behavior.

### Alternatives

Move worker bootstrap out of API startup or use a staged initialization state when the deployment warrants it.

### Real-World Scenario

Azure starts an instance while SQL networking is misconfigured.

### Follow-up Questions

Can readiness prove Ollama works?

The current readiness composition checks SQL and self, not all integrations.

### Interview-Ready Answer

I distinguish host startup, steady-state health and optional integration readiness when diagnosing failures.

---

<a id="a40"></a>

## A40

### Question

What actually bounds a donor agent request?

### Difficulty

Advanced

### Concept

Agent loops need iteration, I/O and context limits to keep cost and latency predictable.

### Detailed Answer

DonorAgentService permits at most five decision-loop iterations. It carries user and tool messages, rejects unknown tools and avoids duplicate execution. This is a loop bound, which is different from request latency or token-budget guarantees.

### Project Implementation

DonorAgentService.ProcessMessageAsync defines MaxToolCalls and validates decisions. The typed provider performs model HTTP calls.

### Source Code Reference

[LifeLink.Application/Services/DonorAgentService.cs](../LifeLink.Application/Services/DonorAgentService.cs) · [LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs](../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs) · [LifeLink.Infrastructure/AI/OllamaSettings.cs](../LifeLink.Infrastructure/AI/OllamaSettings.cs)

### Why This Approach?

A finite loop and allowlist control escalation paths and repeated tool work.

### Alternatives

A single deterministic tool selection reduces model latency. Multi-step planning can increase flexibility with explicit budgets.

### Real-World Scenario

The model repeatedly asks for the same availability tool.

### Follow-up Questions

Can five iterations guarantee acceptable latency?

No. Measure provider latency and separately set deadlines and input limits.

### Interview-Ready Answer

The service bounds decision iterations and capabilities, and provider latency still needs its own operational limit.

---

<a id="a41"></a>

## A41

### Question

How does the agent prevent answering some personal questions without data?

### Difficulty

Advanced

### Concept

Deterministic policy can require retrieval before accepting a model-generated answer.

### Detailed Answer

The service selects mandatory tools for recognized patterns and rejects a final response while a required call is missing. For other personal-data questions, it can request a tool decision if no data was retrieved. This improves grounding along coded paths without proving every answer is factual.

### Project Implementation

GetRequiredTools and RequiresPersonalDataLookup steer ProcessMessageAsync before a final answer is returned.

### Source Code Reference

[LifeLink.Application/Services/DonorAgentService.cs](../LifeLink.Application/Services/DonorAgentService.cs) · [LifeLink.Application/Services/DonorAgentToolService.cs](../LifeLink.Application/Services/DonorAgentToolService.cs)

### Why This Approach?

Server-managed checks give stronger guarantees than prompt wording alone.

### Alternatives

A full intent classifier could map more phrasing, with additional evaluation and maintenance. Deterministic categories are easier to test.

### Real-World Scenario

A donor asks if they have a pending invitation and the model initially guesses.

### Follow-up Questions

What gap remains?

A heuristic may miss unfamiliar phrasing, and the final text can still misinterpret retrieved facts.

### Interview-Ready Answer

The application insists on required reads for recognized questions before returning a final message.

---

<a id="a42"></a>

## A42

### Question

Why does the model lack authority to supply the donor ID?

### Difficulty

Expert

### Concept

The authenticated principal is the trusted source of actor identity.

### Detailed Answer

Controller code passes the principal-derived identity when invoking the application agent. The tool registry accepts that server-owned value, and queries use it to load the current donor’s records. A tool name from the model never determines which user is authenticated.

### Project Implementation

DonorAIController obtains the ID and DonorAgentToolService receives donorUserId from orchestration.

### Source Code Reference

[LifeLink.Api/Controllers/DonorAIController.cs](../LifeLink.Api/Controllers/DonorAIController.cs) · [LifeLink.Application/Services/DonorAgentService.cs](../LifeLink.Application/Services/DonorAgentService.cs) · [LifeLink.Application/Services/DonorAgentToolService.cs](../LifeLink.Application/Services/DonorAgentToolService.cs)

### Why This Approach?

Privilege boundaries remain deterministic when the model misunderstands input or receives adversarial text.

### Alternatives

Tool calls could accept a target ID for administrators only, with an explicit authorization policy and audit requirements.

### Real-World Scenario

A conversation refers to another donor’s invitations.

### Follow-up Questions

What should be asserted in tests?

Tool results remain scoped to the signed-in principal and foreign IDs are never used for selection.

### Interview-Ready Answer

The model chooses from read capabilities. The authenticated request supplies the identity used to execute them.

---

<a id="a43"></a>

## A43

### Question

How should malformed structured extraction be handled?

### Difficulty

Advanced

### Concept

External JSON is untrusted input that must satisfy local parsing and domain contracts.

### Detailed Answer

A model can return prose, wrong JSON types or values unsupported by LifeLink. Constrain output, parse within the provider and route user-facing error states without storing partial requests. Regular creation still applies business validation to submitted fields.

### Project Implementation

The extraction provider parses the model response and BloodRequestAIController exposes it to the request form.

### Source Code Reference

[LifeLink.Infrastructure/AI/OllamaAIProvider.cs](../LifeLink.Infrastructure/AI/OllamaAIProvider.cs) · [LifeLink.Api/Controllers/BloodRequestAIController.cs](../LifeLink.Api/Controllers/BloodRequestAIController.cs) · [LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx](../LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx) · [LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs)

### Why This Approach?

Typed parsing and human review prevent draft-generation errors from becoming persisted requests.

### Alternatives

Structured output schemas can improve consistency but need local validation and deterministic fallbacks.

### Real-World Scenario

A synthetic prompt yields an urgency value the domain does not recognize.

### Follow-up Questions

Should the model’s confidence be treated as validation?

Validate local types and rules independently.

### Interview-Ready Answer

I treat the extraction as an untrusted draft, parse it, show it for review, and validate again on submission.

---

<a id="a44"></a>

## A44

### Question

What configuration evidence proves Ollama is integrated without proving a hosted model exists?

### Difficulty

Advanced

### Concept

Runtime wiring plus invocation establishes implementation. Operational availability needs live evidence.

### Detailed Answer

Two typed HTTP client registrations resolve Ollama adapters which issue requests and process responses. Base address and model selection are configuration-dependent. A production API cannot rely on a developer-local model being reachable by default.

### Project Implementation

Compare OllamaSettings and both providers with Program registration and deployment notes.

### Source Code Reference

[LifeLink.Infrastructure/AI/OllamaSettings.cs](../LifeLink.Infrastructure/AI/OllamaSettings.cs) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Infrastructure/AI/OllamaAIProvider.cs](../LifeLink.Infrastructure/AI/OllamaAIProvider.cs) · [LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs](../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs) · [archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md)

### Why This Approach?

Separating implementation from runtime availability makes deployment discussions accurate.

### Alternatives

A self-managed service or approved managed deployment changes latency, monitoring and data-governance responsibilities.

### Real-World Scenario

Ollama features run locally while a cloud API returns provider failures.

### Follow-up Questions

What would you verify?

Effective config, DNS/reachability, model availability and sanitized provider logs.

### Interview-Ready Answer

The code invokes Ollama through real adapters. I would verify a reachable model for each environment before claiming it works there.

---

<a id="a45"></a>

## A45

### Question

What risks remain after validating tool names and limiting agent steps?

### Difficulty

Expert

### Concept

A narrow capability boundary protects actions while output reasoning can still fail.

### Detailed Answer

Allowlisted reads keep arbitrary commands and write operations outside the tool contract. Retrieved fields can still be sensitive, final answers can misstate them, and long prompts can pressure latency or cost. Apply data minimization, explicit deadlines and synthetic policy evaluations.

### Project Implementation

The orchestration validates allowed names and sends read results to the provider. The tool service selects result shapes.

### Source Code Reference

[LifeLink.Application/Services/DonorAgentService.cs](../LifeLink.Application/Services/DonorAgentService.cs) · [LifeLink.Application/Services/DonorAgentToolService.cs](../LifeLink.Application/Services/DonorAgentToolService.cs) · [LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs](../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs)

### Why This Approach?

Containment and quality controls address separate problems and can be measured independently.

### Alternatives

Use deterministic summaries for high-sensitivity data or use a model only to classify intent.

### Real-World Scenario

A tool returns two statuses and the model incorrectly explains one.

### Follow-up Questions

What would you log?

Tool identifiers, timing and failure classes, with no prompts or personal fields by default.

### Interview-Ready Answer

The tool boundary constrains what can run. I would still evaluate output accuracy, minimize payloads and monitor latency.

---

<a id="a46"></a>

## A46

### Question

How does request-scoped conversation state affect model behavior?

### Difficulty

Advanced

### Concept

A conversation can live in one API call, browser memory or persistent server history.

### Detailed Answer

The agent service initializes its message list for each processing call and adds model and tool messages while deciding. The UI can show previous messages in React state, which does not establish server-side cross-request memory. No persistent conversation store is evidenced.

### Project Implementation

ProcessMessageAsync constructs its own message list. DonorAIAssistant.jsx manages UI messages.

### Source Code Reference

[LifeLink.Application/Services/DonorAgentService.cs](../LifeLink.Application/Services/DonorAgentService.cs) · [LifeLink.Client/src/features/donorAgent/components/DonorAIAssistant.jsx](../LifeLink.Client/src/features/donorAgent/components/DonorAIAssistant.jsx) · [LifeLink.Infrastructure/Data/LifeLinkDbContext.cs](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs)

### Why This Approach?

Request scope reduces retention and simplifies authorization but can make follow-up references ambiguous.

### Alternatives

A session history store can improve context and needs access control, expiry and redaction.

### Real-World Scenario

The donor asks a follow-up using only “that one” after a previous answer.

### Follow-up Questions

How would you verify message history?

Inspect the request DTO and provider message list across two synthetic calls.

### Interview-Ready Answer

The agent maintains context inside one request. UI history and persistent model memory are separate features.

---

<a id="a47"></a>

## A47

### Question

When would a deterministic workflow assistant be preferable to an LLM?

### Difficulty

Advanced

### Concept

A decision workflow can be predictable when inputs and supported intents are bounded.

### Detailed Answer

When a donor asks for known status or consequences, an explicit tool and rule-based summary may give lower latency and easier verification. The LLM is useful when wording is diverse and the answer can be grounded with uncertainty handling.

### Project Implementation

ChatbotService handles known intents. DonorAgentService uses tools and a model for richer language.

### Source Code Reference

[LifeLink.Application/Services/ChatbotService.cs](../LifeLink.Application/Services/ChatbotService.cs) · [LifeLink.Application/Services/DonorAgentService.cs](../LifeLink.Application/Services/DonorAgentService.cs) · [LifeLink.Application/Services/DonorAgentToolService.cs](../LifeLink.Application/Services/DonorAgentToolService.cs)

### Why This Approach?

Choose the simplest reliable way to answer the useful question with an auditable result.

### Alternatives

A hybrid router can keep common role/status queries deterministic and route ambiguous requests to the model.

### Real-World Scenario

A user only needs the next eligible donation date.

### Follow-up Questions

What would justify an LLM?

Better task completion on natural language without unacceptable latency or factual errors.

### Interview-Ready Answer

I would keep predictable status answers deterministic and use the model where language flexibility earns its cost.

---

<a id="a48"></a>

## A48

### Question

How would you add a model timeout and user-facing fallback without breaking donor actions?

### Difficulty

Expert

### Concept

An optional dependency should fail independently of the core write workflow.

### Detailed Answer

Set a bounded time budget, propagate cancellation, and distinguish provider unavailability from invalid input. Show a fallback message and keep the ordinary donor dashboard actions available. Record timing and error classes without personal content.

### Project Implementation

AI controller/provider calls are separate from invitation, response and donation actions. The browser uses a separate assistant feature.

### Source Code Reference

[LifeLink.Api/Controllers/DonorAIController.cs](../LifeLink.Api/Controllers/DonorAIController.cs) · [LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs](../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs) · [LifeLink.Client/src/features/donorAgent/components/DonorAIAssistant.jsx](../LifeLink.Client/src/features/donorAgent/components/DonorAIAssistant.jsx) · [LifeLink.Api/Controllers/DonorInvitationsController.cs](../LifeLink.Api/Controllers/DonorInvitationsController.cs) · [LifeLink.Api/Controllers/DonationsController.cs](../LifeLink.Api/Controllers/DonationsController.cs)

### Why This Approach?

The assistant is a convenience path, so degraded AI should not block the essential workflow.

### Alternatives

Async model requests can improve resilience for long work but require progress UX and stale data handling.

### Real-World Scenario

The model runs slowly while the donor is trying to respond to an invitation.

### Follow-up Questions

What load should be tested?

Compare dashboard latency with slow AI requests and assess per-instance resource contention.

### Interview-Ready Answer

I’d isolate AI timeouts and preserve the regular dashboard workflow as the reliable fallback.

---

<a id="a49"></a>

## A49

### Question

Why would an AI feature need explicit data retention decisions despite local hosting?

### Difficulty

Advanced

### Concept

Hosting location and data lifecycle are different controls.

### Detailed Answer

A local or private endpoint can still process and log identifiers, location and workflow data. Decide which tool fields are sent, what inference logs retain, whether users are informed and who can access them. Do not infer audit logging from an unused mapping.

### Project Implementation

Tool result projection is application-owned. AIInteractionLogs exists in the SQL model without an observed active writer.

### Source Code Reference

[LifeLink.Application/Services/DonorAgentToolService.cs](../LifeLink.Application/Services/DonorAgentToolService.cs) · [LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs](../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs) · [LifeLink.Infrastructure/Data/LifeLinkDbContext.cs](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs#L33)

### Why This Approach?

Privacy depends on actual data flows and retention practices, even when the model infrastructure is self-hosted.

### Alternatives

Redact outputs or use deterministic responses for sensitive records. A private model requires explicit access and monitoring controls.

### Real-World Scenario

A tool sends invitation data to a self-managed model endpoint.

### Follow-up Questions

Does the AI log table prove input retention?

Only mapping is evidenced. Confirm the writers and model logs separately.

### Interview-Ready Answer

I trace the fields sent to the model and verify retention instead of assuming local hosting solves it.

---

<a id="a50"></a>

## A50

### Question

How would you design a test that actually exercises the donor lock?

### Difficulty

Expert

### Concept

A concurrency test needs competing actors and the intended isolation engine.

### Detailed Answer

Use a disposable SQL Server database with a schema and constraints equivalent to the binding. Coordinate two simultaneous commands through independent scopes and DbContexts and assert only one active commitment remains. Retain outcomes, isolation and lock diagnostics.

### Project Implementation

The response and invitation services call LockDonorForCommitmentAsync. Existing unit tests cover logical guards, not SQL lock behavior.

### Source Code Reference

[LifeLink.Application/Services/RequestResponseService.cs](../LifeLink.Application/Services/RequestResponseService.cs#L257) · [LifeLink.Application/Services/DonorInvitationService.cs](../LifeLink.Application/Services/DonorInvitationService.cs#L253) · [LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs](../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs#L197) · [LifeLink.Tests/Services/RequestResponseServiceTests.cs](../LifeLink.Tests/Services/RequestResponseServiceTests.cs) · [archive/TESTING_AND_QUALITY.md](archive/TESTING_AND_QUALITY.md)

### Why This Approach?

Moq can prove call sequencing and state decisions, but cannot reproduce SQL lock scheduling.

### Alternatives

A stress harness finds timing-sensitive failures for many actors at higher test cost. A deterministic barrier makes a smaller integration test easier to reproduce.

### Real-World Scenario

Two users attempt competing acceptances at the same moment.

### Follow-up Questions

What counts as passing?

State has one valid commitment and both commands return expected success or conflict outputs.

### Interview-Ready Answer

I’d test independent real SQL transactions competing on the same donor and assert the persisted invariant.

---

<a id="a51"></a>

## A51

### Question

Why does an explicit SQLite test identity help check the reviewed-donor contract?

### Difficulty

Advanced

### Concept

Test authentication isolates routing and authorization decisions from token issuance.

### Detailed Answer

The fixture creates synthetic roles so it can assert 401 without a principal and 403 for authenticated non-admin callers. It verifies the same controller role restriction at the HTTP boundary but bypasses production cookie handling and JWT validation.

### Project Implementation

ReviewedDonorsTests uses a synthetic TestAuthenticationHandler and SQLite DbContext.

### Source Code Reference

[LifeLink.Tests/Api/ReviewedDonorsTests.cs](../LifeLink.Tests/Api/ReviewedDonorsTests.cs#L124) · [LifeLink.Api/Controllers/ReviewedDonorsController.cs](../LifeLink.Api/Controllers/ReviewedDonorsController.cs) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs)

### Why This Approach?

Synthetic claims make authorization checks fast and focused without external auth or databases.

### Alternatives

A separate browser or full auth integration suite can issue real tokens and test cookie or proxy behavior.

### Real-World Scenario

A role attribute is removed from the reviewed-donor controller.

### Follow-up Questions

What would this test catch?

Non-admin synthetic roles would stop receiving the intended denial.

### Interview-Ready Answer

The fixture proves the route makes the right access decision for supplied identities. A separate suite would test real sessions.

---

<a id="a52"></a>

## A52

### Question

How do you trace which code a deployment workflow is capable of shipping?

### Difficulty

Advanced

### Concept

Branch filters and workflow paths determine which source revisions can reach a target.

### Detailed Answer

Read the deploy branch and workflow triggers, then inspect that revision’s tree and project references. Compare the deployment ref to develop by SHA, especially for features absent from the deployment branch, and link artifacts back to that SHA.

### Project Implementation

The audit identifies the post-deployment reviewed-donor feature on develop and the workflow on deployment/azure-vercel.

### Source Code Reference

[archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md) · [LifeLink.Api/Controllers/ReviewedDonorsController.cs](../LifeLink.Api/Controllers/ReviewedDonorsController.cs) · [LifeLink.Tests/Api/ReviewedDonorsTests.cs](../LifeLink.Tests/Api/ReviewedDonorsTests.cs) · [LifeLink.slnx](../LifeLink.slnx)

### Why This Approach?

Source and release branches can evolve independently and feature presence is a per-revision fact.

### Alternatives

Promoting a single artifact across environments or enforcing trunk parity can reduce drift.

### Real-World Scenario

The deployed admin dashboard lacks a tab that exists locally.

### Follow-up Questions

What proves what is deployed now?

A verified deployment record with its artifact SHA and a controlled route check.

### Interview-Ready Answer

I compare the deployed SHA with the development head and use the workflow configuration to understand the release boundary.

---

<a id="a53"></a>

## A53

### Question

Which evidence would prove the same-origin deployment fix worked?

### Difficulty

Advanced

### Concept

A fix requires an observation of the previously failing behavior under representative conditions.

### Detailed Answer

Compare authenticated requests before and after routing through the frontend origin in a browser that enforces relevant cookie policy. Check that login sets the cookie, the following API request sends it successfully, and the hub negotiates across the rewrites. Record sanitized evidence and deployment SHA.

### Project Implementation

The proxy commit and vercel.json establish configuration. The audit records the guide's observation as author-reported, not current deployment proof.

### Source Code Reference

[archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md) · [LifeLink.Client/src/core/api/apiClient.js](../LifeLink.Client/src/core/api/apiClient.js) · [LifeLink.Client/src/core/signalr/notificationService.js](../LifeLink.Client/src/core/signalr/notificationService.js) · [LifeLink.Api/Controllers/AuthController.cs](../LifeLink.Api/Controllers/AuthController.cs)

### Why This Approach?

A browser-level test verifies integration boundaries that build and unit tests do not cover.

### Alternatives

A custom shared domain or single-origin hosting can offer similar browser behavior with different provider configuration.

### Real-World Scenario

Login works in one browser and fails after initial success in another.

### Follow-up Questions

Does a 200 from cities prove the auth fix?

The public city route proves reachability, while auth requires a protected follow-up call.

### Interview-Ready Answer

I would verify the exact protected follow-up and hub behavior through the deployed frontend origin.

---

<a id="a54"></a>

## A54

### Question

How would you release a schema change alongside a new backend feature?

### Difficulty

Expert

### Concept

Expand-and-contract migrations keep old and new application versions interoperable during rollout.

### Detailed Answer

Plan an additive schema change first, verify backups and existing data, then deploy code capable of reading the transitional schema. Confirm behavior from the exact artifact before removing old fields or constraints. Record rollback limitations when data is transformed.

### Project Implementation

The deployment branch contains a baseline migration but its API job has no migration step. Repositories depend on SQL schema and stored procedures.

### Source Code Reference

[archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md) · [LifeLink.Infrastructure/Data/LifeLinkDbContext.cs](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs) · [LifeLink.Infrastructure/Repositories/AdminRepository.cs](../LifeLink.Infrastructure/Repositories/AdminRepository.cs)

### Why This Approach?

Separating change phases reduces deployment coupling and preserves a rollback option.

### Alternatives

A short scheduled maintenance window allows coordinated cutover where back-compatibility is difficult.

### Real-World Scenario

A new invitation field must support existing rows and an older API instance during rollout.

### Follow-up Questions

What if an existing Azure schema already contains the new field?

Compare schemas and migration history and decide the baseline with an authorized migration process.

### Interview-Ready Answer

I would introduce backward-compatible schema first, verify the release, then contract once the older code is gone.

---

<a id="a55"></a>

## A55

### Question

Why is the current release authentication mechanism worth reviewing?

### Difficulty

Advanced

### Concept

CI credentials should have limited scope, lifetime and auditability.

### Detailed Answer

The deployment YAML references a publish-profile secret. Management should verify its target scope, rotation and access controls. An identity-based deployment could use short-lived credentials if the hosting and governance setup supports it.

### Project Implementation

Inspect deployment/azure-vercel:.github/workflows/deploy-api.yml; the audit documents the secret reference without its value.

### Source Code Reference

[archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md)

### Why This Approach?

The security of the pipeline depends on who can trigger it and what the deployment credential can do.

### Alternatives

OIDC workload identity avoids long-lived deployment credentials but requires cloud IAM and trust configuration.

### Real-World Scenario

A team wants to restrict deployments to approved branches and environments.

### Follow-up Questions

Does contents-read permission limit the Azure secret?

GitHub token permissions and cloud credential scope are independent.

### Interview-Ready Answer

I verify the release credential’s scope and use explicit secret handling, with OIDC as a potential hardening step.

---

<a id="a56"></a>

## A56

### Question

How would you reproduce the prior audit's test results responsibly?

### Difficulty

Advanced

### Concept

Repeatability requires exact revision, runtime, execution scope and retained artifacts.

### Detailed Answer

Use the pinned .NET SDK and a clean workspace, run the suite after dependencies restore and retain TRX and coverage output. Specify whether SQLite and real SQL fixtures are authorized. The prior attempt timed out before any verdicts.

### Project Implementation

global.json pins the SDK. Tests project references xUnit and coverlet. The quality audit records frontend build, lint and test limits.

### Source Code Reference

[global.json](../global.json) · [LifeLink.Tests/LifeLink.Tests.csproj](../LifeLink.Tests/LifeLink.Tests.csproj) · [archive/TESTING_AND_QUALITY.md](archive/TESTING_AND_QUALITY.md)

### Why This Approach?

Separating fixture setup and runner errors avoids misreporting harness failures as failing business tests.

### Alternatives

A hosted CI runner may supply more stable resources; an isolated local run supports fast diagnosis and repeatability.

### Real-World Scenario

The testhost fails to connect within its timeout.

### Follow-up Questions

How do you report it?

Report the aborted run and zero executed, with pass rate and coverage unmeasured.

### Interview-Ready Answer

I would repeat from the same SHA and retain the actual test artifacts before assigning pass counts.

---

<a id="a57"></a>

## A57

### Question

What is the minimal useful smoke test sequence for this deployment?

### Difficulty

Advanced

### Concept

A smoke test should traverse the paths that otherwise fail independently.

### Detailed Answer

Check browser storefront and SPA deep link, API liveness/readiness, a cheap public route and one protected read using a synthetic role. Confirm hub negotiation and only test job or write workflows with authorization in a controlled environment. Retain SHA and environment.

### Project Implementation

Vercel rewrites, health endpoints, cities and auth/session sources provide test entry points.

### Source Code Reference

[archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md) · [LifeLink.Api/Health/HealthCheckEndpointExtensions.cs](../LifeLink.Api/Health/HealthCheckEndpointExtensions.cs) · [LifeLink.Api/Controllers/CitiesController.cs](../LifeLink.Api/Controllers/CitiesController.cs) · [LifeLink.Api/Controllers/AuthController.cs](../LifeLink.Api/Controllers/AuthController.cs) · [LifeLink.Api/Hubs/NotificationHub.cs](../LifeLink.Api/Hubs/NotificationHub.cs)

### Why This Approach?

Layered checks localize failure to static hosting, proxy, SQL readiness or authentication.

### Alternatives

A full E2E suite adds coverage but should complement fast release smoke checks rather than slow every rollout.

### Real-World Scenario

A release serves the home page while direct dashboard routing fails.

### Follow-up Questions

Where would you look?

Check the Vercel fallback and verify the fetched static versus API paths.

### Interview-Ready Answer

I check static routing, API and SQL readiness, then a protected browser path and SignalR negotiation.

---

<a id="a58"></a>

## A58

### Question

How can a Git-based release process lose a reviewed feature despite successful CI?

### Difficulty

Advanced

### Concept

A passing pipeline only validates the tree it actually executes.

### Detailed Answer

The deployment workflow can run successfully on a branch that lacks a feature merged to develop. Fix the release selection or reconcile commits after reviewing scope, and verify the artifact commit before interpreting endpoint behavior.

### Project Implementation

The dashboard feature and its fixture exist on develop but are absent from the audited deployment ref.

### Source Code Reference

[archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md) · [LifeLink.Client/src/features/admin/components/ReviewedDonors.jsx](../LifeLink.Client/src/features/admin/components/ReviewedDonors.jsx) · [LifeLink.Tests/Api/ReviewedDonorsTests.cs](../LifeLink.Tests/Api/ReviewedDonorsTests.cs)

### Why This Approach?

Parity checks prevent branch drift from masquerading as a production bug.

### Alternatives

Promotion from a single immutable build reduces source drift. Cherry-picking may be reasonable for small releases but requires explicit tracking.

### Real-World Scenario

QA asks why a reviewed-donor endpoint never reaches the release environment.

### Follow-up Questions

Does the workflow target develop?

The audited deployment YAML targets the deployment branch for push triggers.

### Interview-Ready Answer

CI success says that the selected SHA passed. I verify whether that SHA contains the intended feature before release.

---

<a id="a59"></a>

## A59

### Question

What does the absence of Docker or IaC imply for reproducibility?

### Difficulty

Advanced

### Concept

Deployment reproducibility depends on versioned code and environment definitions.

### Detailed Answer

Repository evidence includes app configuration, a hosted workflow, SQL assets and Vercel rules. It does not establish a Docker image, Compose definition or Terraform/Bicep plan. Settings created through hosted dashboards need their own authorized record.

### Project Implementation

Use the deployment inventory and workflow plus package and SDK manifests.

### Source Code Reference

[archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md) · [global.json](../global.json) · [LifeLink.Client/package.json](../LifeLink.Client/package.json)

### Why This Approach?

Claims should distinguish scripted build steps from provider configuration established outside Git.

### Alternatives

IaC can establish repeatable infrastructure with state and secret management overhead. Containers can pin a runtime but add registry and image maintenance.

### Real-World Scenario

A new team member needs to recreate an environment for test.

### Follow-up Questions

What should be recorded first?

Runtime version, routing, database dependencies and sanitized environment key names.

### Interview-Ready Answer

The repo has versioned release plumbing, and I would add infrastructure definitions if environment recreation needs to be repeatable.

---

<a id="a60"></a>

## A60

### Question

How would you diagnose missing notifications when the request row exists?

### Difficulty

Advanced

### Concept

Observability should trace a workflow across enqueue, execution, persistence and delivery.

### Detailed Answer

Follow the request identifier through job creation, job status, eligibility, inbox insert and SignalR push. A missing job differs from a no-candidate result or a disconnected browser. Reproduce with synthetic users before changing production state.

### Project Implementation

BloodRequestService queues outreach, the job queries eligible donors, and SignalRNotificationService stores and publishes events.

### Source Code Reference

[LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L143) · [LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs](../LifeLink.Api/BackgroundJobs/HangfireBloodRequestNotificationScheduler.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs) · [LifeLink.Api/Services/SignalRNotificationService.cs](../LifeLink.Api/Services/SignalRNotificationService.cs) · [LifeLink.Infrastructure/Repositories/NotificationRepository.cs](../LifeLink.Infrastructure/Repositories/NotificationRepository.cs) · [LifeLink.Client/src/core/signalr/notificationService.js](../LifeLink.Client/src/core/signalr/notificationService.js)

### Why This Approach?

A stage-by-stage check avoids retrying an action that already wrote user-visible state.

### Alternatives

A correlation ID plus durable event ledger makes the same diagnosis faster and safer at scale.

### Real-World Scenario

A request appears in the UI but donors have no unread badge.

### Follow-up Questions

What if the inbox record exists?

Check query permissions, client fetch and live connection behavior.

### Interview-Ready Answer

I inspect evidence for each stage, then retry only the stage that needs recovery.

---

<a id="a61"></a>

## A61

### Question

What is the difference between a failing job and a failing recipient notification?

### Difficulty

Advanced

### Concept

Job-level exception behavior determines which partial failures are visible to the scheduler.

### Detailed Answer

Typical job-level failures can trigger Hangfire retries, while individual recipient failures caught inside the loop can be logged and allow the job to complete. Review persisted inbox rows and intended recipients to determine partial delivery.

### Project Implementation

BloodRequestDonorNotificationJob has an automatic retry attribute and per-recipient logging in its fan-out loop.

### Source Code Reference

[LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs) · [LifeLink.Api/Services/SignalRNotificationService.cs](../LifeLink.Api/Services/SignalRNotificationService.cs) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs)

### Why This Approach?

Continuing fan-out isolates one recipient failure, while recovery must be designed to detect missing deliveries.

### Alternatives

One job per recipient improves retry isolation but adds queue volume. A batch plus recipient ledger tracks partial outcomes.

### Real-World Scenario

One donor never receives a notification although the job is shown as complete.

### Follow-up Questions

Does a green job mean every intended recipient saw it?

Verify recipient persistence and client receipt separately.

### Interview-Ready Answer

I distinguish scheduler completion from recipient delivery and inspect the recipient-level events.

---

<a id="a62"></a>

## A62

### Question

What happens if an expiry reminder is marked sent before delivery fails?

### Difficulty

Expert

### Concept

An idempotency marker controls retries and can create a loss window depending on write ordering.

### Detailed Answer

Inspect the conditional mark operation, delivery call and exception handling. If the marker is committed before publication fails, a later scan can skip that reminder. A persisted reminder event or recoverable status can separate reservation from successful dispatch.

### Project Implementation

BloodRequestExpirationJob.TryMarkExpirationReminderSentAsync flow uses BloodRequestRepository and notification delivery.

### Source Code Reference

[LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs) · [LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs](../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs) · [LifeLink.Api/Services/SignalRNotificationService.cs](../LifeLink.Api/Services/SignalRNotificationService.cs)

### Why This Approach?

Conditional marks stop repeated reminders, but the system must define what “sent” means under partial failure.

### Alternatives

A transactional outbox tracks durable intent, or a state machine can represent claimed, published and retryable outcomes.

### Real-World Scenario

A worker loses network connectivity after marking a candidate.

### Follow-up Questions

Would moving the marker after send solve every case?

It can produce duplicates if the process exits after delivery and before the update.

### Interview-Ready Answer

I examine the ordering and require a recoverable record or deduplication strategy for a strict delivery guarantee.

---

<a id="a63"></a>

## A63

### Question

How would you tell a spatial query regression from a data eligibility change?

### Difficulty

Advanced

### Concept

A result count change and a latency regression can have separate causes.

### Detailed Answer

Hold request coordinates, radius and filters constant. Compare eligible records and their statuses first, then use actual query plans, logical reads and duration on representative synthetic data. Keep SQL and model revision metadata.

### Project Implementation

DonorService builds the matching inputs and DonorRepository pushes filters, distance and paging to SQL.

### Source Code Reference

[LifeLink.Application/Services/DonorService.cs](../LifeLink.Application/Services/DonorService.cs#L215) · [LifeLink.Infrastructure/Repositories/DonorRepository.cs](../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L308) · [LifeLink.Infrastructure/Data/LifeLinkDbContext.cs](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs) · [miscellaneous/LifeLink_Day4_Geospatial_Matching_Notes.md](../miscellaneous/LifeLink_Day4_Geospatial_Matching_Notes.md)

### Why This Approach?

A stable workload isolates engine behavior from changed verification, cooldown or distance inputs.

### Alternatives

Instrument candidate and page counts, then run controlled baseline and comparison queries away from production.

### Real-World Scenario

Search results drop after a city’s donor reviews changed.

### Follow-up Questions

What is a likely evidence source?

Sanitized filter inputs, eligibility counts and execution plans.

### Interview-Ready Answer

I would validate the inputs and eligible population before treating the symptom as a query performance issue.

---

<a id="a64"></a>

## A64

### Question

How could per-result confirmation counts affect a large open-request page?

### Difficulty

Expert

### Concept

Repeated detail queries from a list mapper can introduce query fan-out.

### Detailed Answer

If the service maps each result by querying a confirmed count, SQL round trips can grow with page size. Capture database command counts before optimizing. A grouped count for all page IDs or a projected aggregate can reduce round trips while preserving visibility rules.

### Project Implementation

BloodRequestService.GetOpenRequestsAsync calls MapToResultAsync, which asks the donation repository for confirmed progress.

### Source Code Reference

[LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L245) · [LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L536) · [LifeLink.Infrastructure/Repositories/DonationRepository.cs](../LifeLink.Infrastructure/Repositories/DonationRepository.cs) · [LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs](../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs)

### Why This Approach?

Query count and actual cost need separate measurement. Small pages can hide a poor scaling slope.

### Alternatives

A persisted count can lower read cost while adding write-side synchronization and reconciliation.

### Real-World Scenario

p95 rises after the default page size is increased.

### Follow-up Questions

How would you benchmark?

Compare command count and latency at a few page sizes with the same dataset.

### Interview-Ready Answer

I would measure command fan-out and consider a grouped aggregate if requests scale linearly with page size.

---

<a id="a65"></a>

## A65

### Question

How do you diagnose repeated 429 responses behind a proxy?

### Difficulty

Advanced

### Concept

Fixed-window counters depend on time and the request partition key.

### Detailed Answer

Check which limit policy applied, whether Retry-After is present, and how the ingress resolves the remote IP. Correlate requests by a safe identifier. Distinguish legitimate traffic bursts from clients collapsing into one partition.

### Project Implementation

Program uses global and named limiters and reads RemoteIpAddress. Deployment implementation includes forwarded headers.

### Source Code Reference

[LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Api/Controllers/AuthController.cs](../LifeLink.Api/Controllers/AuthController.cs) · [archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md)

### Why This Approach?

This diagnosis preserves existing protection while identifying whether configuration causes collateral throttling.

### Alternatives

Complement per-IP throttling with identity or edge limits that reflect the traffic model.

### Real-World Scenario

An office’s users share one NAT address and multiple login attempts receive 429.

### Follow-up Questions

Should you disable the limiter incident-wide?

First identify the partition and adjust thresholds or routing safely through authorized configuration.

### Interview-Ready Answer

I verify the applied limit and client partition before tuning the rule.

---

<a id="a66"></a>

## A66

### Question

How would you respond to slow Ollama calls during a dashboard incident?

### Difficulty

Advanced

### Concept

Dependency isolation limits the effect of slow optional work on core actions.

### Detailed Answer

Compare AI call latency and timeouts against core API timings. Inspect provider configuration and resource saturation, then use existing non-AI workflow controls while investigating. Avoid sending personal prompts to logs.

### Project Implementation

Donor agent and request AI use typed clients. Ordinary request and invitation endpoints have independent paths.

### Source Code Reference

[LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs](../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs) · [LifeLink.Infrastructure/AI/OllamaAIProvider.cs](../LifeLink.Infrastructure/AI/OllamaAIProvider.cs) · [LifeLink.Api/Controllers/DonorAIController.cs](../LifeLink.Api/Controllers/DonorAIController.cs) · [LifeLink.Api/Controllers/BloodRequestsController.cs](../LifeLink.Api/Controllers/BloodRequestsController.cs) · [LifeLink.Api/Controllers/DonorInvitationsController.cs](../LifeLink.Api/Controllers/DonorInvitationsController.cs)

### Why This Approach?

A fallback keeps coordination usable and helps narrow the incident scope.

### Alternatives

Rate limits, bulkheads or a separate model worker can reduce shared resource contention with additional complexity.

### Real-World Scenario

Model latency rises and browser tabs appear stalled.

### Follow-up Questions

What signal distinguishes provider slowness?

Compare upstream timings with API-level duration and error class.

### Interview-Ready Answer

I isolate model latency and preserve core dashboard operations while measuring the integration impact.

---

<a id="a67"></a>

## A67

### Question

How would you diagnose SQL health passing but admin operations failing?

### Difficulty

Advanced

### Concept

A shallow dependency check validates connectivity without exercising all features.

### Detailed Answer

Readiness calls CanConnectAsync; the admin repositories call specific procedures and require their own role and database permissions. Check the application error code, schema version, procedure existence and execution privileges before altering network or database configuration.

### Project Implementation

SqlServerHealthCheck checks connectivity. AdminRepository calls fixed SQL procedures and AdminController requires the Admin role.

### Source Code Reference

[LifeLink.Api/Health/SqlServerHealthCheck.cs](../LifeLink.Api/Health/SqlServerHealthCheck.cs) · [LifeLink.Infrastructure/Repositories/AdminRepository.cs](../LifeLink.Infrastructure/Repositories/AdminRepository.cs) · [LifeLink.Api/Controllers/AdminController.cs](../LifeLink.Api/Controllers/AdminController.cs) · [archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md)

### Why This Approach?

Checking the exact failing dependency is more precise than reconfiguring an already-reachable database.

### Alternatives

Add safe targeted smoke checks for critical procedures and keep broad readiness inexpensive.

### Real-World Scenario

The probe is 200 and pending-donor queries fail after a schema migration.

### Follow-up Questions

What other check distinguishes auth?

Compare the HTTP outcome and server logs for authorization versus SQL execution.

### Interview-Ready Answer

Readiness proves SQL is reachable. I would separately check the Admin policy and stored-procedure contract.

---

<a id="a68"></a>

## A68

### Question

How should a rollback plan account for database and background-job changes?

### Difficulty

Expert

### Concept

Application rollback and data rollback have different consequences.

### Detailed Answer

Identify the exact release SHA and artifact, check backward compatibility against schema and saved Hangfire jobs, and prefer reverting application traffic before considering a database restore. Preserve audit trails and investigate whether already-sent notifications need compensation.

### Project Implementation

The deploy YAML updates App Service and the API starts SQL-backed jobs. Production tables and job storage persist independently of the artifact.

### Source Code Reference

[archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs) · [LifeLink.Infrastructure/Data/LifeLinkDbContext.cs](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs)

### Why This Approach?

Rolling back code can be fast. Reverting data can affect user records and needs explicit authorization.

### Alternatives

A staged slot, additive migrations and compatible serialized job contracts make rollback easier.

### Real-World Scenario

A new worker version enqueues jobs an older deployment cannot deserialize.

### Follow-up Questions

What would you verify in staging?

Old and new versions can process the expected job types during rollout and rollback.

### Interview-Ready Answer

I plan rollback for the API artifact and verify schema and queued job compatibility separately.

---

<a id="a69"></a>

## A69

### Question

What would you measure before moving to a distributed cache and SignalR service?

### Difficulty

Advanced

### Concept

Operational complexity should follow evidence of a scaling bottleneck.

### Detailed Answer

Measure cache hit ratio and stale reads across replicas, publish-to-receipt latency, dropped connections and SQL load. Compare a single-replica baseline with controlled multi-replica behavior. Use representative synthetic clients and document which state was instance-scoped.

### Project Implementation

DonorCacheVersion, memory cache DI and the SignalR registration are process-local seams in the current source.

### Source Code Reference

[LifeLink.Application/Services/DonorCacheVersion.cs](../LifeLink.Application/Services/DonorCacheVersion.cs) · [LifeLink.Application/Services/DonorService.cs](../LifeLink.Application/Services/DonorService.cs) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Client/src/core/signalr/notificationService.js](../LifeLink.Client/src/core/signalr/notificationService.js) · [LifeLink.Api/Services/SignalRNotificationService.cs](../LifeLink.Api/Services/SignalRNotificationService.cs)

### Why This Approach?

The measurements separate cache consistency, fan-out routing and persistence load.

### Alternatives

A modest increase in replica count plus short TTL may suffice for some reads. A shared cache and managed hub provide different guarantees.

### Real-World Scenario

The dashboard feels stale on one instance after another processed the update.

### Follow-up Questions

Which claim can be made now?

The source has process-local state and live messaging. Measured cross-replica behavior is not available.

### Interview-Ready Answer

I would prove the real multi-instance failure mode before adding distributed services.

---

<a id="a70"></a>

## A70

### Question

What logs should be retained when debugging an authenticated browser issue?

### Difficulty

Expert

### Concept

Incident artifacts must be useful and minimize sensitive data exposure.

### Detailed Answer

Capture request URLs without sensitive query values, timestamps, response status, trace IDs, effective origin and whether a cookie was present. Redact cookie values, tokens, addresses and donor coordinates. Correlate sanitized browser and server observations.

### Project Implementation

Axios failure normalization, AuthController cookie handling and deployment diagnostics are the relevant stages.

### Source Code Reference

[LifeLink.Client/src/core/api/apiClient.js](../LifeLink.Client/src/core/api/apiClient.js) · [LifeLink.Api/Controllers/AuthController.cs](../LifeLink.Api/Controllers/AuthController.cs) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md)

### Why This Approach?

The evidence should let another engineer reproduce the failing boundary without granting credentials or exposing records.

### Alternatives

A synthetic browser can reproduce many scenarios without real user data. Tracing can replace raw request dumps.

### Real-World Scenario

A user reports 401 after following a recovery email link.

### Follow-up Questions

What should be excluded from screenshots and logs?

Recovery URLs and raw credential-bearing headers.

### Interview-Ready Answer

I capture sanitized metadata and a trace ID, then reproduce the issue with synthetic credentials.

---

<a id="a71"></a>

## A71

### Question

How would you prioritize three concurrent incidents in this app?

### Difficulty

Expert

### Concept

Incident triage considers scope, severity and recoverability.

### Detailed Answer

Start by distinguishing core coordination errors from optional assistance and UI-only issues. A widespread authorization or persistence failure outranks a draft-model outage. Use readiness, protected synthetic reads, job status and recent deploy SHA to classify each issue.

### Project Implementation

Health probes, authorization in startup, job logs and isolated Ollama adapters provide different signals.

### Source Code Reference

[LifeLink.Api/Health/HealthCheckEndpointExtensions.cs](../LifeLink.Api/Health/HealthCheckEndpointExtensions.cs) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs) · [LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs](../LifeLink.Infrastructure/AI/OllamaDonorAgentProvider.cs) · [archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md)

### Why This Approach?

Prioritization protects the core workflow and reduces unrelated emergency changes.

### Alternatives

Service-level indicators such as confirmed-request progress and notification lag can make triage more objective.

### Real-World Scenario

SQL readiness degrades, one donor sees stale UI and AI requests time out.

### Follow-up Questions

How do you communicate quickly?

State affected workflow, observed evidence, mitigation and unverified scope.

### Interview-Ready Answer

I prioritize the core state and access paths, then diagnose optional AI and affected clients independently.

---

<a id="a72"></a>

## A72

### Question

How can pending or disputed donations skew a business KPI if modelled incorrectly?

### Difficulty

Advanced

### Concept

Metric denominators must reflect explicit workflow states and timing.

### Detailed Answer

Count fulfilled requests or units from confirmed records and document the observation window. Keep accepted, awaiting confirmation and disputed states as separate metrics. Determine whether expired and reopened requests share the same analytical identity.

### Project Implementation

DonationService calculates confirmed totals and BloodRequest state reflects progress. Reopening retains request history.

### Source Code Reference

[LifeLink.Application/Services/DonationService.cs](../LifeLink.Application/Services/DonationService.cs#L231) · [LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L453) · [LifeLink.Domain/Entities/BloodRequest.cs](../LifeLink.Domain/Entities/BloodRequest.cs) · [LifeLink.Domain/Entities/Donation.cs](../LifeLink.Domain/Entities/Donation.cs)

### Why This Approach?

Operational progress and product reporting should use the same state semantics.

### Alternatives

A separate analytics projection adds richer history but must reconcile late confirmations and corrections.

### Real-World Scenario

A dashboard shows many donor acceptances and a lower number of completed donations.

### Follow-up Questions

What event time matters?

Define whether the report uses request creation, confirmation or fulfillment time and document it.

### Interview-Ready Answer

I distinguish accepted interest from confirmed donation and define the reporting window around that invariant.

---

<a id="a73"></a>

## A73

### Question

How should UTC and local time be handled in incident correlation?

### Difficulty

Advanced

### Concept

Distributed timestamps need a consistent comparison basis and explicit display conversion.

### Detailed Answer

Compare backend and SQL records in UTC, then show local time only at the presentation boundary. Capture the timestamp source when diagnosing job schedules or expiry sequence. Keep calendar-day cooldown decisions separate from instant-based windows.

### Project Implementation

ExpiryJob, BloodRequestService and model defaults provide timestamp references; DonorCooldownPolicy uses a date boundary.

### Source Code Reference

[LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs) · [LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs) · [LifeLink.Infrastructure/Data/LifeLinkDbContext.cs](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs) · [LifeLink.Application/Services/DonorCooldownPolicy.cs](../LifeLink.Application/Services/DonorCooldownPolicy.cs)

### Why This Approach?

Clock and timezone differences can make correct events look reversed when logs mix formats.

### Alternatives

Introduce TimeProvider for deterministic testing and consistent current-time access, with explicit offset display at the client.

### Real-World Scenario

An admin reports an expiration before the expected local time.

### Follow-up Questions

What else should you check?

Check scheduler cadence and server clock in addition to UI formatting.

### Interview-Ready Answer

I correlate event times in UTC and treat calendar-day cooldown as its own rule.

---

<a id="a74"></a>

## A74

### Question

How would you trace overlapping job execution after a redeploy?

### Difficulty

Expert

### Concept

Durable queues can retry or resume work across process restarts and replicas.

### Detailed Answer

Check the job’s persisted states, worker IDs, retries, scheduled interval and affected data rows. Identify whether two workers processed the same logical recipient or two schedules fired for different windows. Use conditional state guards and deduplication keys where repeated execution matters.

### Project Implementation

Program registers the recurring expiration job and SQL-backed Hangfire. Expiry and notification jobs implement their own guards and retry behavior.

### Source Code Reference

[LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs) · [LifeLink.Infrastructure/Repositories/NotificationRepository.cs](../LifeLink.Infrastructure/Repositories/NotificationRepository.cs)

### Why This Approach?

Diagnosing the logical operation separately from a job attempt helps distinguish expected retries from unintended duplicates.

### Alternatives

A ledger keyed by logical event and recipient improves auditability at storage and operational cost.

### Real-World Scenario

A donor receives two reminders around an API restart.

### Follow-up Questions

Would pausing all workers solve the issue?

It can limit immediate duplication and also delays valid work. Diagnose and apply a scoped mitigation.

### Interview-Ready Answer

I compare persisted attempts with logical event IDs and verify whether state guards should have prevented the duplicate.

---

<a id="a75"></a>

## A75

### Question

What first measurements would support an availability claim after deployment?

### Difficulty

Advanced

### Concept

Availability is a rate over a defined service boundary and time window.

### Detailed Answer

Record readiness and a protected synthetic workflow from a monitor with expected intervals, then calculate successful scheduled checks and account for missing observations. Keep incident and deployment windows, and identify which prerequisites the probe exercises.

### Project Implementation

The existing routes provide local liveness/readiness. The audit found no independent uptime history or current provider run evidence.

### Source Code Reference

[LifeLink.Api/Health/HealthCheckEndpointExtensions.cs](../LifeLink.Api/Health/HealthCheckEndpointExtensions.cs) · [LifeLink.Api/Health/SqlServerHealthCheck.cs](../LifeLink.Api/Health/SqlServerHealthCheck.cs) · [archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md) · [archive/METRICS_AND_EVIDENCE.md](archive/METRICS_AND_EVIDENCE.md)

### Why This Approach?

A public route can be healthy while authenticated coordination fails, so the metric must match user experience.

### Alternatives

Use passive request SLI when traffic is representative and active probes for steady coverage.

### Real-World Scenario

The API returns healthy for cities while login fails at the proxy.

### Follow-up Questions

Can you infer uptime from a working demo?

A single observation is insufficient for a windowed metric.

### Interview-Ready Answer

I would measure availability over a stated window with probes for both dependency readiness and an authenticated user path.
