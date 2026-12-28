# Understanding SQL Server Transactions and Concurrency — LifeLink’s Workflow Invariants

**Reading path.** Start with what can go wrong when requests overlap, then trace donation finalization and two competing types of donor acceptance. Source links refer to the application baseline inherited from `develop` at `09c5fd5`. Examples are designed for synthetic or disposable environments.

## 1. Why transactions and concurrency matter

Suppose the final required unit is still unconfirmed. Two users act nearly simultaneously. Each sees the same original state. If both validate it and later write independently, the status and counts can disagree with the actual donations. A transaction controls whether related changes become visible together. A concurrency strategy determines what competing transactions may observe and which operation wins.

| ACID property | What it means in practice |
| --- | --- |
| Atomicity | Committed state includes all required changes, or the transaction rolls them back |
| Consistency | Declared database constraints and correctly applied business rules preserve valid states |
| Isolation | Overlapping transactions behave within a defined visibility and locking model |
| Durability | Once committed, data is retained according to the database’s durability and recovery settings |

A transaction cannot infer full business rules from intent. SQL Server can enforce uniqueness of a request/donor pair. Determining whether the same donor has an existing accepted commitment on a different request spans multiple tables and needs additional coordination. SMTP and SignalR effects outside the transaction have independent delivery outcomes.

## 2. Common anomalies and invariants

| Issue | Example |
| --- | --- |
| Dirty read | Another operation sees a confirmation that eventually rolls back |
| Nonrepeatable read | Two reads of a donor’s availability inside one transaction see different committed values |
| Phantom | A second predicate query sees a new matching accepted invitation |
| Lost update | A concurrent writer overwrites work based on an earlier value |
| Write skew | Two transactions both see “no active commitment” and write to different tables, violating a cross-table rule |
| Deadlock | Transaction A owns one resource and waits for B’s resource while B waits for A’s |

A request lock can coordinate authors of the same request. A donor lock can coordinate different requests competing for one donor. A uniqueness constraint protects a specific key combination. These controls solve related but different problems.

## 3. SQL Server isolation and locks

| Isolation mode | Typical visibility and implication |
| --- | --- |
| Read Uncommitted | Can read uncommitted changes. Unsuitable for ordinary eligibility decisions |
| Read Committed | Prevents dirty reads. Separate statements can see different committed results. Engine settings determine locking vs row-versioned reads |
| Repeatable Read | Holds protection for data already read for the transaction, while a new row can still appear in a matching predicate |
| Serializable | Protects qualifying predicate ranges where needed and gives serializable semantics, with greater blocking potential |
| Snapshot | Uses a transaction-level versioned view and can reject conflicting writes. A consistent view alone does not serialize every cross-row invariant |
| Read Committed Snapshot | Implements read committed with statement-level row versions when enabled in the database |

A shared lock supports reads, an update lock coordinates an intent to update, and an exclusive lock protects a write. SQL Server chooses resources such as index keys, rows or pages and can escalate locks. `UPDLOCK` requests update locks on the read and holds them through the transaction. `HOLDLOCK` applies serializable semantics to the referenced table in that scope. These hints in LifeLink apply to their specific reads. The unit-of-work transaction does not explicitly set Serializable, and the deployed database’s isolation configuration was not verified. [SQL Server locking and row versioning](https://learn.microsoft.com/sql/relational-databases/sql-server-transaction-locking-and-row-versioning-guide?view=sql-server-ver16), [table hints](https://learn.microsoft.com/sql/t-sql/queries/hints-transact-sql-table?view=sql-server-ver17)

## 4. Pessimistic, optimistic and set-based control

**Pessimistic coordination** acquires locks before validating and writing. Use it where concurrent conflicting attempts are important and protecting a shared resource is clear. Keep the lock scope short. **Optimistic concurrency** compares a version observed at read time to the current version at write time. EF can use `rowversion` with `IsRowVersion()` and surface `DbUpdateConcurrencyException` if the tracked update affects no row. LifeLink does not configure that token in the inspected model. A SQL **conditional update** also detects a changed state by including the expected state in the WHERE clause and checking rows affected.

This generic SQL example concerns an authorized application action on a toy table. It changes a status only from the expected state.

```sql
UPDATE dbo.ExampleRequests
SET Status = 'Closed'
WHERE Id = @requestId AND Status = 'Open';

SELECT @@ROWCOUNT AS RowsChanged;
```

The update and eligibility check are one statement. Zero rows is a legitimate outcome that needs interpretation. A separate SELECT followed by an unconditional UPDATE would leave a timing gap. For multiple related records, combine the relevant statements in a transaction and choose a coordination strategy for each shared invariant. [EF Core concurrency](https://learn.microsoft.com/ef/core/saving/concurrency), [EF Core transactions](https://learn.microsoft.com/ef/core/saving/transactions)

## 5. LifeLink’s unit of work and lock repository methods

Application defines `IUnitOfWork.ExecuteInTransactionAsync` around a delegate. Infrastructure opens the EF database transaction, invokes that delegate with the cancellation token, commits on successful completion and attempts rollback before rethrowing on error.

Actual excerpt from `UnitOfWork.ExecuteInTransactionAsync`.

```csharp
await using var transaction =
    await _context.Database.BeginTransactionAsync(
        cancellationToken);

try
{
    await operation(cancellationToken);
    await transaction.CommitAsync(cancellationToken);
}
catch
{
    await transaction.RollbackAsync(cancellationToken);
    throw;
}
```

The services choose the delegate’s business scope. Repositories resolved from the same DI scope use the same `LifeLinkDbContext`. Their `SaveChangesAsync` calls and set-based writes participate in that context’s active transaction. A repository SaveChanges is therefore an SQL flush, with final commit still controlled by the outer transaction. This wrapper has no explicit retry or deadlock translation. If rollback itself fails or the supplied token is already cancelled, error propagation deserves separate handling. [Unit-of-work interface](../../LifeLink.Application/Interfaces/Repositories/IUnitOfWork.cs), [implementation](../../LifeLink.Infrastructure/Repositories/UnitOfWork.cs), [startup registration](../../LifeLink.Api/Program.cs#L343)

| Method | Resource and purpose |
| --- | --- |
| `BloodRequestRepository.GetByIdForUpdateAsync` | BloodRequests row/key for request-scoped decisions and follow-up operations |
| `DonationRepository.GetByIdForUpdateAsync` | Donation row/key, reloaded after parent locking in the finalization path |
| `DonorInvitationRepository.GetByIdForUpdateAsync` | Invitation row/key so the response operation can act on current invitation state |
| `RequestResponseRepository.LockDonorForCommitmentAsync` | Shared DonorProfiles lock and availability check before commitment lookup |
| `DonorCooldownRepository` locked reads and `MarkDonationCompletedAsync` | Donor profile consistency for availability/cooldown updates |

A `FromSqlInterpolated` call passes the ID as a parameter and composes the query around the hinted read. The SQL locking behavior comes from the provider and transaction. An EF tracking flag on its own is not a SQL concurrency lock. [Request repository](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L56), [donor lock](../../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs#L192), [cooldown repository](../../LifeLink.Infrastructure/Repositories/DonorCooldownRepository.cs)

## 6. Trace donation confirmation and status

1. The donor route `POST /api/donations/blood-requests/{bloodRequestId}/confirm` requires `DonorOnly`. `DonationService.ConfirmDonationByDonorAsync` transactionally locks the request, checks its deadline/status, resolves the donor profile, checks accepted response or invitation, rejects duplicates and tests active donation capacity. The capacity count includes pending requester confirmation and Confirmed records.
2. The donor submission adds a `PendingRequesterConfirmation` donation, saves and commits. The notification to the requester is awaited afterward. Pending participation has not changed fulfilled units.
3. The requester uses `PATCH /api/donations/{donationId}/confirm` or `/dispute` under `RequesterOnly`. `UpdateDonationConfirmationAsync` reads the donation to find its request ID, takes the request update lock, checks ownership and cancellation, then locks and rereads the donation.
4. Domain methods `Donation.ConfirmByRequester` or `DisputeByRequester` enforce the pending-state precondition. The repository persists the decision before counting `Confirmed` rows in the same transaction.
5. The service changes the request to Fulfilled when confirmed units reach the requested amount, or changes Open to PartiallyFulfilled if some units are confirmed. A confirmation also calls `MarkDonationCompletedAsync` to write last donation date and availability under a donor lock. A dispute does not trigger that cooldown write.
6. The unit of work commits all those changes together. A missing donor account at the final lookup or an invalid transition can throw before commit. After commit, `NotifyUserAsync` attempts the appropriate confirmation/dispute notification. A failed send cannot roll back the earlier transaction.

**Edge case to verify.** The requester path explicitly rejects Cancelled, and has no blanket Expired check. Its domain `BloodRequest.UpdateStatus` does not allow Expired → Fulfilled. On the inspected code path, a confirmation reaching the threshold while the stored status is Expired can hit that transition check and roll back. When confirmed units stay below the threshold, the PartiallyFulfilled branch runs only from Open, so the method can confirm while the request status remains Expired. This is source reasoning, not an observed production trace.

[Donation routes](../../LifeLink.Api/Controllers/DonationsController.cs), [service](../../LifeLink.Application/Services/DonationService.cs#L163), [donation entity](../../LifeLink.Domain/Entities/Donation.cs), [request transition rules](../../LifeLink.Domain/Entities/BloodRequest.cs), [confirmed/active counts](../../LifeLink.Infrastructure/Repositories/DonationRepository.cs#L63)

```mermaid
sequenceDiagram
    actor R as Request owner
    participant C as DonationsController
    participant S as DonationService
    participant U as UnitOfWork and repositories
    participant DB as SQL Server
    participant N as Notification service
    R->>C: PATCH confirm or dispute
    C->>S: Donation ID and requester ID
    S->>U: Start transaction and locate parent request
    U->>DB: Lock request then reload and lock donation
    S->>S: Verify owner and apply donation transition
    U->>DB: Save decision and count confirmed donations
    U->>DB: Apply eligible request status and donor changes
    U->>DB: Commit all database changes
    S->>N: Notify donor after commit
    S-->>C: Return workflow result
```

## 7. Trace competing response and invitation acceptance

**Response path.** `RequestResponseService.UpdateResponseStatusAsync` initially reads the response to identify the request. It starts a transaction, locks the request, checks requester ownership and active status/deadline, and rereads the response. For acceptance it checks group compatibility, locks the donor through `LockDonorForCommitmentAsync` and calls `HasOtherActiveCommitmentAsync` excluding this response ID. A competing accepted commitment produces an exception before the response write. Accepting a response leaves request fulfillment to the donation workflow.

**Targeted invitation path.** `DonorInvitationService.RespondToInvitationAsync` scopes the invitation to the authenticated donor account, locks the invitation row, reads the parent request through ordinary `GetByIdAsync` and checks its active state before the acceptance branch. It then takes the same donor lock, rechecks verification/availability and searches for active commitments without a response ID exclusion. It accepts or declines the invitation under the transaction and notifies the requester after commit.

`HasOtherActiveCommitmentAsync` queries both accepted responses and accepted invitations on Open/PartiallyFulfilled requests whose deadlines are still in the future. This check is narrower in purpose than reading nearby candidates and is not the same predicate as the search query, which can exclude terminal donation cases from its definition of an outstanding commitment. The common donor lock protects the cross-workflow donor decision for cooperating acceptance paths. It does not prove all invitation-vs-request closure races are eliminated. The invitation acceptance path does not take the parent request update lock or reread parent state after acquiring the donor lock. Validate that interaction with an isolated integration test before claiming stronger guarantees.

[Response acceptance](../../LifeLink.Application/Services/RequestResponseService.cs#L170), [invitation acceptance](../../LifeLink.Application/Services/DonorInvitationService.cs#L191), [commitment queries](../../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs#L218), [nearby comparison](../../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L527)

```mermaid
flowchart TD
    A["Requester accepts a response"] --> AR["Lock and validate the request, reread response"]
    B["Donor accepts a targeted invitation"] --> BI["Lock invitation and read parent request"]
    AR --> L["Acquire shared donor profile update lock"]
    BI --> L
    L --> Q["Check for active accepted commitments in both tables"]
    Q -->|Conflicting commitment| X["Reject and roll back"]
    Q -->|No conflict and other guards pass| S["Save domain transition and commit"]
    S --> N["Notify after transaction"]
```

Actual query excerpt from `RequestResponseRepository.LockDonorForCommitmentAsync`.

```csharp
var donor = await _context.DonorProfiles
    .FromSqlInterpolated($"""
        SELECT *
        FROM dbo.DonorProfiles WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = {donorId}
        """)
    .AsTracking()
    .FirstOrDefaultAsync(cancellationToken);
```

The parameterized lookup is executed before the active-commitment predicates. The repository rejects a missing or unavailable profile. The same donor profile ID addresses the lock regardless of which request or participation table the caller is working with. It is the later application transaction commit or rollback that ends the intentionally held lock. [Lock method](../../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs#L192)

## 8. Other LifeLink guards and their limits

| Workflow | Source mechanism | Important boundary |
| --- | --- | --- |
| Request cancel | Lock parent, collect affected pending recipients, update request and cancel/withdraw pending related records in one transaction | Notifications happen afterward. An already elapsed active request follows the separate expired-state branch |
| Request reopen | Lock request, check ownership/expiry, determine confirmed units and reset deadline/reminder workflow state | Any new outreach enqueue follows commit |
| Expiry sweep | `TryExpireAsync` matches current Open/PartiallyFulfilled, deadline and ID and checks the affected count | Repeated scans can no-op. Notification intent is not atomically written with the expiry update |
| Password recovery | `AuthRepository.ResetPasswordAsync` matches an unexpired token hash and clears reset fields in the same SQL update | A later repeat no longer matches after successful consumption |
| Uniqueness | Model indexes on identity and request/donor pairs | Multiple distinct pairs remain valid. The shared donor commitment rule requires workflow coordination |

[Cancel and reopen](../../LifeLink.Application/Services/BloodRequestService.cs#L291), [expiry repository](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L188), [conditional reset](../../LifeLink.Infrastructure/Repositories/AuthRepository.cs#L69), [EF model](../../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs), [Hangfire guide](04-HANGFIRE-BACKGROUND-JOBS-LEARNING-GUIDE.md)

## 9. Production trade-offs and verification

- **Blocking versus deadlocks.** Ordinary blocking can end when a transaction commits. A deadlock is a cycle and SQL Server selects a victim. Consistent resource ordering, succinct transactions and selective indexes reduce risk. The actual query plan and database setting matter.
- **Retries.** A deadlock victim can be retried only with fresh state and attention to effect replay and unknown commit outcome. Keep external effects outside the transaction, use idempotency or durable intent where needed, and retry a coherent unit rather than just its last update. No SQL retry policy was found in the inspected startup.
- **Alternatives.** A rowversion can detect competing writes to one record. A serializable transaction can protect a key range if a useful index and access pattern exist. A separate unique active-reservation row could encode a donor invariant differently. Adding a mechanism changes contention and database/schema requirements.
- **Verification.** The mocked request-response service test proves that the code requests a lock and rejects a simulated competing commitment. It does not open SQL Server transactions. Use a disposable SQL Server fixture with separate contexts and synthetic requests. Coordinate parallel starts, assert final rows and one effective winner, and check rollback with freshly loaded records. Verify invitation/cancellation and expiry finalization separately.
- **Operational evidence.** Check isolation settings, index/schema state, transaction duration, SQL execution plans, deadlock graphs and queue lag on authorized environments. The source demonstrates SQL statements and their intended invariants. Production lock waits, deadlock rates, retries and delivery outcomes remain unverified.

[Commitment test](../../LifeLink.Tests/Services/RequestResponseServiceTests.cs#L428), [testing guide](03-XUNIT-MOQ-TESTING-LEARNING-GUIDE.md), [EF Core guide](08-EF-CORE-LEARNING-GUIDE.md)

## 10. Interview preparation

### Beginner

1. **What is a transaction?** It groups database operations around a commit decision. A donation confirmation and its required changes should take effect together when they share the same transaction.
2. **What is atomicity?** It is the all-or-nothing property of a transaction. If a required write fails before commit, related writes should roll back together.
3. **What is consistency?** It is the preservation of defined constraints and business rules across valid states. Database and application checks often share responsibility.
4. **What is isolation?** It defines what concurrent transactions may observe and how they interact. Stronger isolation can prevent more anomalies at an execution cost.
5. **What is durability?** It means committed data survives according to database persistence and recovery settings. It is separate from guaranteeing delivery to an external service.
6. **What is a commit?** It finalizes a transaction’s database work. Other calls after commit can fail independently.
7. **What is a rollback?** It undoes uncommitted work in the transaction. It cannot undo an independent SMTP or SignalR action already sent.
8. **What is a database lock?** It is SQL Server’s coordination mechanism for access to a resource. Lock mode and duration influence which concurrent work can proceed.
9. **What is blocking?** One transaction waits for a conflicting resource held by another. When the holder commits or rolls back, the waiting operation can typically proceed.
10. **What is a deadlock?** Transactions form a cycle of incompatible waits. SQL Server resolves it by choosing a victim.
11. **What is a dirty read?** It observes another transaction’s uncommitted data. The reader can make a decision based on changes that later disappear.
12. **What is a nonrepeatable read?** Rereading the same row can yield different committed values within one transaction. The isolation level determines whether that is possible.
13. **What is a phantom?** Repeating a query predicate returns a changed membership after another transaction inserts or updates matching rows. It concerns the set of results, not just one record value.
14. **What is a lost update?** A writer overwrites another change after making assumptions from older data. Conditional writes or coordination can detect or prevent it.
15. **What is optimistic concurrency?** Read normally and detect a conflict when writing with the expected version or state. It works well when conflicts are relatively uncommon or cheap to handle.
16. **What is pessimistic concurrency?** Use locks before making a sensitive read/write decision. It is useful when you must serialize conflicting operations around a known resource.
17. **What does a unique index protect?** It prevents duplicate key combinations. It says nothing about a different key or cross-table invariant unless that invariant is encoded in the key model.
18. **What is an affected-row count?** It tells how many records matched and were modified by a statement. A zero result can be an important concurrency outcome.
19. **What is a unit of work?** A boundary for coordinating related database work. LifeLink uses an application contract implemented with an EF Core transaction.
20. **Why keep notifications outside a transaction?** Sending can be slow and independent of SQL rollback. The trade-off is a separate handoff window after the durable state change.

### Intermediate

1. **What does Read Committed protect?** It prevents dirty reads. It can still allow changes to become visible between statements and may use locks or row versions depending on database settings.
2. **How does Read Committed Snapshot differ from Snapshot isolation?** RCSI gives read-committed statements versioned views. Snapshot uses a transaction-level view and has its own write conflict semantics.
3. **What does Serializable protect?** It provides semantics equivalent to an appropriate serial execution, including predicate-range protection when needed. The cost can be blocking and more coordination.
4. **Why can a snapshot still permit write skew?** Two transactions may read the same consistent state but write different rows. A business invariant crossing those rows needs a shared lock, constraint or different coordination.
5. **What does UPDLOCK do?** It requests update locks for a read and holds them through the transaction. This helps serialize writers that will later modify the same logical resource.
6. **What does HOLDLOCK do?** It gives Serializable-like semantics for the referenced table under the query/transaction scope. It does not globally set isolation for unrelated queries.
7. **Why not say UPDLOCK always locks a literal row?** The engine may lock keys or pages and can escalate. Explain the logical resource and confirm physical locking with SQL evidence.
8. **Why acquire a lock before validation?** A decision based on mutable data can become stale before the write. A cooperating lock strategy ensures competing actions cannot both make the decision independently.
9. **How does a conditional update handle races?** The same statement tests the expected state and changes it. The losing operation sees zero rows affected instead of blindly writing stale state.
10. **How does EF rowversion-based concurrency work?** EF compares the original version against current database state in its write predicate. A mismatched version causes no affected row and a concurrency exception.
11. **Why isn’t one SaveChanges enough for every workflow?** It makes that save atomic under the provider, but the workflow might have several saves, reads and decisions that need a shared transaction.
12. **How do repositories share a transaction?** They use the same scoped DbContext, or explicitly share the underlying transaction when supported. A separate scope/context is not automatically included.
13. **Why reread an entity after acquiring the relevant lock?** An initial read may have changed while the transaction waited. A locked read can check the state used for the authoritative decision.
14. **When is a queue not a transaction?** A queue stores a message and a worker executes later. Job persistence does not automatically share the business database commit even when SQL Server is used for both stores.
15. **What is an outbox?** It records outbound intent in the same database transaction as a business change. A later dispatcher sends the message with an idempotent or deduplicated processing strategy.
16. **Why distinguish a rollback from compensation?** Rollback cancels uncommitted local writes. Compensation is a later business action that counteracts an effect already committed or externalized.
17. **How can idempotency help retries?** It avoids repeated business effects if a caller resubmits or a worker reruns. Use a durable operation identity or guarded state transition as appropriate.
18. **What is a lock timeout?** It is a limit on how long a statement waits for a lock under configured rules. It differs from a deadlock victim and from an HTTP request timeout.
19. **How do you reason about timeout after commit?** The caller may not know if a request succeeded. Check durable state or use an idempotent submission protocol before replaying the action.
20. **How should an integration test read final database state?** Use a fresh context or explicit reload after the operations settle. A cached tracked value in the original context can hide what actually committed.

### Advanced

1. **How would you design a cross-table uniqueness invariant?** Use a shared serialized resource or model the invariant in a single constrained reservation table. Ensure all participating write paths use that design.
2. **Why does lock order matter?** Inconsistent ordering increases the chance of circular waits. Analyze natural parent, child and donor dependencies together rather than optimizing each path in isolation.
3. **How do you reduce deadlock risk without claiming elimination?** Use consistent access order, targeted predicates and brief transactions. Inspect actual deadlock graphs and test realistic competing operations.
4. **How should you retry a deadlock victim?** Rerun the complete unit of work with fresh data and a bounded policy. Confirm external effects are outside the retry boundary or idempotent.
5. **What is an unknown commit outcome?** A connection or caller can fail while the commit is happening, leaving the client uncertain. An operation key and authoritative read can help decide whether replay is safe.
6. **How can row versioning affect read assumptions?** It changes what versions ordinary reads observe and can reduce locking of readers. Explicit lock hints and write conflicts still need source and provider review.
7. **Why should a retry strategy wrap the full user-managed transaction?** A partial retry may continue from stale state or bypass an invariant already evaluated. EF execution strategy integration needs to own the entire replayable unit.
8. **How would you choose between rowversion and an update lock?** Use a version check for rare competing writes to the same data, and a shared lock where multiple records must be decided serially. Test performance under realistic contention.
9. **What are savepoints useful for?** They allow a transaction to roll back a subset before deciding how to proceed. Their behavior depends on provider configuration, and they are not independent commits.
10. **Why can rollback with the caller’s cancelled token be problematic?** The rollback attempt can fail or be cancelled, masking the original failure. Test disposal and error reporting and avoid assuming all cancellation paths behave alike.
11. **Why can duplicate prevention still allow stale decisions?** A uniqueness constraint protects the indexed key, not every predicate used before the insert. Reads determining broader eligibility can change after validation.
12. **Who should own the transaction boundary?** The use case determines which changes form one outcome. Infrastructure owns how the provider opens, commits and rolls back that transaction.
13. **How would you prove a donor lock serializes acceptance?** Use a disposable SQL Server fixture with distinct contexts and synthetic active requests. Check the final accepted rows across both tables and capture why the losing path rejected.
14. **How would you prove cross-repository rollback?** Force an exception after an earlier SQL write within the unit-of-work delegate. Query with a fresh context and confirm that earlier and later invariants remain unchanged.
15. **What could be monitored for transaction health?** Lock waits, blocking chains, deadlocks, transaction age and retry/timeout outcomes. Tie telemetry to workflow IDs without recording private inputs.
16. **What happens when a notification follows a committed transaction?** The business state is already durable. A failed notification needs independent recovery, and the API response can fail even though the core change was saved.
17. **How would you validate an expiry race?** Use a controlled time source or fixed deadlines in a disposable database, overlap state transitions and assert final status and winning row counts. Also check whether the expected notification intent persisted.
18. **What makes a test nondeterministic in concurrency work?** Arbitrary delays and shared global state can let operations interleave differently per run. Coordinate using explicit barriers and verify outcomes rather than a fragile time sequence.
19. **How can an index affect concurrency?** A selective access path may touch fewer keys and reduce the locking footprint. The database plan, distribution and escalation settings determine actual behavior.
20. **Can a transaction secure resource ownership by itself?** No authorization outcome follows simply from obtaining a lock. Use the authenticated actor, then verify the locked resource’s ownership and valid action before mutation.

### LifeLink scenarios

1. **What starts the transaction for donation finalization?** DonationService.UpdateDonationConfirmationAsync calls IUnitOfWork.ExecuteInTransactionAsync. Infrastructure opens the transaction on the shared scoped context.
2. **What happens when a donor submits confirmation?** The service locks the request and checks active state, accepted participation, duplicates and capacity. It inserts PendingRequesterConfirmation and commits before notifying the requester.
3. **Which donations count toward fulfillment?** DonationRepository.GetConfirmedDonationCountAsync filters to Confirmed. Pending requester confirmations count only toward the separate active donation capacity check.
4. **How does requester confirmation change donor availability?** The transaction calls DonorCooldownRepository.MarkDonationCompletedAsync after confirming. It updates the donation date and sets availability false. A dispute does not invoke it.
5. **What is the locking order in requester finalization?** Read the donation reference, acquire the parent request update lock, and reread/lock the donation before deciding. The donor cooldown write can later lock the donor profile.
6. **What if the stored request is Expired during finalization?** The requester code explicitly rejects Cancelled, while the domain rejects Expired to Fulfilled. A threshold-crossing confirmation can roll back. A sub-threshold confirmation can leave the status Expired. The guide identifies this as a source-derived scenario to test.
7. **How does a requester accept an open response safely?** The service locks and checks the parent request, reads the response again, then takes the donor lock and searches for conflicting commitments before persistence.
8. **How does invitation acceptance differ in parent locking?** It locks the invitation, reads the parent through ordinary GetByIdAsync and later takes the shared donor lock. It does not use the same parent update-lock protocol as response acceptance.
9. **Why is the donor lock shared across both paths?** A response and an invitation are stored separately and may relate to different requests. The stable donor row gives both acceptance workflows a common coordination point.
10. **Why exclude the current response ID?** The search is for other active commitments, not the response being considered. Invitation acceptance invokes the same query without excluding a response.
11. **What protects against a repeated response record?** The model defines a unique request/donor response pair and the application checks for existing responses. The cross-request commitment decision relies on additional coordination.
12. **How does request cancellation update related rows?** The service holds the request lock, records pending recipients, changes the request, and withdraws/cancels pending records through repositories in the same transaction. Notifications are sent later.
13. **How does the expiry worker avoid overwriting a cancelled or fulfilled request?** TryExpireAsync tests current status and deadline in the same update. A nonmatching row produces zero affected rows and the worker skips the transition notification.
14. **Does LifeLink retry SQL deadlocks automatically in this unit of work?** Its wrapper opens, commits and attempts rollback/rethrow without a retry policy. Hangfire’s job retry configuration is a separate execution boundary.
15. **What does the donor-conflict test actually prove?** Mocked assertions show the service asks for a donor lock and refuses persistence when a conflict is reported. A real SQL Server concurrent test is needed for physical lock and rollback behavior.

### Two-minute interview explanation

LifeLink uses EF Core transactions and targeted SQL Server locks to enforce donation and donor-commitment rules. The application chooses the unit of work. Infrastructure opens a transaction on the shared scoped DbContext, so repository saves and conditional writes participate together. In requester confirmation, the service locates and locks the request and donation, applies the domain transition, counts only confirmed donations, and updates fulfillment and donor cooldown before commit. Notification follows separately.

For competing response and invitation acceptance, both paths acquire the same donor profile lock and search for active accepted commitments across both tables. That coordinates the donor invariant. Invitation acceptance reads its parent differently from response acceptance, so I would specifically test races with request closure. The expiry worker uses conditional state updates and affected-row checks instead of a rowversion token. These are mechanisms the code implements, not measured production concurrency results.

## Glossary

- **Transaction** — Unit of database commit or rollback.
- **Isolation** — Visibility and coordination rules for overlapping transactions.
- **UPDLOCK/HOLDLOCK** — SQL Server table hints used on selected reads.
- **Write skew** — Independent writes that violate an invariant derived from shared reads.
- **Deadlock** — Cycle of conflicting resource waits.
- **Conditional update** — Write with expected current state in the predicate.
- **Outbox** — Durable dispatch intent written with business state.

## Revision checklist

- [ ] Explain ACID, dirty reads, nonrepeatable reads and phantoms.
- [ ] Distinguish rowversion, targeted SQL locks and set-based conditional writes.
- [ ] Trace donor submission, requester finalization and post-commit notification.
- [ ] Trace the two acceptance paths and identify their parent-lock difference.
- [ ] Explain what global or end-to-end guarantees the source does not prove.
- [ ] Design controlled SQL Server tests for overlap and rollback.
