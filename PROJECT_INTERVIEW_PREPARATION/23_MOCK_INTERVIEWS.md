# Mock interviews

Work through one round at a time. Read the linked question, answer aloud in 60–90 seconds, then compare your explanation with the answer below. Each entry points to its canonical full Q&A, including reference links, alternatives, real-world scenarios and senior follow-ups. Score each answer from 0 to 3 for source accuracy, why the approach fits, and whether you distinguish implementation from unverified behavior. Repeat low-scoring questions out of order.

## Round 1 – Project introduction and problem statement

### 1. [Q01-1 · What is LifeLink and how would you introduce it?](01_PROJECT_OVERVIEW_QA.md#q01-1)

A requester enters a location, urgency and unit requirement. Verified donors can participate through open responses or targeted invitations. Administrators manage verification and catalog data, and completed donations drive visible progress.

**LifeLink evidence.** React role routes and ASP.NET Core endpoints cover the three user journeys. SQL holds requests, participation and donation records.

**Interviewer follow-up.** Which feature would you elaborate on first? Explain the separation between accepted intent and completed donations.

**Spoken close.** LifeLink is a blood-request coordination app. It matches nearby donors and tracks participation through confirmed fulfillment.

### 2. [Q01-2 · What evidence supports calling this a full-stack project?](01_PROJECT_OVERVIEW_QA.md#q01-2)

A requester can use a browser flow to create a request. The client sends a credentialed request, the API authenticates and validates it, and an application service creates and stores the domain state. The UI can later refresh progress from API data and notifications.

**LifeLink evidence.** CreateBloodRequestPage calls the blood-request client. BloodRequestsController delegates to BloodRequestService and BloodRequestRepository.

**Interviewer follow-up.** Where do you see product adoption? Repository scope gives implementation evidence. Adoption requires telemetry.

**Spoken close.** I can show a working request path from React through authorization and business rules to SQL Server.

### 3. [Q02-1 · What problem is the request and donor coordination workflow intended to solve?](02_PROBLEM_STATEMENT_AND_REQUIREMENTS_QA.md#q02-1)

People need a structured way to express demand, discover candidates, and know which units are actually confirmed. The system models requests, verified donors and participation independently so each actor can act with an accurate view.

**LifeLink evidence.** README documents the requirements. BloodRequest, RequestResponse and Donation express separate states.

**Interviewer follow-up.** Who established the real market need? Git and README document the project goal. No user research evidence was found.

**Spoken close.** The problem is coordination from discovery through fulfillment. Each actor needs accurate status and a clear next step.

### 4. [Q02-2 · Which non-functional requirements can you substantiate?](02_PROBLEM_STATEMENT_AND_REQUIREMENTS_QA.md#q02-2)

Ownership and concurrency controls are visible in code. Paging and caching are techniques for cost control, and readiness and liveness provide operational signals. An SLO needs a measured target and a monitoring window.

**LifeLink evidence.** Role policies, row locks, pagination and two health routes are implemented.

**Interviewer follow-up.** What load is supported? Capacity remains unmeasured. Establish a controlled baseline.

**Spoken close.** I can demonstrate access and consistency controls and describe the intended optimizations. Service-level results require runtime measurement.

### 5. [Q03-1 · Why are responses and donations separate entities?](03_BUSINESS_LOGIC_QA.md#q03-1)

A response records intent and its disposition. A donation records accepted participation moving through confirmation or dispute. Confirmed donation count drives request fulfillment and a successful requester confirmation can update donor cooldown in the same unit of work.

**LifeLink evidence.** RequestResponseService updates acceptance. DonationService checks participation and applies completion rules. BloodRequest tracks progress.

**Interviewer follow-up.** Can an accepted invitation qualify? The donation repository checks accepted participation across the relevant paths.

**Spoken close.** I separate expected participation from actual completion and count confirmed donations toward fulfillment.

### 6. [Q03-2 · How do request expiration and reopening interact?](03_BUSINESS_LOGIC_QA.md#q03-2)

A request becomes ineligible after expiry. Reopening checks ownership, existing state and confirmed donation progress before refreshing its lifecycle. Recurring jobs process expiration, and guards on actions cover the gap before a job runs.

**LifeLink evidence.** BloodRequestService.ReopenBloodRequestAsync coordinates persistence and scheduling. BloodRequestExpirationJob processes time windows.

**Interviewer follow-up.** Can any caller reopen it? The endpoint uses requester authorization and the service checks ownership.

**Spoken close.** Reopen changes the request window while retaining confirmed progress and applying ownership and state checks.

### 7. [Q21-1 · Why is a modular monolith a practical fit today?](21_ARCHITECTURAL_TRADEOFFS_QA.md#q21-1)

Core workflows share SQL and transactional consistency. One API host simplifies jobs and deployment for a portfolio app. Layers and contracts support refactoring and testing. Costs include shared scaling and runtime blast radius.

**LifeLink evidence.** LifeLink.slnx and Program.cs compose the API, application, domain and infrastructure projects.

**Interviewer follow-up.** Would you split donation confirmation from requests immediately? The shared invariant makes that an expensive early split.

**Spoken close.** One deployment makes cross-entity consistency easier, and the layered structure gives me extraction seams.

### 8. [A01 · What lifecycle would you show to demonstrate value without implying a medical eligibility check?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a01)

Show recruitment, verified availability, distance-ranked discovery, response or invitation, and owner confirmation. These are software states. Real donation suitability and compatibility still require independent clinical procedures.

**LifeLink evidence.** The README describes the project scope. The compatibility helper supplies software matching and DonationService records confirmations.

**Interviewer follow-up.** Does the software confirm medical eligibility? It tracks coordination criteria and administrative review.

**Spoken close.** I demo the journey from posting a request to reconciling software confirmations, with clinical screening outside the system.

### 9. [A02 · Which facts support an honest outcome statement for the resume?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a02)

The audit verified controller actions, data entities, test declarations, deploy steps and bundle output. It lacks adoption, time-saved and live performance outcomes. Git author labels support commit attribution once the interviewee confirms their identity.

**LifeLink evidence.** Use the source ledger and history evidence rather than estimates.

**Interviewer follow-up.** What is a stronger claim? Describe the SQL spatial query, deterministic paging and the covered workflows.

**Spoken close.** I explain the result as implemented capabilities and verified counts, and I reserve outcome claims for measured data.

### 10. [A03 · What distinguishes public sign-up from admin approval in the product model?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a03)

Donor registration records identity and profile data. Administrative verification is a distinct state and verified availability matters in matching. A valid donor identity can therefore exist before it becomes eligible for discovery or participation.

**LifeLink evidence.** DonorController registers profiles, AdminController handles reviews and the donor repository applies eligibility filters.

**Interviewer follow-up.** Does an Admin verification guarantee clinical suitability? Administrative status is an application field.

**Spoken close.** Registration gives the user an account, while verification affects participation and matching.

### 11. [A04 · Why is urgency stored independently of request status?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a04)

Urgency says how time-sensitive a need is. Status describes whether it is open, partially fulfilled, completed, expired or otherwise closed under domain rules. A single enum for both dimensions would produce invalid combinations and duplicate transition logic.

**LifeLink evidence.** BloodRequest and DTO mapping carry status and urgency as distinct values.

**Interviewer follow-up.** Where is expiration derived? Inspect expiration options, creation and the recurring job.

**Spoken close.** Urgency describes priority, and status describes progress. The application has separate rules for each.

### 12. [A05 · How should an interviewer distinguish a requester role from resource ownership?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a05)

Two requesters can share the same role and must not approve each other’s responses. The API checks the role first. The service checks owner IDs against the authenticated principal before performing the operation.

**LifeLink evidence.** BloodRequestsController has requester-only paths. RequestResponseService loads the owning request before changing response status.

**Interviewer follow-up.** Does a hidden button enforce this? Client route guards are presentation policy and the server owns enforcement.

**Spoken close.** The role permits the kind of action. The ownership check decides whether the caller can act on that specific request.

### 13. [A06 · Why model an invitation separately from a response?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a06)

The donor initiates a response to a listed request. The requester initiates a targeted invitation. Ownership, who may accept, and who receives notifications differ. An accepted record in either flow can later support a donation.

**LifeLink evidence.** DonorInvitationService and RequestResponseService enforce separate definitions and share commitment checks.

**Interviewer follow-up.** Where do the paths converge? Shared donor commitment guards and accepted participation checks.

**Spoken close.** Invitations and responses have different initiators and state transitions. Both connect to the same donation process.

### 14. [A07 · What happens to remaining units when a donation is disputed?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a07)

A dispute changes donation confirmation state. Fulfillment is derived from confirmed donations, so disputed or pending records do not add confirmed units. Access rules and transaction scope matter to prevent inconsistent updates.

**LifeLink evidence.** DonationService.UpdateDonationConfirmationAsync validates owner and consults GetConfirmedDonationCountAsync.

**Interviewer follow-up.** Does the donor action alone count as confirmed? It begins the two-party process.

**Spoken close.** Disputed donations remain records of coordination and do not contribute to confirmed progress.

### 15. [A08 · Why could reopening a request need to re-evaluate prior progress?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a08)

If the request expired with confirmed donations, reopening should use the persisted confirmed count rather than reset the need. It also requires current ownership and a valid domain transition. The notification scheduler can restart outreach after commit.

**LifeLink evidence.** ReopenBloodRequestAsync obtains a locked request, reads confirmed donations and updates the request.

**Interviewer follow-up.** How do you prevent two simultaneous reopen operations? Use request locking and a transition rule that checks the newly observed state.

**Spoken close.** Reopen refreshes the lifecycle while recomputing the remaining need from confirmed history.

## Round 2 – Frontend and backend engineering

### 1. [Q05-1 · How do authentication state and routing interact in React?](05_FRONTEND_ENGINEERING_QA.md#q05-1)

The app resolves the current session using a credentialed request and exposes it through AuthContext. ProtectedRoute checks authentication and allowed roles after the loading state. Server controllers still enforce claim and ownership checks.

**LifeLink evidence.** AppRoutes defines eight concrete screens. Axios emits a session event on certain 401 results.

**Interviewer follow-up.** Why exclude a failed login from the global 401 handler? Invalid credentials should remain a form-level failure.

**Spoken close.** React uses context and route guards for navigation while the API decides which operations the session can perform.

### 2. [Q05-2 · How do live events influence the dashboard UI?](05_FRONTEND_ENGINEERING_QA.md#q05-2)

The notification context fetches persisted inbox entries and listens to SignalR. Some events update revision state, which causes related dashboard data to refetch. This avoids using every event payload as the only copy of business state.

**LifeLink evidence.** NotificationContext and DashboardPage coordinate notification revisions. NotificationService maintains the connection and handlers.

**Interviewer follow-up.** What about reconnect gaps? The persisted inbox can be fetched, and dashboard state should be refreshed or replayed as a separate strategy.

**Spoken close.** Events let the dashboard react quickly, and REST reads provide the current state.

### 3. [Q06-1 · How does a request move through the ASP.NET Core API?](06_BACKEND_ENGINEERING_QA.md#q06-1)

Routing selects an action, CORS handles browser access, rate limiting and authorization apply, and model binding validates input before application workflow logic. Explicit controller mappings shape common status codes. Middleware ordering affects endpoint policy selection.

**LifeLink evidence.** Program.cs configures the pipeline. BloodRequestsController uses ApiController and role attributes on sensitive paths.

**Interviewer follow-up.** Where should ownership be checked? After caller identity is available, against the resource and operation in the use case.

**Spoken close.** Middleware handles cross-cutting policy, controllers translate HTTP, and application services apply the business rules.

### 4. [Q06-2 · Why is validation split between transport and application layers?](06_BACKEND_ENGINEERING_QA.md#q06-2)

HTTP validation can reject missing values and malformed shapes. A valid shape can still fail because the owner differs, the request expired or the donor has a conflicting commitment. Use cases enforce these checks regardless of entry point.

**LifeLink evidence.** BloodRequestsController validates request data. RequestResponseService checks status and eligibility. Domain operations constrain transitions.

**Interviewer follow-up.** Should every invalid request return 400? Use the HTTP outcome that reflects invalid input, denied access or state conflict.

**Spoken close.** Transport validation checks the request shape. The service checks whether the operation is valid now.

### 5. [Q09-1 · Why do several list endpoints return pagination metadata?](09_API_AND_INTEGRATION_QA.md#q09-1)

Bounded query sizes control response cost and allow dashboards to request further results. Review queries filter first, count the result set and then apply deterministic offset paging. Clients depend on both items and metadata.

**LifeLink evidence.** ReviewedDonorsController, ReviewedDonorRepository and ReviewedDonors.jsx define the reviewed queue contract.

**Interviewer follow-up.** What if rows change between count and fetch? The items and count may reflect slightly different states unless a consistent snapshot is used.

**Spoken close.** The endpoint filters before it pages and returns metadata to drive the dashboard.

### 6. [Q09-2 · Which external calls are part of the request path?](09_API_AND_INTEGRATION_QA.md#q09-2)

SMTP sends recovery email. Typed HTTP clients call Ollama for request drafting and donor assistance. SQL Server also stores application and Hangfire state. The API-hosted SignalR hub publishes notifications to browsers.

**LifeLink evidence.** Program wires MailKitEmailService and two Ollama HTTP clients. AuthService awaits mail and the model endpoints await their adapters.

**Interviewer follow-up.** Is RabbitMQ used? It appears in planning text. The active job integration is Hangfire.

**Spoken close.** SQL, SMTP and Ollama are external dependencies. SignalR and Hangfire are integrated into the API process.

### 7. [A09 · How does an Axios interceptor centralize session expiry handling?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a09)

The client sends credentials and normalizes error metadata. A 401 on an authenticated API request emits an event that the auth layer can react to. Login is excluded so wrong credentials stay in the form workflow.

**LifeLink evidence.** apiClient.js has the interceptor and AuthContext contains the session state logic.

**Interviewer follow-up.** How can parallel 401s affect UX? Make session invalidation idempotent and avoid repeated redirects or notices.

**Spoken close.** The HTTP client standardizes errors and signals session loss while keeping invalid-login feedback local.

### 8. [A10 · When can route guards alone create a false sense of security?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a10)

Route guards hide or redirect an unauthorized screen. A direct call to an API still has to be checked against the authenticated role and the specific resource. Backend rules remain the authoritative access boundary.

**LifeLink evidence.** ProtectedRoute filters permitted roles while controllers and services enforce access.

**Interviewer follow-up.** How would you test the API rule? Send synthetic authenticated roles in a controlled integration suite and verify denial.

**Spoken close.** React protects navigation. The API protects data and actions.

### 9. [A11 · Why keep the donor list and nearby donor domain behavior out of React?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a11)

The backend has access to current verification, cooldown, compatible groups, other commitments and location data. It can combine those predicates in SQL and can reuse them when needed by jobs. The UI sends search inputs and displays permitted results.

**LifeLink evidence.** DonorService and DonorRepository implement matching. The requester dashboard drives the client interaction.

**Interviewer follow-up.** Why does the job have its own radius? It is a separate outreach path with a 50 km configuration constant in the job source.

**Spoken close.** The server applies eligibility where the authoritative data lives, while React presents a bounded result.

### 10. [A12 · What happens when a list refresh and a live notification arrive together?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a12)

The inbox fetch and live handlers can overlap. Using stable IDs for deduplication and revision-driven refetch for workflow state supports convergence. Connection recovery should consider whether a stale in-flight fetch can replace a newer view.

**LifeLink evidence.** NotificationContext loads and maps persisted notifications and handles events. Dashboard surfaces respond to revision values.

**Interviewer follow-up.** How would you reproduce race behavior? Build a client test with delayed responses and reordered event delivery.

**Spoken close.** I treat live events as timely signals and the API snapshot as the authority, then test convergence under reordering.

### 11. [A13 · Why can the frontend bundle succeed while ESLint fails?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a13)

Vite can parse and package JavaScript even when project lint rules flag React hooks or module export patterns. The audit recorded a passing Vite build and 14 ESLint errors, including set-state-in-effect, purity and Fast Refresh rules.

**LifeLink evidence.** Client package scripts define independent lint and build commands. The audit recorded their outputs.

**Interviewer follow-up.** What outcome should you report? Separate the build pass from the lint result.

**Spoken close.** A clean bundle means Vite packaged the code. I report lint as its own quality check.

### 12. [A14 · Why would you consider request cancellation for competing client searches?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a14)

A user who changes radius rapidly may start overlapping reads. Cancellation reduces wasted work and a request sequence or stable query key protects latest-result semantics. Propagate CancellationToken through API and EF as appropriate.

**LifeLink evidence.** The API exposes cancellation parameters and passes them to the service and repository. Compare dashboard requests and Axios client behavior before claiming complete browser cancellation.

**Interviewer follow-up.** Does server cancellation undo writes? Cancellation is cooperative, and committed work still needs normal idempotency and retry handling.

**Spoken close.** For interactive reads I would combine stable query keys, cancellation and latest-result checks.

### 13. [A15 · How would you decompose the dashboard without breaking existing flows?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a15)

Identify component boundaries around response, invitation, donation and request state. Keep shared session and notifications in contexts, and migrate each workflow with contract tests. Avoid lifting unrelated modal state into a single global store.

**LifeLink evidence.** DashboardPage, existing workflow components and two contexts provide the extraction seams.

**Interviewer follow-up.** How would you verify no regression? Use a scenario matrix for both roles and synthetic notification events.

**Spoken close.** I would extract one workflow boundary at a time and test the existing role-specific paths before replacing orchestration.

### 14. [A16 · What does it mean to use JavaScript date values for time-sensitive request UI?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a16)

Expiration must be enforced server-side. The UI can show a countdown from the API’s timestamp, but browser clocks drift and timezone formatting varies. A relative timer is a display aid and an expired state may need server refetch.

**LifeLink evidence.** BloodRequestService and expiration options govern timestamps. Dashboard and request pages render the workflow state.

**Interviewer follow-up.** Can the browser allow a stale action? It can display one until refresh, and the API must enforce the latest state.

**Spoken close.** The server owns expiration. The browser translates it into a useful display and handles stale interactions gracefully.

### 15. [A17 · Why should an endpoint return 409 for some business-rule failures?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a17)

A valid request may conflict with existing commitment, lifecycle status or uniqueness. A conflict response can tell the client to refresh or choose another action. Invalid data and unauthorized access require separate handling.

**LifeLink evidence.** Inspect status mappings in BloodRequestsController and DonorInvitationsController and service exceptions.

**Interviewer follow-up.** What about race conflicts at SQL? Translate expected database constraint failures at the boundary and log unexpected database errors.

**Spoken close.** If the input makes sense but the current state prevents the action, a conflict response explains the difference.

## Round 3 – Database, APIs and security

### 1. [Q07-1 · How is the database organized around donors and requests?](07_DATABASE_AND_SQL_QA.md#q07-1)

Users anchor identity and optional donor profiles. Requests belong to a requester and city. Responses, invitations and donations connect a request to a donor profile. Notifications link a recipient and optionally a request.

**LifeLink evidence.** LifeLinkDbContext maps nine application entity types and explicit relations including unique request/donor pairs.

**Interviewer follow-up.** What about Hangfire? Its schema is a separate infrastructure concern stored through the same configured SQL connection.

**Spoken close.** The model connects identity, requests and participation with explicit foreign keys and uniqueness rules.

### 2. [Q07-2 · What does the nearby donor query push down to SQL Server?](07_DATABASE_AND_SQL_QA.md#q07-2)

The query applies eligible blood groups, availability, verification, cooldown and geography distance. It orders by distance with a deterministic secondary key and returns a bounded projection. SQL geography measures distances in metres, while the API exposes kilometres.

**LifeLink evidence.** DonorService validates radius and paging. DonorRepository.GetNearbyDonorsAsync queries NetTopologySuite geography points.

**Interviewer follow-up.** Does declaring a location index prove its use? Check SQL catalog and actual execution plan.

**Spoken close.** I’d describe SQL-side matching and paging, then use representative plans to verify the physical access path.

### 3. [Q08-1 · What makes a valid LifeLink session?](08_AUTHENTICATION_AND_SECURITY_QA.md#q08-1)

Login verifies the password and issues a signed token with identity and role claims. The API reads it from a Secure, HttpOnly cookie and checks validation settings. A valid session still needs permission for the target resource.

**LifeLink evidence.** AuthController sets the cookie. JwtTokenService builds the token. Program.cs configures the bearer handler and role policies.

**Interviewer follow-up.** Does logout revoke all copies? The endpoint clears the cookie. Server-side revocation is not evidenced.

**Spoken close.** Login issues a short-lived JWT cookie. The API validates it and independently checks role and ownership.

### 4. [Q08-2 · How is password reset designed to protect the recovery credential?](08_AUTHENTICATION_AND_SECURITY_QA.md#q08-2)

The service generates a random token, stores a derived hash and expiration, and emails a URL carrying the original token. The database update matches the hash and expiry and clears recovery fields when changing the password.

**LifeLink evidence.** AuthService.RequestPasswordResetAsync and ResetPasswordAsync use MailKit and AuthRepository.ExecuteUpdateAsync.

**Interviewer follow-up.** What is visible to the requester for unknown email? The endpoint uses a generic outward response.

**Spoken close.** The email carries the raw reset token. Storage holds its hash, and the password update consumes it atomically.

### 5. [A18 · How are repeated registration attempts handled across concurrent requests?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a18)

Services can check for an existing normalized email to return a friendly error. Concurrent requests can both pass a precheck. The unique email index provides the database boundary and the repository or application maps duplicate persistence results.

**LifeLink evidence.** LifeLinkDbContext declares the unique email index. Auth and donor flows use registration checks and repository handling.

**Interviewer follow-up.** Why normalize consistently? Prechecks and unique enforcement should agree on address identity, collation and trimming.

**Spoken close.** The precheck improves feedback. The unique database index resolves the race.

### 6. [A19 · How do lock hints help enforce the cross-request donor commitment rule?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a19)

Response and invitation acceptance can both observe that a donor is free. Taking an update lock on the shared donor row within a real transaction serializes competing decisions using that lock key. The active-commitment check runs before applying acceptance.

**LifeLink evidence.** LockDonorForCommitmentAsync uses interpolated SQL with lock hints. Both service acceptance paths call it.

**Interviewer follow-up.** What test proves it? Race both actions on synthetic SQL Server fixtures and verify at most one active commitment.

**Spoken close.** Both paths use the same donor lock and recheck shared commitments within the transaction.

### 7. [A20 · What does a unique request and donor pair protect, and where does it stop?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a20)

Pair uniqueness prevents duplicate records of the same type for one donor and request. It does not enforce an aggregate cap across requests or separate tables. Service transaction checks handle those cross-record rules.

**LifeLink evidence.** The EF model configures unique pairs for donations, invitations and responses. Services check active commitments separately.

**Interviewer follow-up.** Can both records exist legitimately? The data model permits different record types, and acceptance rules determine commitment.

**Spoken close.** The pair constraint prevents duplicates in one table. The service enforces participation rules spanning tables.

### 8. [A21 · How does parameter binding protect lock queries and stored procedure calls?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a21)

LINQ query values and FromSqlInterpolated parameters are bound by EF. Admin repository methods use fixed stored procedure names and pass input values through parameters. Statement structure and access privileges still need review.

**LifeLink evidence.** RequestResponseRepository binds the donor ID in its lock query. AdminRepository parameterizes review operations.

**Interviewer follow-up.** Does every stored procedure guarantee safe SQL? Review procedure internals and permissions, especially if dynamic SQL is introduced.

**Spoken close.** The inspected paths bind values and use fixed SQL structures. I’d review procedure code and privileges as separate controls.

### 9. [A22 · How would you reason about paging consistency during concurrent updates?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a22)

A deterministic secondary sort stabilizes ties, but adding or removing earlier rows can shift later pages. Count and page queries can see different snapshots, depending on isolation. Cursor paging can reduce some shifts.

**LifeLink evidence.** DonorRepository and ReviewedDonorRepository sort and apply Skip and Take, with separate counts.

**Interviewer follow-up.** Can strict consistency be warranted? Yes for exports or reconciliation, using snapshot semantics or versioning.

**Spoken close.** A stable sort solves tie order. It does not freeze a dataset that changes between requests.

### 10. [A23 · What does JWT lifetime validation mean during incidents involving stale roles?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a23)

The API validates a signed role claim and expiration. An account or role change may not invalidate a previously issued token immediately unless the application consults current state or maintains a revocation mechanism. Resource services can still apply additional checks.

**LifeLink evidence.** JwtTokenService issues claims and Program configures validation. AuthController clears the cookie on logout.

**Interviewer follow-up.** What evidence shows token revocation? No server-side revocation workflow was observed.

**Spoken close.** The validated token carries issuance-time roles. I’d discuss its lifetime and any needed rapid revocation control.

### 11. [A24 · What is the difference between CORS and request-origin protection here?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a24)

Develop uses a credentialed localhost CORS origin. Deployment startup builds a trusted-origin set and validates Origin or Referer for unsafe methods, while the cookie differs by branch. These controls address different parts of browser behavior.

**LifeLink evidence.** Compare Program.cs on develop and on deployment/azure-vercel. Inspect AuthController cookie options in each branch.

**Interviewer follow-up.** How would you verify intended policy? Test the documented origin matrix with synthetic users in an authorized environment.

**Spoken close.** CORS and write-origin validation are separate controls. I check both alongside cookie policy.

### 12. [A25 · What privacy requirement does the public donor lookup raise?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a25)

The public lookup returns a donor domain object with identity linkage, blood group, coordinates, availability and last donation date fields. Review who needs those fields and whether a constrained public DTO or authorization rule better fits the product.

**LifeLink evidence.** DonorController.GetDonorById returns the object from DonorService. Donor defines the exposed properties.

**Interviewer follow-up.** How would you verify the contract? Add access-matrix and serialized-field assertions using synthetic records.

**Spoken close.** I’d review the public donor DTO surface and limit it to fields required for the authorized use case.

### 13. [A26 · Why might per-IP throttling need reverse-proxy review?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a26)

If the API observes a proxy address, many users can share a rate-limit partition. Forwarded headers can restore the expected client identity when configured for the trusted ingress. The rollout must verify that trust boundaries and header order match the hosting environment.

**LifeLink evidence.** Program derives its key from RemoteIpAddress. Deployment startup enables forwarded-header processing before rate limiting.

**Interviewer follow-up.** What would you measure? Compare sanitized ingress identities and rate-limit counters in the permitted environment.

**Spoken close.** Per-IP limits need a trustworthy client address. I’d validate proxy configuration and partition behavior first.

### 14. [A27 · Why can DateOnly be appropriate for donor cooldown persistence?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a27)

The policy adds configured calendar days to the last donation date and uses that deadline when deciding whether availability is allowed. A timestamp-based rule could produce different outcomes at timezone boundaries.

**LifeLink evidence.** DonorCooldownPolicy calculates eligibility. DonorService and DonorCooldownRepository apply cooldown and availability rules.

**Interviewer follow-up.** What test targets this? Compare immediately before, on and after the boundary using controlled dates.

**Spoken close.** I use the application’s date-based cooldown rule and test the boundary rather than inferring hours from the UI.

### 15. [A28 · How do you stop an admin query from returning unnecessary donor fields?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a28)

Select the exact four fields required by the reviewed table and apply filter and paging before materializing items. Keep management routes protected and avoid serializing complete tracked entities.

**LifeLink evidence.** ReviewedDonorRepository projects the DTO and ReviewedDonorsTests asserts the response shape.

**Interviewer follow-up.** Where should the projection run? In the EF query so SQL returns only the required columns.

**Spoken close.** The query projects four display fields and the HTTP fixture asserts that contract.

### 16. [A29 · How do you protect a password reset against overlapping consumption attempts?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a29)

Updating the password and clearing the reset hash in one statement conditioned on matching hash and expiry prevents two requests from independently consuming the same row. A second attempt should see no matching row after the first update.

**LifeLink evidence.** AuthRepository.ResetPasswordAsync uses ExecuteUpdateAsync with conditions. AuthService passes the derived token value and password hash.

**Interviewer follow-up.** What about overlapping token issuance? Define whether the newest issuance supersedes earlier URLs and handle that in storage.

**Spoken close.** The update checks validity and clears the token at the same time, so successful consumption changes what later requests can match.

### 17. [A30 · Why should a SQL schema review include handwritten procedures and Hangfire objects?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a30)

DbContext relationships and indexes document app entities. Admin actions invoke named SQL procedures, and Hangfire has separate persistence and locking objects. Deployment can have the correct EF model yet fail a procedure call or job bootstrap.

**LifeLink evidence.** LifeLinkDbContext, AdminRepository and Program show three distinct schema concerns. The deployment ref includes an EF baseline and SQL export.

**Interviewer follow-up.** What would you verify first? Required procedure existence, permissions and deployed schema version.

**Spoken close.** I review application tables, required procedures and Hangfire storage as separate dependencies.

## Round 4 – Architecture and system design

### 1. [Q04-1 · How does dependency inversion appear in LifeLink?](04_ARCHITECTURE_AND_DESIGN_QA.md#q04-1)

Controllers call application service interfaces. Application code consumes repository, notification and token contracts. API startup binds those contracts to EF, SMTP, SignalR and JWT implementations. A modular monolith can still have clear compile-time boundaries.

**LifeLink evidence.** Inspect the solution and AddScoped or AddHttpClient registrations in Program.cs.

**Interviewer follow-up.** Is it fully pure Clean Architecture? It is Clean Architecture-inspired. Application services also use framework abstractions such as logging and caching.

**Spoken close.** The API composes a layered monolith. Business use cases depend on interfaces and infrastructure implements them.

### 2. [Q04-2 · How do the repository and unit-of-work patterns cooperate?](04_ARCHITECTURE_AND_DESIGN_QA.md#q04-2)

A transactional service can lock and query records, mutate several entities and commit together. Repository methods share the scoped DbContext, so their SQL operations use the active transaction. A notification sent after commit needs separate delivery reasoning.

**LifeLink evidence.** DonationService and RequestResponseService call UnitOfWork.ExecuteInTransactionAsync with scoped repositories.

**Interviewer follow-up.** Can this guarantee publication? Database commit and SignalR send occupy separate steps.

**Spoken close.** Repositories handle persistence. The application service defines which operations belong in the same transaction.

### 3. [Q13-1 · What runs synchronously and what runs in Hangfire?](13_BACKGROUND_JOBS_AND_ASYNCHRONOUS_PROCESSING_QA.md#q13-1)

Request validation and persistence occur on the API request. The fan-out job finds eligible donors and sends notifications later, and a recurring expiration job handles expiry and reminders. Direct interactions may still await notification, email or model calls.

**LifeLink evidence.** BloodRequestService calls the scheduler post-persistence. Program registers Hangfire SQL storage and recurring processing.

**Interviewer follow-up.** Does the job share the host? Yes. Hangfire is added to the same API process in startup.

**Spoken close.** Request creation persists synchronously, then Hangfire handles donor fan-out and periodic expiry.

### 4. [Q13-2 · Where can failures occur between persisted state and notification delivery?](13_BACKGROUND_JOBS_AND_ASYNCHRONOUS_PROCESSING_QA.md#q13-2)

Create or reopen can commit before enqueue. The adapter can store an inbox entry before live SignalR publication. A failed push leaves durable inbox evidence, but recovery needs a later fetch. Retry and deduplication rules determine visible duplicates.

**LifeLink evidence.** BloodRequestService schedules after persistence. SignalRNotificationService adds the inbox record before sending to the user group.

**Interviewer follow-up.** Do job retries imply exactly-once delivery? No. Retries and recipient-level catches create different failure outcomes.

**Spoken close.** The database and live delivery are separate steps. I’d add an outbox if the handoff needed stronger guarantees.

### 5. [Q18-1 · Which performance techniques are implemented and which results are measured?](18_PERFORMANCE_AND_SCALABILITY_QA.md#q18-1)

SQL-side paging and projections limit rows and payload. No-tracking reads avoid tracking overhead where used. A versioned donor cache and city cache reuse some data. The audit measured a Vite build artifact and left query speed and throughput unmeasured.

**LifeLink evidence.** See donor and reviewed repositories, cache services and the audit metrics.

**Interviewer follow-up.** How would you answer? Describe the implementation, then name the workload and metrics needed for measurement.

**Spoken close.** I can show the paging, cache and query shaping in code. Performance gains require a measured workload.

### 6. [Q18-2 · What changes when you scale the API to multiple replicas?](18_PERFORMANCE_AND_SCALABILITY_QA.md#q18-2)

Replicas share SQL/Hangfire state, but cache versions and per-IP counters live in each process. A SignalR event needs delivery to connections on other instances. Confirm SQL locking still holds and establish routing, backplane and retry behavior.

**LifeLink evidence.** Program configures memory caching, SignalR, rate limits and SQL Hangfire. DonorCacheVersion is in-process.

**Interviewer follow-up.** Can sticky sessions solve all of it? They can help connection routing and still leave distributed cache and ingress issues.

**Spoken close.** I’d validate shared SQL behavior first and address SignalR, throttling and cache invalidation across replicas.

### 7. [Q21-2 · Which future enhancement has the strongest source-based case?](21_ARCHITECTURAL_TRADEOFFS_QA.md#q21-2)

A transactional outbox would record the intent to notify within the same commit as the request change. A dispatcher could send later with retry and idempotency. Validate the need with enqueue failure and queue-age observations.

**LifeLink evidence.** BloodRequestService currently schedules after persistence, and SignalRNotificationService persists then pushes.

**Interviewer follow-up.** What new failure mode appears? Outbox backlog and duplicate dispatch need operational monitoring and idempotency.

**Spoken close.** I’d consider an outbox first if measured delivery gaps justify it, because it targets a concrete post-commit window.

### 8. [A31 · Why is the transaction opened in an application orchestration path?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a31)

A repository knows how a single entity is loaded or saved. A use case knows whether request, donor and donation updates must commit as a unit. Opening the unit of work around those decisions protects the whole invariant rather than individual writes.

**LifeLink evidence.** DonationService and BloodRequestService pass workflow delegates to ExecuteInTransactionAsync.

**Interviewer follow-up.** Where should external sending happen? After commit or through durable publication intent, depending on the workflow.

**Spoken close.** The service coordinates the aggregate updates and repositories participate in the same transaction.

### 9. [A32 · How would you inspect potential deadlocks between invitation and response operations?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a32)

List each operation’s request, invitation, response and donor locks in acquisition order, then compare overlapping paths. Capture actual deadlock graphs with synthetic concurrent SQL tests. Adopt consistent lock order or narrow contention scope if evidence warrants a change.

**LifeLink evidence.** Response acceptance, invitation acceptance and confirmation acquire overlapping records through their services and repositories.

**Interviewer follow-up.** How should deadlock retries work? Retry the full idempotent command with bounded backoff and verify outcome before repeating side effects.

**Spoken close.** I’d map lock order and use SQL Server deadlock evidence before changing transaction design.

### 10. [A33 · Which responsibilities sit in domain models versus services?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a33)

Transitions that only need a request or response belong close to the entity. Checking actor identity, loading related rows and publishing notifications need application orchestration. Separating those keeps state logic testable without an infrastructure process.

**LifeLink evidence.** BloodRequest and RequestResponse expose transitions. BloodRequestService and RequestResponseService enforce workflow coordination.

**Interviewer follow-up.** Can all invariants be methods on an entity? Rules that require committed database state need a cross-entity consistency strategy.

**Spoken close.** The domain owns valid transitions, while services load context, enforce ownership and coordinate persistence and events.

### 11. [A34 · What role do domain-to-persistence mappers play?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a34)

EF entities carry database-facing columns and associations. Domain models express transitions and behavior without requiring the database representation everywhere. Mapper round-trip assumptions matter for enums, legacy values and nullability.

**LifeLink evidence.** Infrastructure mapping is used by request, donation and response repositories. Mapper tests cover selected conversions.

**Interviewer follow-up.** What test would you add? Round-trip supported legacy states and assert failure or migration behavior for unexpected values.

**Spoken close.** Mappers translate database representation into explicit domain states. I verify the translations and legacy compatibility.

### 12. [A35 · Why is one model adapter contract per AI workflow useful?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a35)

Request extraction expects structured form data. Donor assistance expects either a tool decision or final answer, with server-managed scope. A single generic response would blur validation and failure behavior.

**LifeLink evidence.** Program registers IBloodRequestAIService with OllamaAIProvider and IDonorAgentProvider with OllamaDonorAgentProvider.

**Interviewer follow-up.** How would you share code safely? Extract HTTP request mechanics while preserving distinct result validation at each adapter.

**Spoken close.** I would reuse transport details, while the two contracts keep independent parsing and business behavior.

### 13. [A36 · When would an outbox be preferable to directly enqueueing Hangfire jobs?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a36)

Writing the request and an outbox record within one SQL transaction creates a durable publication intent. A worker can claim, retry and record dispatch status. It still needs recipient or message deduplication because delivery can repeat.

**LifeLink evidence.** CreateBloodRequestAsync persists then schedules. The stated outbox is a proposed evolution.

**Interviewer follow-up.** Do you need a broker for the outbox? A SQL-backed dispatcher can suffice for the current architecture.

**Spoken close.** An outbox would make request state and the intent to enqueue atomic, while retry remains an explicit operational concern.

### 14. [A37 · When would you extract Hangfire into a separate process?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a37)

Background recipients and periodic sweeps can compete with API instances for CPU, SQL connections and startup resources. A worker process could scale deliberately while retaining shared modules and SQL storage. Measure queue age and interactive latency before choosing.

**LifeLink evidence.** Program hosts the worker and recurring registration in the API. The background job types form extraction points.

**Interviewer follow-up.** Which metrics justify splitting? Queue lag, SQL connection pressure, worker CPU and API latency at consistent traffic levels.

**Spoken close.** I would measure interference first, then separate workers if job load needs its own capacity and release cycle.

### 15. [A38 · Why is net new service decomposition not the first scaling change here?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a38)

Request progress depends on responses, invitations and donations crossing several tables. Splitting these services early trades local consistency for durable messaging, sagas and reconciliation. Start with observed read or worker bottlenecks.

**LifeLink evidence.** DonationService and BloodRequestService use shared SQL units of work and lock common records.

**Interviewer follow-up.** What architecture artifact would you add? Write an ADR with evidence, options, costs and rollback triggers.

**Spoken close.** I’d let scaling evidence drive extraction and keep strongly coupled confirmation invariants in one consistency boundary.

### 16. [A39 · How should readiness reflect startup ordering and dependencies?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a39)

Once serving, liveness covers the process and readiness includes SQL connectivity. Hangfire recurring registration uses SQL before the host begins serving, so a bootstrap failure may keep both routes unavailable. Observability during startup is therefore separate from steady-state probes.

**LifeLink evidence.** Program registers recurring work before app.Run. HealthCheckEndpointExtensions and SqlServerHealthCheck define the probe scopes.

**Interviewer follow-up.** Can readiness prove Ollama works? The current readiness composition checks SQL and self, not all integrations.

**Spoken close.** I distinguish host startup, steady-state health and optional integration readiness when diagnosing failures.

## Round 5 – AI, LLMs and AI agents

### 1. [Q10-1 · What does Ollama do when a requester describes a need?](10_AI_AND_LLM_QA.md#q10-1)

The model proposes a structured draft. The provider interprets the response, and the UI exposes the fields for review. Creating a request still runs through the regular authenticated controller and application rules.

**LifeLink evidence.** BloodRequestAIController invokes OllamaAIProvider. CreateBloodRequestPage consumes the extraction response separately from submission.

**Interviewer follow-up.** Does this assistant create records directly? Draft generation and request creation are separate paths.

**Spoken close.** Ollama drafts fields from prose. The requester reviews them and the regular API validates submission.

### 2. [Q10-2 · How would you evaluate the model integration?](10_AI_AND_LLM_QA.md#q10-2)

Create versioned synthetic prompts with expected blood group, urgency and units. Measure per-field match, valid JSON rate, correction rate and response latency. Record model identifier and configuration so regression comparisons are reproducible.

**LifeLink evidence.** Ollama settings and typed providers provide the seams. The repository has no measured AI benchmark in the audit.

**Interviewer follow-up.** Would exact match capture everything? Pair it with semantic/rule checks and human review for ambiguous input.

**Spoken close.** I’d measure parse validity, expected field accuracy and latency on fixed synthetic examples before claiming improvements.

### 3. [Q11-1 · What makes the donor assistant a bounded agent workflow?](11_AI_AGENTS_QA.md#q11-1)

The service accepts model decisions within a defined application contract. Supported reads execute through explicit tools using the authenticated donor identity. Write-oriented requests can be guided into the existing dashboard workflow. The execution boundary remains application-owned.

**LifeLink evidence.** DonorAIController resolves caller identity. DonorAgentService and DonorAgentToolService orchestrate allowed behaviors.

**Interviewer follow-up.** Where does the user ID come from? The authenticated principal determines tool scope.

**Spoken close.** The model helps interpret requests. Application code decides which authenticated reads can run.

### 4. [Q11-2 · How would you explain the difference between the FAQ and donor agent?](11_AI_AGENTS_QA.md#q11-2)

The FAQ handles known support intents with fixed responses. The donor assistant calls an Ollama provider and can use application tools tied to the signed-in donor. The first has low operational overhead, and the second handles richer language and context.

**LifeLink evidence.** ChatbotService sits behind ChatbotController; DonorAgentService uses the model provider and tool service.

**Interviewer follow-up.** Can the FAQ see donations? Its rule-based service has no donor tooling in its workflow.

**Spoken close.** The FAQ answers predefined public questions. The donor assistant is authenticated and can look up scoped state.

### 5. [Q12-1 · Does LifeLink implement retrieval-augmented generation?](12_RAG_AND_VECTOR_DATABASE_QA.md#q12-1)

The AI features use structured extraction and bounded operational reads. Reading a donor’s own records through domain tools differs from searching a document corpus with semantic ranking. No ingestion, embeddings or vector retrieval was found.

**LifeLink evidence.** Ollama providers and DonorAgentToolService define the active model paths. The FAQ uses rules.

**Interviewer follow-up.** Is every database lookup RAG? A tool result adds context, but this code has no document retrieval pipeline.

**Spoken close.** LifeLink uses model calls and scoped tools. RAG and vector search are future design concepts.

### 6. [Q12-2 · How would you add a policy knowledge base without exposing donor data?](12_RAG_AND_VECTOR_DATABASE_QA.md#q12-2)

Ingest only approved documents with version, audience and expiry metadata. Filter access before retrieval, constrain the response to cited policy snippets, and keep donor-identifying data out of the index. Test missing, stale and ambiguous retrieval results.

**LifeLink evidence.** This is a proposal. Put a new policy retrieval contract beside the existing AI interfaces and keep current user tools and operational SQL independent.

**Interviewer follow-up.** What would you measure? Retrieval relevance, citation correctness, stale-answer rate and authorization failures.

**Spoken close.** I would isolate approved policy content in a permissioned retrieval layer and evaluate citations before rollout.

### 7. [A40 · What actually bounds a donor agent request?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a40)

DonorAgentService permits at most five decision-loop iterations. It carries user and tool messages, rejects unknown tools and avoids duplicate execution. This is a loop bound, which is different from request latency or token-budget guarantees.

**LifeLink evidence.** DonorAgentService.ProcessMessageAsync defines MaxToolCalls and validates decisions. The typed provider performs model HTTP calls.

**Interviewer follow-up.** Can five iterations guarantee acceptable latency? No. Measure provider latency and separately set deadlines and input limits.

**Spoken close.** The service bounds decision iterations and capabilities, and provider latency still needs its own operational limit.

### 8. [A41 · How does the agent prevent answering some personal questions without data?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a41)

The service selects mandatory tools for recognized patterns and rejects a final response while a required call is missing. For other personal-data questions, it can request a tool decision if no data was retrieved. This improves grounding along coded paths without proving every answer is factual.

**LifeLink evidence.** GetRequiredTools and RequiresPersonalDataLookup steer ProcessMessageAsync before a final answer is returned.

**Interviewer follow-up.** What gap remains? A heuristic may miss unfamiliar phrasing, and the final text can still misinterpret retrieved facts.

**Spoken close.** The application insists on required reads for recognized questions before returning a final message.

### 9. [A42 · Why does the model lack authority to supply the donor ID?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a42)

Controller code passes the principal-derived identity when invoking the application agent. The tool registry accepts that server-owned value, and queries use it to load the current donor’s records. A tool name from the model never determines which user is authenticated.

**LifeLink evidence.** DonorAIController obtains the ID and DonorAgentToolService receives donorUserId from orchestration.

**Interviewer follow-up.** What should be asserted in tests? Tool results remain scoped to the signed-in principal and foreign IDs are never used for selection.

**Spoken close.** The model chooses from read capabilities. The authenticated request supplies the identity used to execute them.

### 10. [A43 · How should malformed structured extraction be handled?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a43)

A model can return prose, wrong JSON types or values unsupported by LifeLink. Constrain output, parse within the provider and route user-facing error states without storing partial requests. Regular creation still applies business validation to submitted fields.

**LifeLink evidence.** The extraction provider parses the model response and BloodRequestAIController exposes it to the request form.

**Interviewer follow-up.** Should the model’s confidence be treated as validation? Validate local types and rules independently.

**Spoken close.** I treat the extraction as an untrusted draft, parse it, show it for review, and validate again on submission.

### 11. [A44 · What configuration evidence proves Ollama is integrated without proving a hosted model exists?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a44)

Two typed HTTP client registrations resolve Ollama adapters which issue requests and process responses. Base address and model selection are configuration-dependent. A production API cannot rely on a developer-local model being reachable by default.

**LifeLink evidence.** Compare OllamaSettings and both providers with Program registration and deployment notes.

**Interviewer follow-up.** What would you verify? Effective config, DNS/reachability, model availability and sanitized provider logs.

**Spoken close.** The code invokes Ollama through real adapters. I would verify a reachable model for each environment before claiming it works there.

### 12. [A45 · What risks remain after validating tool names and limiting agent steps?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a45)

Allowlisted reads keep arbitrary commands and write operations outside the tool contract. Retrieved fields can still be sensitive, final answers can misstate them, and long prompts can pressure latency or cost. Apply data minimization, explicit deadlines and synthetic policy evaluations.

**LifeLink evidence.** The orchestration validates allowed names and sends read results to the provider. The tool service selects result shapes.

**Interviewer follow-up.** What would you log? Tool identifiers, timing and failure classes, with no prompts or personal fields by default.

**Spoken close.** The tool boundary constrains what can run. I would still evaluate output accuracy, minimize payloads and monitor latency.

### 13. [A46 · How does request-scoped conversation state affect model behavior?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a46)

The agent service initializes its message list for each processing call and adds model and tool messages while deciding. The UI can show previous messages in React state, which does not establish server-side cross-request memory. No persistent conversation store is evidenced.

**LifeLink evidence.** ProcessMessageAsync constructs its own message list. DonorAIAssistant.jsx manages UI messages.

**Interviewer follow-up.** How would you verify message history? Inspect the request DTO and provider message list across two synthetic calls.

**Spoken close.** The agent maintains context inside one request. UI history and persistent model memory are separate features.

### 14. [A47 · When would a deterministic workflow assistant be preferable to an LLM?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a47)

When a donor asks for known status or consequences, an explicit tool and rule-based summary may give lower latency and easier verification. The LLM is useful when wording is diverse and the answer can be grounded with uncertainty handling.

**LifeLink evidence.** ChatbotService handles known intents. DonorAgentService uses tools and a model for richer language.

**Interviewer follow-up.** What would justify an LLM? Better task completion on natural language without unacceptable latency or factual errors.

**Spoken close.** I would keep predictable status answers deterministic and use the model where language flexibility earns its cost.

### 15. [A48 · How would you add a model timeout and user-facing fallback without breaking donor actions?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a48)

Set a bounded time budget, propagate cancellation, and distinguish provider unavailability from invalid input. Show a fallback message and keep the ordinary donor dashboard actions available. Record timing and error classes without personal content.

**LifeLink evidence.** AI controller/provider calls are separate from invitation, response and donation actions. The browser uses a separate assistant feature.

**Interviewer follow-up.** What load should be tested? Compare dashboard latency with slow AI requests and assess per-instance resource contention.

**Spoken close.** I’d isolate AI timeouts and preserve the regular dashboard workflow as the reliable fallback.

### 16. [A49 · Why would an AI feature need explicit data retention decisions despite local hosting?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a49)

A local or private endpoint can still process and log identifiers, location and workflow data. Decide which tool fields are sent, what inference logs retain, whether users are informed and who can access them. Do not infer audit logging from an unused mapping.

**LifeLink evidence.** Tool result projection is application-owned. AIInteractionLogs exists in the SQL model without an observed active writer.

**Interviewer follow-up.** Does the AI log table prove input retention? Only mapping is evidenced. Confirm the writers and model logs separately.

**Spoken close.** I trace the fields sent to the model and verify retention instead of assuming local hosting solves it.

## Round 6 – Testing, DevOps and deployment

### 1. [Q14-1 · What is the test portfolio’s proven scope?](14_TESTING_AND_QUALITY_ASSURANCE_QA.md#q14-1)

The develop tree declares 151 xUnit cases across 11 classes. Moq covers service seams and the reviewed-donor fixture uses HTTP with SQLite and a synthetic principal. The previous audit’s testhost timed out before running cases and found no coverage report.

**LifeLink evidence.** LifeLink.Tests.csproj, service fixtures and ReviewedDonorsTests show the tools and test boundaries.

**Interviewer follow-up.** How many HTTP routes have a fixture? One unique verb/path pair in the develop inventory.

**Spoken close.** I can discuss 151 declared cases and one HTTP fixture. Runtime pass rate and coverage remain unmeasured.

### 2. [Q14-2 · Why is SQLite useful for reviewed donors and insufficient for spatial locking cases?](14_TESTING_AND_QUALITY_ASSURANCE_QA.md#q14-2)

The fixture exercises authorization, projections and relational query behavior through a real HTTP handler. SQLite does not reproduce SQL Server geography, UPDLOCK or deployment cookie behavior, so a SQL Server suite and browser deployment smoke tests would address those gaps.

**LifeLink evidence.** ReviewedDonorsTests creates an isolated fixture and uses a synthetic auth handler. DonorRepository and RequestResponseRepository use SQL Server-specific behavior.

**Interviewer follow-up.** What result would you retain? TRX, pinned SDK/runtime, schema version and coverage output if generated.

**Spoken close.** SQLite is useful for the reviewed-donor contract. I’d use SQL Server for concurrency and geography.

### 3. [Q15-1 · What does the Git graph show about development and release history?](15_GIT_AND_VERSION_CONTROL_QA.md#q15-1)

The develop ref includes the reviewed-donor feature. The Azure/Vercel deployment ref excludes it but contains CI and hosting configuration. Feature and milestone refs show incremental auth, workflows and AI additions. Author fields establish Git identity only.

**LifeLink evidence.** Use the archived deployment report and compare the two ref trees. Its linked source establishes the audited HEAD.

**Interviewer follow-up.** Does an author name establish personal ownership? Confirm the identity and use the relevant diff before making a first-person claim.

**Spoken close.** I distinguish what exists on develop from what is configured on the release branch and use commit evidence for attribution.

### 4. [Q15-2 · How would you prevent a documentation-only branch from staging unrelated work?](15_GIT_AND_VERSION_CONTROL_QA.md#q15-2)

Inspect tracked and untracked changes, stage explicit documentation paths, then review the complete cached diff and cached path list. Keep unrelated local files outside the index. A new remote ref should be published without force.

**LifeLink evidence.** The archived audit records pre-existing local artifacts and branch history. The documentation branch isolates analysis updates.

**Interviewer follow-up.** What if the remote branch exists? Inspect ancestry and content. Integrate compatible changes or report the conflict without overwriting it.

**Spoken close.** I stage paths intentionally, review the index independently of the worktree, and publish a dedicated branch.

### 5. [Q16-1 · What does the deployment workflow actually automate?](16_DEVOPS_AND_CICD_QA.md#q16-1)

On the deployment branch one GitHub Actions job checks out the repo, sets up .NET 10, restores, runs Release tests, publishes the API and deploys to Azure App Service. Its path trigger and workflow dispatch are defined in YAML. Live success is separate run evidence.

**LifeLink evidence.** Inspect deployment/azure-vercel:.github/workflows/deploy-api.yml. The tracked audit describes the six steps.

**Interviewer follow-up.** Does CI apply migrations? The YAML does not contain a schema migration step.

**Spoken close.** The branch configures six API release steps. I would use GitHub Actions run records to verify deployments.

### 6. [Q16-2 · What gate would most improve release confidence?](16_DEVOPS_AND_CICD_QA.md#q16-2)

Enforce build, tests and lint as separate checks. Capture results against the exact SHA. Add a scoped readiness and login smoke in an authorized staging environment and establish rollback. Keep production SQL migration review separate.

**LifeLink evidence.** The current Azure workflow gates publish on backend tests. The client manifest exposes lint/build, and the local audit reported lint errors.

**Interviewer follow-up.** Which checks already exist? The deployment YAML runs backend tests before publish. Additional gates are proposals.

**Spoken close.** I’d add frontend and branch-parity gates plus a staging smoke for authenticated browser traffic.

### 7. [Q17-1 · How is the application wired for Azure and Vercel?](17_CLOUD_AND_DEPLOYMENT_QA.md#q17-1)

Vercel serves static React assets and rewrites API and hub paths to Azure App Service. Azure SQL backs persistence and Hangfire. Production client URLs on the deployment ref are relative, and direct SPA navigation uses the catch-all rewrite.

**LifeLink evidence.** Inspect deployment/azure-vercel:LifeLink.Client/vercel.json and App Service workflow settings. Current develop uses local URLs.

**Interviewer follow-up.** How would you verify SignalR? Check negotiation and active transport in browser diagnostics in an authorized environment.

**Spoken close.** The documented topology is Vercel in front of an Azure API and Azure SQL, with relative browser URLs.

### 8. [Q17-2 · Why is setting up Azure SQL separate from deploying the API artifact?](17_CLOUD_AND_DEPLOYMENT_QA.md#q17-2)

The deployment ref has an EF baseline and SQL schema assets. The guide describes reviewing an existing database before recording the initial migration. The API workflow deploys published binaries and has no automatic migration execution.

**LifeLink evidence.** Inspect deployment/azure-vercel:LifeLink.Infrastructure/Data/Migrations and its deployment guide. Develop uses the scaffolded model.

**Interviewer follow-up.** Does registering an EF model create tables? Context registration alone does not apply migrations.

**Spoken close.** The API artifact and schema have to be aligned, and the deployment workflow handles the API artifact.

### 9. [A50 · How would you design a test that actually exercises the donor lock?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a50)

Use a disposable SQL Server database with a schema and constraints equivalent to the binding. Coordinate two simultaneous commands through independent scopes and DbContexts and assert only one active commitment remains. Retain outcomes, isolation and lock diagnostics.

**LifeLink evidence.** The response and invitation services call LockDonorForCommitmentAsync. Existing unit tests cover logical guards, not SQL lock behavior.

**Interviewer follow-up.** What counts as passing? State has one valid commitment and both commands return expected success or conflict outputs.

**Spoken close.** I’d test independent real SQL transactions competing on the same donor and assert the persisted invariant.

### 10. [A51 · Why does an explicit SQLite test identity help check the reviewed-donor contract?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a51)

The fixture creates synthetic roles so it can assert 401 without a principal and 403 for authenticated non-admin callers. It verifies the same controller role restriction at the HTTP boundary but bypasses production cookie handling and JWT validation.

**LifeLink evidence.** ReviewedDonorsTests uses a synthetic TestAuthenticationHandler and SQLite DbContext.

**Interviewer follow-up.** What would this test catch? Non-admin synthetic roles would stop receiving the intended denial.

**Spoken close.** The fixture proves the route makes the right access decision for supplied identities. A separate suite would test real sessions.

### 11. [A52 · How do you trace which code a deployment workflow is capable of shipping?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a52)

Read the deploy branch and workflow triggers, then inspect that revision’s tree and project references. Compare the deployment ref to develop by SHA, especially for features absent from the deployment branch, and link artifacts back to that SHA.

**LifeLink evidence.** The audit identifies the post-deployment reviewed-donor feature on develop and the workflow on deployment/azure-vercel.

**Interviewer follow-up.** What proves what is deployed now? A verified deployment record with its artifact SHA and a controlled route check.

**Spoken close.** I compare the deployed SHA with the development head and use the workflow configuration to understand the release boundary.

### 12. [A53 · Which evidence would prove the same-origin deployment fix worked?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a53)

Compare authenticated requests before and after routing through the frontend origin in a browser that enforces relevant cookie policy. Check that login sets the cookie, the following API request sends it successfully, and the hub negotiates across the rewrites. Record sanitized evidence and deployment SHA.

**LifeLink evidence.** The proxy commit and vercel.json establish configuration. The audit records the guide's observation as author-reported, not current deployment proof.

**Interviewer follow-up.** Does a 200 from cities prove the auth fix? The public city route proves reachability, while auth requires a protected follow-up call.

**Spoken close.** I would verify the exact protected follow-up and hub behavior through the deployed frontend origin.

### 13. [A54 · How would you release a schema change alongside a new backend feature?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a54)

Plan an additive schema change first, verify backups and existing data, then deploy code capable of reading the transitional schema. Confirm behavior from the exact artifact before removing old fields or constraints. Record rollback limitations when data is transformed.

**LifeLink evidence.** The deployment branch contains a baseline migration but its API job has no migration step. Repositories depend on SQL schema and stored procedures.

**Interviewer follow-up.** What if an existing Azure schema already contains the new field? Compare schemas and migration history and decide the baseline with an authorized migration process.

**Spoken close.** I would introduce backward-compatible schema first, verify the release, then contract once the older code is gone.

### 14. [A55 · Why is the current release authentication mechanism worth reviewing?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a55)

The deployment YAML references a publish-profile secret. Management should verify its target scope, rotation and access controls. An identity-based deployment could use short-lived credentials if the hosting and governance setup supports it.

**LifeLink evidence.** Inspect deployment/azure-vercel:.github/workflows/deploy-api.yml; the audit documents the secret reference without its value.

**Interviewer follow-up.** Does contents-read permission limit the Azure secret? GitHub token permissions and cloud credential scope are independent.

**Spoken close.** I verify the release credential’s scope and use explicit secret handling, with OIDC as a potential hardening step.

### 15. [A56 · How would you reproduce the prior audit's test results responsibly?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a56)

Use the pinned .NET SDK and a clean workspace, run the suite after dependencies restore and retain TRX and coverage output. Specify whether SQLite and real SQL fixtures are authorized. The prior attempt timed out before any verdicts.

**LifeLink evidence.** global.json pins the SDK. Tests project references xUnit and coverlet. The quality audit records frontend build, lint and test limits.

**Interviewer follow-up.** How do you report it? Report the aborted run and zero executed, with pass rate and coverage unmeasured.

**Spoken close.** I would repeat from the same SHA and retain the actual test artifacts before assigning pass counts.

### 16. [A57 · What is the minimal useful smoke test sequence for this deployment?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a57)

Check browser storefront and SPA deep link, API liveness/readiness, a cheap public route and one protected read using a synthetic role. Confirm hub negotiation and only test job or write workflows with authorization in a controlled environment. Retain SHA and environment.

**LifeLink evidence.** Vercel rewrites, health endpoints, cities and auth/session sources provide test entry points.

**Interviewer follow-up.** Where would you look? Check the Vercel fallback and verify the fetched static versus API paths.

**Spoken close.** I check static routing, API and SQL readiness, then a protected browser path and SignalR negotiation.

### 17. [A58 · How can a Git-based release process lose a reviewed feature despite successful CI?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a58)

The deployment workflow can run successfully on a branch that lacks a feature merged to develop. Fix the release selection or reconcile commits after reviewing scope, and verify the artifact commit before interpreting endpoint behavior.

**LifeLink evidence.** The dashboard feature and its fixture exist on develop but are absent from the audited deployment ref.

**Interviewer follow-up.** Does the workflow target develop? The audited deployment YAML targets the deployment branch for push triggers.

**Spoken close.** CI success says that the selected SHA passed. I verify whether that SHA contains the intended feature before release.

### 18. [A59 · What does the absence of Docker or IaC imply for reproducibility?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a59)

Repository evidence includes app configuration, a hosted workflow, SQL assets and Vercel rules. It does not establish a Docker image, Compose definition or Terraform/Bicep plan. Settings created through hosted dashboards need their own authorized record.

**LifeLink evidence.** Use the deployment inventory and workflow plus package and SDK manifests.

**Interviewer follow-up.** What should be recorded first? Runtime version, routing, database dependencies and sanitized environment key names.

**Spoken close.** The repo has versioned release plumbing, and I would add infrastructure definitions if environment recreation needs to be repeatable.

## Round 7 – Advanced production troubleshooting

### 1. [Q19-1 · What can the liveness and readiness routes actually tell you?](19_LOGGING_AND_MONITORING_QA.md#q19-1)

The live route selects a self check. Readiness includes SQL connectivity. Both can return data while the host is running. Registering Hangfire recurring jobs before serving can make SQL an early startup dependency.

**LifeLink evidence.** HealthCheckEndpointExtensions maps the routes and SqlServerHealthCheck calls CanConnectAsync.

**Interviewer follow-up.** Does connectivity prove stored procedures exist? A connection probe does not validate all schema or account permissions.

**Spoken close.** I use liveness to see whether the process responds and readiness to verify the SQL dependency is reachable.

### 2. [Q19-2 · What operational logging is present and what evidence is missing?](19_LOGGING_AND_MONITORING_QA.md#q19-2)

ILogger events exist around selected services and jobs. Hangfire exposes a protected dashboard and the guide describes Azure Log Stream. The repository does not establish App Insights instrumentation, centralized traces, alerting or uptime history.

**LifeLink evidence.** BloodRequestService, jobs and the Hangfire dashboard filter show source evidence. Deployment evidence is archived.

**Interviewer follow-up.** What identifiers should be logged? Correlate an opaque workflow ID and event type. Avoid tokens and unnecessary personal data.

**Spoken close.** I can show application logging and job visibility. SLOs and centralized monitoring still need evidence.

### 3. [Q20-1 · How would you investigate login success followed by a dashboard 401?](20_TROUBLESHOOTING_AND_PRODUCTION_SCENARIOS_QA.md#q20-1)

Inspect cookie attributes and whether the browser actually sent the cookie on the next call. Compare request origin, build-time URL, proxy rewrites and API token validation. Use test accounts and omit cookie values from diagnostics.

**LifeLink evidence.** Develop uses localhost and SameSite=Lax. The deployment branch changed to relative paths through Vercel and has a different cookie configuration.

**Interviewer follow-up.** How would you separate expired token from absent cookie? Examine whether the cookie was sent and check server authentication diagnostics without logging credentials.

**Spoken close.** I’d trace cookie delivery and origin through the browser and proxy, then check token validation on the API.

### 4. [Q20-2 · How would you debug an incorrect request fulfillment count?](20_TROUBLESHOOTING_AND_PRODUCTION_SCENARIOS_QA.md#q20-2)

Compare confirmed donations with the requested unit count and reported domain status using authorized read-only queries. Trace pending/disputed records and the transaction that recalculates the status. Reproduce with synthetic records if real production data is sensitive.

**LifeLink evidence.** DonationService updates confirmation, counts confirmed donations and persists the request and cooldown changes. BloodRequestService maps progress.

**Interviewer follow-up.** Which records qualify toward fulfillment? Requester-confirmed donations contribute. Acceptance alone represents commitment.

**Spoken close.** I compare the displayed progress with confirmed donation records and the transaction that updates request state.

### 5. [A60 · How would you diagnose missing notifications when the request row exists?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a60)

Follow the request identifier through job creation, job status, eligibility, inbox insert and SignalR push. A missing job differs from a no-candidate result or a disconnected browser. Reproduce with synthetic users before changing production state.

**LifeLink evidence.** BloodRequestService queues outreach, the job queries eligible donors, and SignalRNotificationService stores and publishes events.

**Interviewer follow-up.** What if the inbox record exists? Check query permissions, client fetch and live connection behavior.

**Spoken close.** I inspect evidence for each stage, then retry only the stage that needs recovery.

### 6. [A61 · What is the difference between a failing job and a failing recipient notification?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a61)

Typical job-level failures can trigger Hangfire retries, while individual recipient failures caught inside the loop can be logged and allow the job to complete. Review persisted inbox rows and intended recipients to determine partial delivery.

**LifeLink evidence.** BloodRequestDonorNotificationJob has an automatic retry attribute and per-recipient logging in its fan-out loop.

**Interviewer follow-up.** Does a green job mean every intended recipient saw it? Verify recipient persistence and client receipt separately.

**Spoken close.** I distinguish scheduler completion from recipient delivery and inspect the recipient-level events.

### 7. [A62 · What happens if an expiry reminder is marked sent before delivery fails?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a62)

Inspect the conditional mark operation, delivery call and exception handling. If the marker is committed before publication fails, a later scan can skip that reminder. A persisted reminder event or recoverable status can separate reservation from successful dispatch.

**LifeLink evidence.** BloodRequestExpirationJob.TryMarkExpirationReminderSentAsync flow uses BloodRequestRepository and notification delivery.

**Interviewer follow-up.** Would moving the marker after send solve every case? It can produce duplicates if the process exits after delivery and before the update.

**Spoken close.** I examine the ordering and require a recoverable record or deduplication strategy for a strict delivery guarantee.

### 8. [A63 · How would you tell a spatial query regression from a data eligibility change?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a63)

Hold request coordinates, radius and filters constant. Compare eligible records and their statuses first, then use actual query plans, logical reads and duration on representative synthetic data. Keep SQL and model revision metadata.

**LifeLink evidence.** DonorService builds the matching inputs and DonorRepository pushes filters, distance and paging to SQL.

**Interviewer follow-up.** What is a likely evidence source? Sanitized filter inputs, eligibility counts and execution plans.

**Spoken close.** I would validate the inputs and eligible population before treating the symptom as a query performance issue.

### 9. [A64 · How could per-result confirmation counts affect a large open-request page?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a64)

If the service maps each result by querying a confirmed count, SQL round trips can grow with page size. Capture database command counts before optimizing. A grouped count for all page IDs or a projected aggregate can reduce round trips while preserving visibility rules.

**LifeLink evidence.** BloodRequestService.GetOpenRequestsAsync calls MapToResultAsync, which asks the donation repository for confirmed progress.

**Interviewer follow-up.** How would you benchmark? Compare command count and latency at a few page sizes with the same dataset.

**Spoken close.** I would measure command fan-out and consider a grouped aggregate if requests scale linearly with page size.

### 10. [A65 · How do you diagnose repeated 429 responses behind a proxy?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a65)

Check which limit policy applied, whether Retry-After is present, and how the ingress resolves the remote IP. Correlate requests by a safe identifier. Distinguish legitimate traffic bursts from clients collapsing into one partition.

**LifeLink evidence.** Program uses global and named limiters and reads RemoteIpAddress. Deployment implementation includes forwarded headers.

**Interviewer follow-up.** Should you disable the limiter incident-wide? First identify the partition and adjust thresholds or routing safely through authorized configuration.

**Spoken close.** I verify the applied limit and client partition before tuning the rule.

### 11. [A66 · How would you respond to slow Ollama calls during a dashboard incident?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a66)

Compare AI call latency and timeouts against core API timings. Inspect provider configuration and resource saturation, then use existing non-AI workflow controls while investigating. Avoid sending personal prompts to logs.

**LifeLink evidence.** Donor agent and request AI use typed clients. Ordinary request and invitation endpoints have independent paths.

**Interviewer follow-up.** What signal distinguishes provider slowness? Compare upstream timings with API-level duration and error class.

**Spoken close.** I isolate model latency and preserve core dashboard operations while measuring the integration impact.

### 12. [A67 · How would you diagnose SQL health passing but admin operations failing?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a67)

Readiness calls CanConnectAsync; the admin repositories call specific procedures and require their own role and database permissions. Check the application error code, schema version, procedure existence and execution privileges before altering network or database configuration.

**LifeLink evidence.** SqlServerHealthCheck checks connectivity. AdminRepository calls fixed SQL procedures and AdminController requires the Admin role.

**Interviewer follow-up.** What other check distinguishes auth? Compare the HTTP outcome and server logs for authorization versus SQL execution.

**Spoken close.** Readiness proves SQL is reachable. I would separately check the Admin policy and stored-procedure contract.

### 13. [A68 · How should a rollback plan account for database and background-job changes?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a68)

Identify the exact release SHA and artifact, check backward compatibility against schema and saved Hangfire jobs, and prefer reverting application traffic before considering a database restore. Preserve audit trails and investigate whether already-sent notifications need compensation.

**LifeLink evidence.** The deploy YAML updates App Service and the API starts SQL-backed jobs. Production tables and job storage persist independently of the artifact.

**Interviewer follow-up.** What would you verify in staging? Old and new versions can process the expected job types during rollout and rollback.

**Spoken close.** I plan rollback for the API artifact and verify schema and queued job compatibility separately.

### 14. [A69 · What would you measure before moving to a distributed cache and SignalR service?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a69)

Measure cache hit ratio and stale reads across replicas, publish-to-receipt latency, dropped connections and SQL load. Compare a single-replica baseline with controlled multi-replica behavior. Use representative synthetic clients and document which state was instance-scoped.

**LifeLink evidence.** DonorCacheVersion, memory cache DI and the SignalR registration are process-local seams in the current source.

**Interviewer follow-up.** Which claim can be made now? The source has process-local state and live messaging. Measured cross-replica behavior is not available.

**Spoken close.** I would prove the real multi-instance failure mode before adding distributed services.

### 15. [A70 · What logs should be retained when debugging an authenticated browser issue?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a70)

Capture request URLs without sensitive query values, timestamps, response status, trace IDs, effective origin and whether a cookie was present. Redact cookie values, tokens, addresses and donor coordinates. Correlate sanitized browser and server observations.

**LifeLink evidence.** Axios failure normalization, AuthController cookie handling and deployment diagnostics are the relevant stages.

**Interviewer follow-up.** What should be excluded from screenshots and logs? Recovery URLs and raw credential-bearing headers.

**Spoken close.** I capture sanitized metadata and a trace ID, then reproduce the issue with synthetic credentials.

### 16. [A71 · How would you prioritize three concurrent incidents in this app?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a71)

Start by distinguishing core coordination errors from optional assistance and UI-only issues. A widespread authorization or persistence failure outranks a draft-model outage. Use readiness, protected synthetic reads, job status and recent deploy SHA to classify each issue.

**LifeLink evidence.** Health probes, authorization in startup, job logs and isolated Ollama adapters provide different signals.

**Interviewer follow-up.** How do you communicate quickly? State affected workflow, observed evidence, mitigation and unverified scope.

**Spoken close.** I prioritize the core state and access paths, then diagnose optional AI and affected clients independently.

### 17. [A72 · How can pending or disputed donations skew a business KPI if modelled incorrectly?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a72)

Count fulfilled requests or units from confirmed records and document the observation window. Keep accepted, awaiting confirmation and disputed states as separate metrics. Determine whether expired and reopened requests share the same analytical identity.

**LifeLink evidence.** DonationService calculates confirmed totals and BloodRequest state reflects progress. Reopening retains request history.

**Interviewer follow-up.** What event time matters? Define whether the report uses request creation, confirmation or fulfillment time and document it.

**Spoken close.** I distinguish accepted interest from confirmed donation and define the reporting window around that invariant.

### 18. [A73 · How should UTC and local time be handled in incident correlation?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a73)

Compare backend and SQL records in UTC, then show local time only at the presentation boundary. Capture the timestamp source when diagnosing job schedules or expiry sequence. Keep calendar-day cooldown decisions separate from instant-based windows.

**LifeLink evidence.** ExpiryJob, BloodRequestService and model defaults provide timestamp references; DonorCooldownPolicy uses a date boundary.

**Interviewer follow-up.** What else should you check? Check scheduler cadence and server clock in addition to UI formatting.

**Spoken close.** I correlate event times in UTC and treat calendar-day cooldown as its own rule.

### 19. [A74 · How would you trace overlapping job execution after a redeploy?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a74)

Check the job’s persisted states, worker IDs, retries, scheduled interval and affected data rows. Identify whether two workers processed the same logical recipient or two schedules fired for different windows. Use conditional state guards and deduplication keys where repeated execution matters.

**LifeLink evidence.** Program registers the recurring expiration job and SQL-backed Hangfire. Expiry and notification jobs implement their own guards and retry behavior.

**Interviewer follow-up.** Would pausing all workers solve the issue? It can limit immediate duplication and also delays valid work. Diagnose and apply a scoped mitigation.

**Spoken close.** I compare persisted attempts with logical event IDs and verify whether state guards should have prevented the duplicate.

### 20. [A75 · What first measurements would support an availability claim after deployment?](22_ADVANCED_PROJECT_SPECIFIC_QA.md#a75)

Record readiness and a protected synthetic workflow from a monitor with expected intervals, then calculate successful scheduled checks and account for missing observations. Keep incident and deployment windows, and identify which prerequisites the probe exercises.

**LifeLink evidence.** The existing routes provide local liveness/readiness. The audit found no independent uptime history or current provider run evidence.

**Interviewer follow-up.** Can you infer uptime from a working demo? A single observation is insufficient for a windowed metric.

**Spoken close.** I would measure availability over a stated window with probes for both dependency readiness and an authenticated user path.
