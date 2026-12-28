# Understanding Entity Framework Core in .NET — LifeLink’s SQL Server Implementation

**Reading path.** Learn how a query or write travels through EF Core, then follow LifeLink’s nearby-donor query, admin projection and request persistence. The application examples refer to `develop` at `09c5fd5`. The Azure deployment migration is from `deployment/azure-vercel` at `68fbf55`.

## 1. Why use an ORM?

C# represents entities and operations with classes and expressions. A relational database stores rows and relates tables using keys. An **object-relational mapper** bridges those representations. It can translate query expressions, materialize results into .NET objects and detect changes to tracked instances. It does not decide business policy, remove the need to understand SQL, or guarantee a particular execution plan.

| Term | Meaning |
| --- | --- |
| `DbContext` | Short-lived object that holds a model, provider and change tracker |
| `DbSet<TEntity>` | Query and persistence entry point for a mapped entity type |
| Model | Metadata for table/column mappings, keys, relationships and constraints |
| Provider | Component that handles SQL dialect, translation, types and relational interaction |
| Materialization | Turning database rows into entity objects or DTOs |
| Tracking | Keeping entity instances and original values so changes can be persisted |
| Migration | Source-controlled operation set for moving the database schema between model versions |

EF Core can be used without a separate repository. LifeLink uses repositories to express application operations such as locking a request, choosing a distance-ranked page, or reading a reviewed-donor projection without exposing general EF queries to Application.

## 2. Configuring a relational model

EF uses conventions by default. Data annotations and the Fluent API can override them. Keys identify rows. Foreign keys relate records. Navigation properties allow code to move between related entities. A relationship can exist without navigations. A database index helps a query use an access path, while a **unique index** also prevents duplicate key combinations. A **composite index** has more than one key column. Its order affects which filters and sorts it can support.

| LifeLink model example | Significance |
| --- | --- |
| `DonorProfile.UserId` one-to-one with `User` | Ties an authenticated account to its donor profile. The unique model index protects the one-profile rule when applied in the database |
| `BloodRequest.RequesterId` and `CityId` | Links the request to the owning user and city |
| `RequestResponse(BloodRequestId, DonorId)` unique | Disallows duplicate response rows for the same pair. Cross-request commitments are a separate invariant |
| `DonorInvitation(BloodRequestId, DonorProfileId)` and `Donation(BloodRequestId, DonorProfileId)` unique | Prevent duplicate rows within each workflow pair |
| `Notification(UserId, IsRead)` index | Supports an ownership/read status access pattern. It does not itself authorize the user |
| Nullable latitude/longitude in `decimal(9, 6)` plus `Location` | Scalar DTO values and a geography location are separate representations |
| `DeleteBehavior.Restrict` on donation relationships | Protects related donation data from cascading deletion through those mapped foreign keys |

`LifeLinkDbContext` declares nine `DbSet` properties: users, donors, cities, blood requests, responses, invitations, donations, notifications and AI interaction logs. The log mapping is schema evidence, rather than evidence that an AI path writes it. Its scaffolded model contains explicit key and index names, string lengths, default values and relationships. The database schema deployed to an environment must still be checked separately. [DbContext](../../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs), [location entities](../../LifeLink.Infrastructure/Data/Entities/DonorProfile.cs)

## 3. Query pipeline and read-side choices

A LINQ chain over an EF `IQueryable` builds an expression. When a terminal operation such as `ToListAsync` or `CountAsync` executes, the provider attempts translation. It sends parameters and SQL to the database, which plans and executes the query, and EF materializes the result. Operations after materialization run as ordinary .NET logic. Missing translations can fail at runtime. Moving the query to memory to avoid that error can change filtering, units, pagination and data volume.

| Query choice | Use it for | Watch for |
| --- | --- | --- |
| `Select` projection | Read DTO with only needed columns | Make sort and filters explicit before paging |
| `Include` | Load related entities with the parent | Over-fetch and possible row multiplication with collections |
| `AsNoTracking` | Read-only entity results | Changes to those objects are not automatically saved |
| Tracked query | Load and edit an entity within a unit of work | Context can return the already-tracked instance. It is not a refresh API |
| `CountAsync` + page | Show total and page items | Separate statements may see different committed rows |
| Server-side `Skip/Take` | Offset pagination over a deterministic sort | Deep offsets can be expensive and rows can drift under concurrent writes |

Asynchrony is for waiting on I/O. It does not relax SQL Server isolation or make a context thread-safe. EF Core does not support concurrent operations on one DbContext. Await each operation before starting the next on the same context. [EF Core tracking and no-tracking queries](https://learn.microsoft.com/ef/core/querying/tracking)

## 4. Saving changes and choosing the write pattern

EF tracks state such as Added, Unchanged, Modified or Deleted. `AddAsync` can arrange a tracked insert. `SaveChangesAsync` sends pending tracked writes and can populate database-generated keys. A single supported relational save is atomic. A workflow spanning multiple saves and reads requires an explicit transaction if they must all succeed together.

`ExecuteUpdateAsync` sends a SQL update without loading and mutating tracked entity instances. It executes immediately, participates in a transaction already active on the context, and returns affected rows. If the same context tracks a changed row, those tracked values are not automatically synchronized. A later SaveChanges can overwrite values based on stale tracking. Use an intentional query/write pattern. [EF Core saving](https://learn.microsoft.com/ef/core/saving/), [set-based updates](https://learn.microsoft.com/ef/core/saving/execute-insert-update-delete)

Generic teaching example. `db.Requests` contains mapped storage entities and the worker is allowed to change only overdue Open requests.

```csharp
var candidates = await db.Requests
    .AsNoTracking()
    .Where(request => request.Status == "Open" && request.ExpiresAt <= nowUtc)
    .OrderBy(request => request.Id)
    .Select(request => new { request.Id, request.ExpiresAt })
    .Take(20)
    .ToListAsync(cancellationToken);

var changed = await db.Requests
    .Where(request => request.Id == requestId &&
        request.Status == "Open" && request.ExpiresAt <= nowUtc)
    .ExecuteUpdateAsync(
        setters => setters.SetProperty(request => request.Status, "Expired"),
        cancellationToken);
```

The first statement produces a small read projection. The second rechecks the business predicate at the database write boundary. Zero affected rows can mean another operation won, the row no longer qualifies, or the ID is absent. Decide what it means for the caller before turning it into an HTTP response or event.

## 5. LifeLink provider, context and adapters

`LifeLink.Infrastructure.csproj` pins EF Core SQL Server and SQL Server NetTopologySuite to 10.0.4. The API wires `AddDbContext<LifeLinkDbContext>` with `UseSqlServer` and `UseNetTopologySuite` using the configured `LifeLinkConnection`. The context is scoped by default. Repositories and the explicit `UnitOfWork` are also scoped. No pooling or SQL Server execution-strategy retry configuration was identified in this registration. Hangfire uses SQL Server storage too, but its job persistence is not an EF repository operation.

```mermaid
flowchart LR
    API["Controller and application service"] --> Port["Application repository contract"]
    Port --> Repo["Infrastructure repository"]
    Repo --> Ctx["Scoped LifeLinkDbContext"]
    Ctx --> Provider["EF Core SQL Server provider and spatial plugin"]
    Provider --> DB["SQL Server tables and procedures"]
    Repo --> Mapping["Domain mapper or read projection"]
```

`BloodRequestMapper` converts domain enums to strings and parses stored enum values when loading. `GetByIdAsync` uses `AsNoTracking` and returns a mapped domain object. `GetByIdForUpdateAsync` uses parameterized `FromSqlInterpolated` with SQL Server lock hints and returns a separate domain representation. `UpdateAsync` loads the mapped entity and explicitly copies fields before saving. A domain entity returned by a mapper is not itself tracked by EF. [Provider registration](../../LifeLink.Api/Program.cs#L189), [Infrastructure project](../../LifeLink.Infrastructure/LifeLink.Infrastructure.csproj), [request mapper](../../LifeLink.Infrastructure/Mapping/BloodRequestMapper.cs), [repository](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs)

## 6. Read trace — nearby donors

1. React calls `bloodRequestService.getNearbyDonors` with a request ID and paging/radius settings. `BloodRequestsController.GetNearbyDonors` checks requester identity and reads the owned request’s saved coordinates. `DonorService.GetNearbyDonorsAsync` normalizes and validates the service inputs.
2. `DonorRepository.GetNearbyDonorsAsync` builds an NTS point with `Point(longitude, latitude)` and SRID 4326. The repository creates the eligible donor query from `GetDonorsWithoutActiveCommitments` then combines compatible blood groups, verification, availability, a nonnull location and a radius predicate.
3. `CountAsync` executes one SELECT. A second query orders by distance and donor ID, then applies offset/limit and projects `DonorMatchResult`. The count and page describe the same predicate but are separate SQL statements.
4. The SQL Server NTS provider translates geography `Distance` to `STDistance` here. The query uses meters for the predicate, divides by 1000 in the projection, and the controller rounds public kilometers. In-memory NTS distance on degree values has different semantics.
5. React receives the page DTO and shows the results. Query/index effectiveness on representative production data was not measured.

Actual projection and paging excerpt from `DonorRepository.GetNearbyDonorsAsync`.

```csharp
var matchingDonors = await query
    .OrderBy(d => d.Location!.Distance(hospitalLocation))
    .ThenBy(d => d.Id)
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize)
    .Select(d => new DonorMatchResult
    {
        DonorId = d.Id,
        UserId = d.UserId,
        CityId = d.CityId,
        BloodGroup = d.BloodGroup,
        IsAvailable = d.IsAvailable,
        IsVerified = d.IsVerified,
        DistanceKm =
            d.Location!.Distance(hospitalLocation) / 1000.0
    })
    .ToListAsync(cancellationToken);
```

The public API projects fewer fields than the internal result. Query-side eligibility is useful screening for the application, while workflow acceptance checks current state separately. The nearby repository query does not include a direct last-donation-date predicate. [Controller](../../LifeLink.Api/Controllers/BloodRequestsController.cs#L293), [repository](../../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L294), [geospatial guide](01-GEOSPATIAL-LEARNING-GUIDE.md)

## 7. Read trace — a composable SQL query and stored procedures

`ReviewedDonorsController.Get` requires the Admin role and validates filters through MVC annotations. `ReviewedDonorQueryService.GetReviewedDonorsAsync` forwards to `ReviewedDonorRepository.GetReviewedDonorsAsync`. The repository uses `Database.SqlQuery<ReviewedDonorRow>` for a composable SELECT joining donors, users and cities. `VerificationStatus` is maintained by admin procedures and is not mapped as a property on the scaffolded donor entity. The read filters only reviewed states, maps public Accepted to stored Verified, counts and pages sorted by donor ID. It computes the offset in `long`, and skips the page read when the offset is outside the result count. It returns a four-field item rather than the SQL row shape.

The admin write/read procedures take a different route. `AdminRepository` invokes fixed `EXEC` commands, using `SqlParameter` for donor ID and rejection reason where supplied, and uses `SqlQueryRaw` to materialize procedure outputs for pending donors and dashboard statistics. The composable SELECT and the stored procedure invocation are different query shapes. Raw SQL still needs parameterization and version compatibility with schema objects. [Reviewed donor repository](../../LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs), [admin repository](../../LifeLink.Infrastructure/Repositories/AdminRepository.cs), [SQL procedure sources](../../miscellaneous/Tables/)

## 8. Write trace — request creation and conditional expiration

`BloodRequestService.CreateBloodRequestAsync` constructs the request with UTC timestamps and calls `BloodRequestRepository.AddAsync`. The repository maps the EF entity, sets `Location` if the scalar pair is valid, calls `AddAsync` and `SaveChangesAsync` and copies generated data back. The service optionally enqueues outreach after persistence, then maps the API result. There is no ambient transaction joining the request write and Hangfire enqueue.

Later, `BloodRequestExpirationJob` queries overdue candidates. `BloodRequestRepository.TryExpireAsync` writes `Expired` using `ExecuteUpdateAsync` with ID, allowed status and deadline in the same predicate. One row changed means the job won that state transition and can attempt the notification. Zero means skip. `TryMarkExpirationReminderSentAsync` uses a similar compare-and-set approach. EF tracking cannot substitute for those database predicates.

```mermaid
sequenceDiagram
    participant A as BloodRequestService
    participant R as BloodRequestRepository
    participant E as LifeLinkDbContext
    participant S as SQL Server
    participant J as Expiration job
    A->>R: Add domain request
    R->>E: Map to EF entity and track as Added
    E->>S: Execute insert through SaveChanges
    S-->>E: Generated key
    E-->>R: Materialized entity state
    R-->>A: Domain request ID populated
    J->>R: TryExpireAsync with candidate ID and cutoff
    R->>S: Conditional set-based update through EF provider
    S-->>J: Affected-row signal through repository
```

[Create service](../../LifeLink.Application/Services/BloodRequestService.cs#L52), [tracked insert](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L21), [conditional expiration](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L227), [transactions guide](09-SQL-SERVER-TRANSACTIONS-CONCURRENCY-LEARNING-GUIDE.md)

## 9. Migrations, indexes and production boundaries

A migration captures model changes from a previous snapshot. Its `Up`/`Down` operations describe schema movement. The deployment process determines when to apply them. A database-first model can also reflect a provisioned schema. Changing Fluent API metadata alone does not change a hosted database.

- The application baseline has no tracked EF migration directory or startup `Database.Migrate` call. The checked-in SQL and scaffolded mappings describe its persistence contracts.
- The deployment ref includes `LifeLink.Infrastructure/Data/Migrations/20261215121019_InitialCreate.cs`, its designer and `LifeLinkDbContextModelSnapshot.cs`. Its SQL schema export explicitly defines a SQL Server spatial index. Inspect those with `git show deployment/azure-vercel:<path>`. The workflow builds/tests/publishes the API and has no migration step.
- The spatial index definition in deployment SQL is different evidence from a `HasIndex` entry in the model. Use catalog checks and actual query plans before claiming a spatial index is installed or used.
- Read operations can incur extra round trips. For example `BloodRequestService.MapToResultAsync` separately counts confirmed donations for each mapped result. Assess list workload and compare a set-based projection before making performance claims.
- Unique indexes and conditional writes act on database state. LifeLink does not map a rowversion/concurrency token in the inspected EF model. Application-side validation and SQL locks/set predicates provide different controls.
- The SQLite reviewed-donor fixture seeds minimal tables in its own ASP.NET Core host and uses a custom read context. Nearby-donor unit tests mock the repository. Neither establishes SQL Server geography translation or locks in a running deployment.

[Deployment guide/evidence](../archive/DEVOPS_AND_DEPLOYMENT.md), [reviewed-donor fixture](../../LifeLink.Tests/Api/ReviewedDonorsTests.cs), [nearby matching tests](../../LifeLink.Tests/Services/DonorServiceNearbyMatchingTests.cs), [testing guide](03-XUNIT-MOQ-TESTING-LEARNING-GUIDE.md)

## 10. Trade-offs and alternatives

| Approach | Why choose it | Cost |
| --- | --- | --- |
| EF Core entities and LINQ | Strongly typed mappings, composable filters and coordinated tracked changes | Requires translation awareness and careful graph loading |
| EF Core with explicit SQL | Target provider-specific functionality or existing schema contracts | SQL migrations and provider semantics become part of the adapter contract |
| Dapper-style mapping | Direct SQL choices and small projection-focused commands | More hand-authored SQL and change coordination |
| ADO.NET | Low-level control of commands, connections and transaction boundaries | Boilerplate and manual mapping/consistency decisions |
| Stored procedures | Central existing database behaviors or explicit SQL contracts | App and schema versions must be deployed compatibly |

LifeLink mixes LINQ, tracked writes, provider-specific raw reads, conditional updates and stored procedures. Pick a method based on the invariant and data contract. Inspect SQL, measure query plans with representative data, and verify the actual database provider before comparing performance.

## 11. Interview preparation

### Beginner

1. **What is an ORM?** It maps application objects and operations to relational data. EF Core can translate queries and persist tracked changes while leaving business rules in application code.
2. **What is DbContext?** It is a short-lived entry point to EF's model and database operations, including tracking. In web applications it commonly lives for one request scope.
3. **What is a DbSet?** It is an entry point for querying and changing instances of a mapped entity type. It does not mean that table rows have been loaded into memory.
4. **What does an EF provider do?** It supplies database-specific translation, type mappings and execution. SQL Server geography support is tied to provider configuration.
5. **What is an entity key?** It identifies one record and helps EF distinguish instances in the tracker. Foreign keys point to related records.
6. **What is a navigation property?** It represents a related entity or collection in C#. EF can map a relationship even if no navigation property is declared.
7. **What is a one-to-many relationship?** One principal can have multiple dependent rows. One user may own several blood requests.
8. **What is the Fluent API?** It is code configuration that defines mappings and relationships. LifeLink puts much of that configuration in OnModelCreating.
9. **What is LINQ?** It is a .NET query syntax and API. Over an EF IQueryable, supported operations describe a query the provider can translate.
10. **What is materialization?** It creates .NET values from returned database rows. A LINQ projection can materialize a DTO instead of a whole entity.
11. **What is change tracking?** It records which entity instances and values EF knows about and what should be written. It does not record every change in the database.
12. **What does SaveChanges do?** It sends pending tracked changes to the database. Generated fields such as IDs can be populated on successful insert.
13. **What does AsNoTracking do?** It skips tracking for entity results in a read-only query. Modifying the returned object does not automatically persist it.
14. **What is a query projection?** It selects the fields or shape a consumer needs. It can reduce fetched data and avoid exposing columns that are irrelevant to the result.
15. **What is an index?** It supports a database access path for relevant filters or sorting. It also adds storage and write maintenance.
16. **What is a unique index?** It disallows duplicate key values for the indexed columns or pair. It does not enforce unrelated business rules.
17. **What is a migration?** A source artifact describing how EF expects schema to evolve. It has no effect on a database until an authorized procedure applies it.
18. **What is database-first development?** It starts from a database schema and often scaffolds entity and context mappings. The model still needs maintenance as the database changes.
19. **Why use async querying?** It lets the caller yield while waiting for database I/O. It does not make the query itself run faster or the context safe for parallel use.
20. **What is a DTO?** It is a data shape chosen for a boundary such as an HTTP response. It can include calculated values and omit private persistence fields.

### Intermediate

1. **When does an IQueryable run?** Terminal calls such as ToListAsync, FirstOrDefaultAsync and CountAsync execute the expression. Adding a Where to the chain typically just changes the expression before execution.
2. **What changes after ToListAsync?** Subsequent LINQ applies to materialized .NET objects. Filtering after paging or measuring spatial distance in memory can change correctness and cost.
3. **Why use CountAsync and a separate page read?** The UI gets total count and limited rows. The database performs two statements, and concurrent changes can affect their consistency.
4. **Why order by an ID as a tie-breaker?** A deterministic unique key gives consistent order for equal distances in the same snapshot. It helps avoid unstable page boundaries.
5. **How does Include differ from projection?** Include loads related entity data for a graph. Projection asks for a custom result shape and can fetch only required columns.
6. **What is the N+1 query pattern?** A list is read and each row triggers another query for related data. Measure command count and consider aggregation or projection if cost is meaningful.
7. **What determines whether EF tracks a projection?** A pure scalar/DTO projection need not track mapped entities. A projection that returns actual mapped entity instances can still track them unless configured otherwise.
8. **Can tracking return previously loaded values?** Yes, identity resolution can reuse an entity already in the change tracker. Use an intentional refresh/no-tracking read when a fresh database view is required.
9. **What is the difference between AddAsync and SaveChangesAsync?** Adding marks an entity for insertion. Saving executes writes. The entity’s generated key can be assigned after the save.
10. **When is one SaveChanges atomic?** A supported relational provider applies the changes of that save atomically. Multiple calls need an outer transaction when they must share one outcome.
11. **What does ExecuteUpdateAsync return?** It returns the affected row count and executes immediately. It does not require a later SaveChanges or synchronize an already tracked entity.
12. **Why check affected row count?** It indicates whether the expected current state matched the write predicate. The caller can distinguish a successful transition from a lost claim or missing record.
13. **Why use parameterized raw SQL?** It keeps argument values separate from executable SQL and supports the provider’s normal parameter handling. Dynamic identifiers require separate deliberate handling.
14. **How do FromSqlInterpolated and SqlQuery differ?** The former queries a mapped entity set using SQL as its source. The latter can query another result shape, including an unmapped row projection.
15. **When can LINQ be composed over raw SQL?** When the raw SQL can legally act as a subquery for that provider. A SELECT projection is commonly composable, but a SQL Server stored procedure call generally is not.
16. **What is a model snapshot?** It records EF's expected model at the latest migration. When scaffolding changes, EF compares the current model against that snapshot.
17. **What does AsSplitQuery do?** It can split loading collection navigations into multiple queries. It can reduce result multiplication but adds round trips and consistency decisions.
18. **What is collation?** Database rules for string comparison and sorting. A SQLite or in-memory comparison can disagree with SQL Server about case or order.
19. **Why avoid wrapping all SQL in generic CRUD?** Important reads may require predicates, paging or locking that generic methods cannot express clearly. Give the application a use-case-specific contract where needed.
20. **How can you verify emitted SQL?** Inspect ToQueryString for translatable query shape and use command diagnostics in an authorized test environment for executed statements. Avoid exposing parameters with personal or credential data.

### Advanced

1. **How does a DbContext relate to a unit of work?** A context tracks changes and coordinates provider commands. LifeLink’s separate application port defines when several repository calls join a single explicit transaction.
2. **Why not execute parallel EF queries within a scoped context?** DbContext is not thread-safe and concurrent operations on one instance are unsupported. Independent reads can use separate contexts if their consistency requirements permit it.
3. **How does EF optimistic concurrency work?** A configured token is read with the entity and added to the UPDATE or DELETE predicate. A mismatched token changes affected-row count and can surface as DbUpdateConcurrencyException.
4. **What is the difference between a concurrency conflict and a unique violation?** A concurrency conflict usually means an update/delete saw a changed or missing version. A unique violation typically rejects an insert/update that duplicates an indexed key.
5. **How can tracked writes overwrite a prior ExecuteUpdate?** The context still holds the earlier values and original-state snapshot. Refresh or isolate tracked state when mixing set-based writes and entity mutations.
6. **What relation does a transaction have to a savepoint?** A transaction supplies the whole commit scope. A savepoint can roll back a portion within that scope when supported and correctly configured.
7. **How would you test geography translation?** Run the repository against disposable SQL Server with the NTS provider and seeded points. Assert correct units, boundary filtering and stable ordering. Also inspect SQL separately.
8. **Why can NTS in memory yield different distance?** In-memory NTS uses planar values even with a geographic SRID tag. The SQL Server geography method interprets the shape using its Earth reference and distance unit.
9. **Why important to validate SRIDs in stored data?** Geography methods require compatible spatial references for meaningful comparison. A mismatch can produce NULL distance and make rows disappear from a radius query.
10. **How do you assess an EF index configuration?** Inspect the model, generated/provider-aware migration and live catalog separately. Use real execution plans and representative rows before asserting effectiveness.
11. **How do seek pagination and offset pagination differ?** Offset skips earlier rows and becomes expensive on deep pages. Seek uses a last-seen ordered key and must handle changing results and tie-breaks deliberately.
12. **What are translation gaps in EF Core?** Some .NET members or computations have no provider equivalent. Test generated/actual SQL rather than assuming any valid C# expression will run in the database.
13. **How do split queries affect consistency?** Each query can observe a different committed state unless the isolation/read strategy ties them together. Decide whether consistent graph reads are worth additional transaction cost.
14. **How would you choose a tracking strategy for an API?** Favor projections/no tracking for read-only results and controlled tracking for edits. Avoid a global change if existing repositories depend on tracking.
15. **How should raw SQL be versioned with an application?** Keep the expected table/procedure contracts under source control and coordinate migration and application deployment. Test representative read and write paths against the target schema.
16. **Why not run migrations implicitly on every app instance?** Multiple app startups can compete or use highly privileged accounts. A controlled deployment can sequence schema changes, compatibility checks and rollback rehearsals.
17. **How do you handle schema drift?** Compare model expectations, migration history and the target catalog. Fix the drift intentionally and verify with predeployment checks instead of applying an assumed baseline.
18. **Can type conversion guarantee a valid business state?** Conversion can reject malformed stored values, but business invariants may span multiple records. Apply database constraints and application rules at their appropriate boundaries.
19. **When is a benchmark meaningful?** Use representative data distribution, result sizes, SQL plans and warm/cold assumptions. Compare round trips and logical reads rather than assuming a preferred ORM call is faster.
20. **Why do SQLite tests leave gaps?** They exercise meaningful relational behavior but differ in type support, locking, SQL and query planning. Use the production provider for behavior specific to SQL Server.

### LifeLink scenarios

1. **Where is the SQL Server provider configured?** API Program.cs configures scoped LifeLinkDbContext with UseSqlServer and UseNetTopologySuite. The Infrastructure project declares both relevant EF provider packages.
2. **How many application sets are declared?** LifeLinkDbContext declares nine DbSets. This is a model inventory rather than a verified count of tables on a deployed environment.
3. **How does LifeLink map a request?** BloodRequestMapper converts scalar fields and status/urgency enum representations. BloodRequestRepository adds the separate geography point during persistence.
4. **What query returns ranked nearby donors?** DonorRepository.GetNearbyDonorsAsync applies server-side filters, counts, then orders by geography distance and donor ID before paging. It maps meters to kilometers for its result.
5. **What do nearby matching unit tests establish?** They exercise service validation and repository arguments using Moq. They do not validate emitted STDistance SQL or the production index.
6. **Why is reviewed donors implemented with SqlQuery?** The query uses a stored VerificationStatus not mapped on the scaffolded donor entity. A composed SQL projection gives the admin view a small read contract.
7. **How does reviewed donor pagination avoid excess requests?** It counts the filtered source and calculates a long offset. It skips the page query when that offset is outside available rows.
8. **What is the difference between public Accepted and stored Verified?** The reviewed-donor repository maps Accepted to Verified for filtering and returns Accepted for Verified rows. This keeps the stored and API vocabularies distinct.
9. **How are admin stored procedures used?** AdminRepository materializes procedure results for reads and executes parameterized fixed procedure names for verify/reject writes.
10. **Where do expiration and password reset use set-based writes?** BloodRequestRepository guards state and deadline in ExecuteUpdateAsync. AuthRepository conditionally updates the hash and clears recovery data in one statement.
11. **Why does LifeLink copy generated values back to domain?** The EF instance and domain instance are separate objects. After SaveChanges the repository assigns the generated request ID and created timestamp to the domain object.
12. **Can each repository save be part of the same workflow transaction?** Yes, when the repository and UnitOfWork use the same DI-scoped context and the save happens inside the active transaction. Transaction commit is distinct from the save.
13. **Where are versioned migrations?** The deployment ref contains one InitialCreate baseline and its snapshot/designer. The audited application baseline has no tracked EF migration set.
14. **Does the checked-in pipeline apply migrations?** The Azure deployment workflow restores, tests, publishes and deploys the API. It contains no automatic EF migration step.
15. **Can LifeLink claim a rowversion or measured spatial-index gain?** No rowversion mapping was identified. The deployment export has explicit spatial DDL, but actual index use and performance need SQL catalog and plan evidence.

### Two-minute interview explanation

LifeLink uses scoped EF Core 10 with the SQL Server provider and NetTopologySuite. It maps users and donors, blood request workflows, notifications and an AI log entity in LifeLinkDbContext. Application repositories use separate domain and EF representations where behavior matters. A request insert maps into an EF entity, saves and returns its generated ID. Nearby discovery translates an NTS distance expression, counts and pages a projection in SQL. The reviewed-donor read uses a composable SQL projection from the existing administrative schema. Expiration and recovery use guarded set-based updates rather than loading each row into the change tracker.

The application and deployment refs have different migration evidence. A baseline and snapshot exist on the deployment branch, while the checked-in API workflow does not apply them. To verify translation, indexes or concurrency I would run representative cases against SQL Server, because the repository mocks and SQLite fixture cover other boundaries.

## Glossary

- **DbContext** — Provider/model and change-tracking scope.
- **Deferred execution** — Query expression constructed before a terminal operation executes it.
- **Materialization** — Conversion from returned rows to .NET values.
- **Projection** — Selected result shape for a consumer.
- **Set-based update** — SQL update operating on all rows matching a predicate.
- **Snapshot** — EF migration model snapshot, distinct from database snapshot isolation.
- **Translation** — Provider conversion of supported expressions into database operations.

## Revision checklist

- [ ] Explain DbContext, DbSet, provider and lifetime.
- [ ] Trace query construction, execution, projection and materialization.
- [ ] Explain SaveChanges, explicit transactions and ExecuteUpdate differences.
- [ ] Trace spatial paging and the reviewed-donor raw read.
- [ ] Distinguish the EF model, migration source and deployed catalog.
- [ ] Name which tests and measurements are needed to verify SQL Server behavior.
