# Understanding Unit Testing in .NET — xUnit, Moq and LifeLink Testing

**Reading path.** Start by deciding what a test should prove. Learn xUnit and test doubles, then trace repository, domain and HTTP examples from the LifeLink application baseline inherited from develop `09c5fd5`.

## 1. Software testing fundamentals

A test compares observed behavior against an expectation. It lets you detect a regression when changing code, reproduces a failure in a repeatable way, and documents the developer’s understanding of a rule. For example, an accepted donor response should leave the request open until a donation is confirmed. A meaningful assertion checks that request state rather than simply checking whether an API call returned.

| Concept | Practical meaning |
| --- | --- |
| Test scenario | Behavior to investigate, such as access to the admin reviewed-donor list |
| Test case | Particular input, setup and expected result, such as a Donor receiving 403 |
| Test suite | Collection of test cases grouped by repository, project, or behavior |
| Manual test | A person performs and evaluates steps, useful for exploratory browser testing |
| Automated test | Code performs steps and verifies an outcome so they can be repeated |
| Unit test | Exercises a small unit with controllable collaborators, such as a C# service around fake repositories |
| Integration test | Exercises real collaborating layers, such as HTTP routing, role policy, query and JSON projection |
| End-to-end test | Exercises a user journey through a near-complete system, such as invite through confirmed donation in a browser |
| Regression test | Fixes a previously working expectation or documents a bug so the same failure is caught again |
| Smoke test | Brief check that a target starts and a critical path works before deeper testing |
| Coverage | Evidence that code lines or branches executed. Coverage and the usefulness of assertions are different dimensions |

The **testing pyramid** is a planning heuristic. Keep many fast tests for pure rules, fewer tests that need real infrastructure, and targeted user-journey tests for the highest-risk connections. A complex SQL query deserves provider-level tests even when an application-layer unit test already exists. High coverage can miss concurrency faults, integration incompatibilities, or an incorrect business expectation.

## 2. Unit testing fundamentals

A unit is a small behavior-bearing part of the system, often a method, service or domain object. **Isolation** means the test controls relevant inputs instead of relying on ambient time, a running database or another independent subsystem. Use a fake collaborator when its behavior is an input to the unit and a real object when the object is cheap, deterministic and part of the behavior under test.

The **Arrange–Act–Assert** pattern prepares inputs, executes the operation, and checks its result. A good test checks an observable rule, has intentionally chosen data, and fails with a diagnosis another developer can understand. A weak test asserts that a mock returns what it was configured to return. A **deterministic** test produces the same verdict for the same code and inputs. A **flaky** test can fail intermittently because time, order, shared state, or a slow dependency changes underneath it.

**FIRST** stands for Fast, Independent, Repeatable, Self-validating and Timely. A fast test is cheap to rerun. Independent tests can run alone or in a different order. Repeatable tests control their environment. Self-validating tests produce a clear pass/fail verdict automatically. Timely tests are written close to the work so that business assumptions and defects stay fresh.

```csharp
[Fact]
public void MinimumRadius_IsRejected()
{
    const int radiusKm = 0;                                    // Arrange
    bool accepted = radiusKm > 0 && radiusKm <= 100;            // Act
    Assert.False(accepted);                                    // Assert
}
```

This is a teaching example of the structure. In a production unit test, call the real validation behavior instead of recreating its condition inside the test. Otherwise an accidental change in the production validation would leave this example green.

## 3. xUnit in .NET

xUnit is a test framework for declaring tests, assertions and fixtures. NUnit and MSTest fill the same role with different attributes and setup conventions. For example, NUnit commonly uses `[Test]`/`[TestCase]` and MSTest uses `[TestMethod]` with data support. Existing dependencies, team conventions and runner tooling are practical selection criteria. LifeLink uses xUnit 2.9.3. The separate Visual Studio adapter version does not make it an xUnit v3 suite.

```csharp
public sealed class RadiusTests
{
    private static bool IsInRange(int radiusKm) =>
        radiusKm is > 0 and <= 100;

    public static TheoryData<int, bool> RadiusCases => new()
    {
        { 1, true },
        { 100, true },
        { 101, false }
    };

    [Fact]
    public void Zero_IsOutsideRange()
    {
        Assert.False(IsInRange(0));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(20, true)]
    public void BasicValues_AreClassified(int radiusKm, bool expected)
    {
        Assert.Equal(expected, IsInRange(radiusKm));
    }

    [Theory]
    [MemberData(nameof(RadiusCases))]
    public void Boundaries_AreClassified(int radiusKm, bool expected)
    {
        Assert.Equal(expected, IsInRange(radiusKm));
    }
}
```

`Fact` denotes a case without supplied parameters. `Theory` runs against data rows. `InlineData` fits small literal arguments. `MemberData` refers to a static member such as the `TheoryData` property above. `ClassData(typeof(RadiusData))` can use a separate class that enumerates compatible rows, useful when several test classes share cases. These are teaching examples. The current LifeLink theory inventory uses `InlineData`.

The test SDK and adapter discover tests from the test assembly. A Fact typically yields one test case, while theory rows may be discovered or evaluated depending on data and runner behavior. Use `Assert.Equal` and `Assert.Collection` for values and shapes. Use `Assert.Throws<T>(() => Operation())` for synchronous exceptions and `await Assert.ThrowsAsync<T>(() => OperationAsync())` for async exceptions. Use `async Task` tests and await operations so that failures flow to the runner.

xUnit constructs a fresh test-class instance per case. Put cheap setup in the constructor and use `IDisposable` for synchronous cleanup. On xUnit v2 `IAsyncLifetime` supplies async setup and cleanup. `IClassFixture<T>` can share an expensive fixture across cases in one class, and collection fixtures share at a larger scope. Shared mutable state needs a deliberate isolation plan. LifeLink’s reviewed-donor test uses `IAsyncLifetime` on the test class, with a fresh host and database for each case. [xUnit shared context](https://xunit.net/docs/shared-context)

```powershell
dotnet test LifeLink.slnx --configuration Release
dotnet test LifeLink.Tests/LifeLink.Tests.csproj --list-tests
dotnet test LifeLink.Tests/LifeLink.Tests.csproj --filter FullyQualifiedName~DonorServiceNearbyMatchingTests
dotnet test LifeLink.Tests/LifeLink.Tests.csproj --collect "XPlat Code Coverage"
```

Run these from the repository root with the required SDK and dependencies. The first executes the solution tests. The second inventories what the runner can discover. The third narrows a run to one class. The fourth requests coverage collection. Inspect the generated report and scope before citing any number. A test case count, execution count, verdict, and collected coverage are different measurements.

## 4. Moq and test doubles

A test double stands in for a collaborator. A **stub** supplies canned data. A **mock** can also record calls so the test can assert a required interaction. One `Mock<T>` object can play both roles. A **fake** is a simplified working implementation, such as an in-memory repository written for tests. Test doubles are helpful when the dependency is slow, external or has failure cases that are expensive to reproduce.

```csharp
var repository = new Mock<IRequestLookup>(MockBehavior.Strict);
int? requestedId = null;

repository.Setup(x => x.FindAsync(
        It.Is<int>(id => id > 0),
        It.IsAny<CancellationToken>()))
    .Callback<int, CancellationToken>((id, _) => requestedId = id)
    .ReturnsAsync("Open");

repository.Setup(x => x.FindAsync(0, It.IsAny<CancellationToken>()))
    .ThrowsAsync(new ArgumentOutOfRangeException("id"));

var status = await repository.Object.FindAsync(7, CancellationToken.None);
Assert.Equal("Open", status);
Assert.Equal(7, requestedId);
repository.Verify(x => x.FindAsync(7, It.IsAny<CancellationToken>()), Times.Once);
```

`Setup` defines how the mock handles a matching call. `Returns` gives a synchronous result, and `ReturnsAsync` produces an awaitable result for a Task-returning method. `Throws` throws on invocation, and `ThrowsAsync` simulates an async failure. `It.IsAny<T>` matches any value of the type, while `It.Is<T>` uses a predicate to retain meaningful validation. `Callback` can capture arguments for further assertions. `Verify` checks a call, with `Times.Once` or `Times.Never` expressing a relevant side effect. `MockBehavior.Strict` fails on unexpected unconfigured calls. The default `Loose` behavior can return default values, so setup missing from a test may silently permit a meaningless scenario if the assertions are weak. The example above demonstrates Moq syntax. The test in the next section exercises a consumer rather than calling a mock directly. [Moq Quickstart](https://github.com/devlooped/moq/wiki/Quickstart)

Moq intercepts interface members and suitable overridable members. Mocking LINQ over EF collections may run a query in memory with different translation, null, collation or spatial semantics. Use a repository abstraction for unit isolation and real provider integration tests for persistence behavior. [EF Core testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy)

## 5. xUnit and Moq together

This example demonstrates a simple interaction and then expands it into a realistic repository/service boundary.

```csharp
public interface IRequestLookup
{
    Task<string?> FindAsync(int id, CancellationToken cancellationToken);
}

public sealed class RequestStatusReader(IRequestLookup repository)
{
    public async Task<bool> IsOpenAsync(int id, CancellationToken cancellationToken)
    {
        string? status = await repository.FindAsync(id, cancellationToken);
        return status == "Open";
    }
}

public class RequestStatusReaderTests
{
    [Fact]
    public async Task IsOpenAsync_WhenRepositoryReturnsOpen_ReturnsTrue()
    {
        using var cts = new CancellationTokenSource();
        var lookup = new Mock<IRequestLookup>();
        lookup.Setup(x => x.FindAsync(7, cts.Token)).ReturnsAsync("Open");
        var service = new RequestStatusReader(lookup.Object);

        bool result = await service.IsOpenAsync(7, cts.Token);

        Assert.True(result);
        lookup.Verify(x => x.FindAsync(7, cts.Token), Times.Once);
    }
}
```

The interface keeps the test independent of persistence. The service awaits the read and interprets its result. The token source supplies a known token to verify forwarding. The setup makes one read return a deterministic status. `lookup.Object` is the runtime collaborator passed into the service. The act invokes service code, the value assertion checks interpretation, and the verification checks one call with the intended ID and token. In an additional failure-path case, reject an invalid ID before reading and verify `Times.Never`. Choose assertions tied to a requirement so the test survives an implementation refactor.

A realistic LifeLink boundary uses `IDonorRepository.GetNearbyDonorsAsync` to return a page plus a total. A unit test can configure it with coordinates, radius and paging inputs, then assert that `DonorService` normalizes the blood group and forwards those inputs. Proving that SQL Server executes a geography predicate requires a second type of test. The two test types answer different questions. [Geospatial guide](01-GEOSPATIAL-LEARNING-GUIDE.md)

## 6. LifeLink’s testing architecture

[LifeLink.Tests.csproj](../../LifeLink.Tests/LifeLink.Tests.csproj) targets .NET 10 and references API, Application, Infrastructure and Domain projects. It includes `xunit` 2.9.3, `xunit.runner.visualstudio` 3.1.4, `Microsoft.NET.Test.Sdk` 17.14.1, `Moq` 4.21.0, `Microsoft.EntityFrameworkCore.Sqlite` 10.0.4, a native SQLite package and `coverlet.collector` 6.0.4. Coverlet is a collection capability. The prior audit did not produce a coverage report.

| Source folder | Coverage established by reading tests |
| --- | --- |
| [Domain](../../LifeLink.Tests/Domain/) | `BloodRequestTests` and `RequestResponseTests` cover domain statuses, valid transitions and rejected transitions |
| [Services](../../LifeLink.Tests/Services/) | `BloodRequestServiceTests` exercises creation, role-dependent reads and paging; `DonorServiceTests` covers registration; `DonorServiceNearbyMatchingTests` covers matching-service validation and forwarding; `RequestResponseServiceTests` covers response submission and acceptance rules |
| [Mapping](../../LifeLink.Tests/Mapping/) and [Infrastructure](../../LifeLink.Tests/Infrastructure/) | `RequestResponseMapperTests` and `BloodRequestMapperTests` exercise data/domain mapping and invalid enum input |
| [Security](../../LifeLink.Tests/Security/) and [Utilities](../../LifeLink.Tests/Utilities/) | Credential verification and hashing behavior, and Haversine distance examples and input bounds |
| [API](../../LifeLink.Tests/Api/ReviewedDonorsTests.cs) | One HTTP endpoint, `GET /api/admin/donors/reviewed`, with 11 declared cases for authorization, filtering, pagination, validation and projection |

The baseline has 11 classes with 62 Facts and 26 Theories. The theories have 89 inline rows. That yields 88 methods and 151 declared cases. The prior testhost attempt timed out before any case executed, and the SQLite fixture was outside that run. The walkthroughs below use source inspection and the recorded audit. The deployment branch contains a Release test stage and has a different source inventory. [Prior quality audit](../archive/TESTING_AND_QUALITY.md), [Deployment scope](../archive/DEVOPS_AND_DEPLOYMENT.md)

### Service dependencies

Service tests create Moq repository, unit-of-work, notification, password-hashing or logging interfaces as needed. They build the real service with `.Object` dependencies. For example, `RequestResponseServiceTests` configures `ExecuteInTransactionAsync` to execute the supplied delegate directly so the application branch is exercised. A simulated unit of work does not open a database transaction. Several fixtures use `DateTime.UtcNow` for setup. Clock-controlled scenarios would make expiry-boundary tests more stable.

### The reviewed-donor HTTP fixture

1. `ReviewedDonorsTests.InitializeAsync` opens an in-memory SQLite connection, attaches another in-memory database as `dbo`, and creates synthetic `Users`, `Cities` and `DonorProfiles` rows with raw SQL.
2. `WebApplication.CreateBuilder` constructs a separate host. It registers controllers from `ReviewedDonorsController`’s assembly, a synthetic `TestAuthenticationHandler`, authorization, a test `LifeLinkDbContext`, and the real reviewed-donor repository and service.
3. `ReadQueryDbContext` ignores mapped entity types. The raw query only needs the manually seeded relational tables. The fixture does not run EF migrations or bootstrap the production `Program.cs`.
4. The fixture configures `http://127.0.0.1:0`, starts the app, maps controller endpoints, and creates a real `HttpClient` pointed at the assigned address. This is a loopback host, rather than a `WebApplicationFactory` or `TestServer` fixture.
5. `CreateRequest` sets `Test-Role` when a case needs an authenticated principal. The custom handler creates a role claim for the test host. Production JWT validation, cookies, startup middleware order and proxy settings are outside this fixture.
6. `GetPageAsync` issues a real HTTP request, checks success and deserializes JSON. `AssertDonor` checks the exact four public properties and selected values. `DisposeAsync` cleans up the client, app and SQLite connection for the case.

`ReviewedDonorsController` declares its Admin requirement on the route/controller, so the minimal host can exercise it through real authentication/authorization middleware without using production JWT settings. The fixture’s separate configuration comes from inline DI and seed setup. [HTTP fixture](../../LifeLink.Tests/Api/ReviewedDonorsTests.cs#L23), [controller](../../LifeLink.Api/Controllers/ReviewedDonorsController.cs), [repository](../../LifeLink.Infrastructure/Repositories/ReviewedDonorRepository.cs)

```mermaid
flowchart LR
    Unit["xUnit service case"] --> App["Real application service"]
    App --> Stub["Moq interface completes controlled calls"]
    Http["xUnit HTTP case"] --> Client["HttpClient on loopback"]
    Client --> Host["Separate ASP.NET Core host and synthetic auth"]
    Host --> Query["Real reviewed donor service and repository"]
    Query --> Sqlite["Seeded in-memory SQLite tables"]
```

## 7. Real LifeLink test walkthroughs

### Nearby donors — verify delegation at the correct boundary

`DonorServiceNearbyMatchingTests.GetNearbyDonorsAsync_ValidRequest_CallsRepository` prepares a repository result with a total count of 25 and two page items. It stubs an exact group, coordinate pair, radius, page and page size (the token matcher is open in this case). The act calls the actual service. The excerpt below shows the act and returned-data assertions.

```csharp
var result = await _sut.GetNearbyDonorsAsync(
    "O+",
    13.3409,
    74.7421,
    20,
    1,
    10);

Assert.Equal(25, result.TotalCount);
Assert.Equal(2, result.Items.Count);
```

The call should preserve the request center and paging arguments. The next assertion in the source verifies precisely one matching repository invocation. A coordinate swap or argument regression would break this contract. The case does not derive the numbers through a filter. Other facts and theories check lowercase/whitespace normalization, validation, cancellation forwarding, and overflow. [Matching tests](../../LifeLink.Tests/Services/DonorServiceNearbyMatchingTests.cs#L77)

### Request creation — test the owner-facing outcome and queued work

`BloodRequestServiceTests.CreateBloodRequestAsync_WithValidCommand_ShouldCreateRequest` builds a command with a valid city, requester, group and urgency. The city stub returns true, and the `AddAsync` callback assigns request ID 101 to simulate the persistence result. The command includes coordinates. Awaiting `CreateBloodRequestAsync` exercises the real service. The assertions check the returned ID, requester and business fields, verify `AddAsync` once, and verify `EnqueueDonorNotification(101)` once. This demonstrates the scheduling request without starting a Hangfire worker. The neighboring invalid-input cases guard against reaching persistence with an unsupported group or invalid quantity. [Creation tests](../../LifeLink.Tests/Services/BloodRequestServiceTests.cs#L66), [scheduler branch](../../LifeLink.Application/Services/BloodRequestService.cs#L148)

### Donor conflict — verify rejection and absence of a write

`RequestResponseServiceTests.UpdateResponseStatusAsync_AcceptDonorHasOtherActiveCommitment_ThrowsInvalidOperationException` sets a pending response, a live request and a compatible donor. The mock responds `true` for `HasOtherActiveCommitmentAsync(5, 201, ...)`. The constructor runs the simulated transaction delegate.

```csharp
await Assert.ThrowsAsync<InvalidOperationException>(
    () => _service.UpdateResponseStatusAsync(
        201, 20, RequestResponseStatus.Accepted));

_responseRepositoryMock.Verify(r => r.LockDonorForCommitmentAsync(
    5, It.IsAny<CancellationToken>()), Times.Once);

_responseRepositoryMock.Verify(r => r.UpdateAsync(
    It.IsAny<RequestResponse>(), It.IsAny<CancellationToken>()), Times.Never);
```

The act attempts to accept the response. The exception assertion captures rejection, and the `Verify` calls establish that service code requested a lock and performed no response write. This catches bypassing the commitment check. It does not establish that SQL locking serializes two concurrent operations or that a real transaction rolls back. [Commitment test](../../LifeLink.Tests/Services/RequestResponseServiceTests.cs#L428)

### Fulfillment — acceptance must leave the request open

`UpdateResponseStatusAsync_AcceptEnoughDonors_DoesNotFulfillRequestUntilDonationConfirmation` arranges a pending response and a live request. It sets up a compatible donor with no conflict and makes the accepted count available on the mock. After the service records acceptance, the test checks `Accepted` on the response, `Open` on the request and no request status write. It guards the business distinction between commitment and fulfillment. It exercises `RequestResponseService`, not `DonationService`’s confirmation, cooldown, or dispute transaction. [Acceptance test](../../LifeLink.Tests/Services/RequestResponseServiceTests.cs#L491)

### Admin authorization and API contract — exercise real HTTP middleware

`ReviewedDonorsTests.Requires_an_authenticated_admin` passes null, Requester and Donor roles into the same test. The first case has no synthetic identity and expects 401. The next two identities expect 403.

```csharp
using var request = CreateRequest(Endpoint, role);
using var response = await _client.SendAsync(request);
Assert.Equal(expected, response.StatusCode);
```

The helper uses an optional header on a loopback request. The real app middleware challenges or forbids access based on the test principal. Other cases send Admin, inspect results, and assert that `AssertDonor` sees exactly `bloodGroup`, `name`, `place` and `status`. Returning a contact field or applying paging before filtering would break the relevant case. The auth double replaces token issuance and validation, while the HTTP status and payload are real outputs from this fixture. [Authorization theory](../../LifeLink.Tests/Api/ReviewedDonorsTests.cs#L124), [response assertions](../../LifeLink.Tests/Api/ReviewedDonorsTests.cs#L163)

### Other coverage boundaries

The Haversine utility has identity, symmetry, known-distance and invalid-coordinate cases. Those checks run C# math. They do not exercise EF geography SQL. There is no dedicated test class for `DonationService` finalization/dispute, targeted invitations, the Ollama assistant and its tool loop, notification delivery, Hangfire expiration jobs or browser end-to-end interactions in the inspected project. Mocks of scheduler/notification interfaces in other tests can establish the caller contract. They leave actual background processing and delivery outside their scope. [Distance tests](../../LifeLink.Tests/Utilities/DistanceCalculatorTests.cs), [AI guide](02-LLM-OLLAMA-AGENT-LEARNING-GUIDE.md)

## 8. Unit versus integration tests in LifeLink

| Dimension | Unit tests | Reviewed-donor HTTP integration tests |
| --- | --- | --- |
| Purpose | Isolate domain rules and service behavior | Exercise route, policy, query, serialization and contract together |
| Scope | Single unit plus controlled collaborators | Several real application layers under a separate host |
| Dependencies | In-process objects and Moq | Loopback host, SQLite and a synthetic auth scheme |
| Speed | Typically shorter setup and less I/O | Host and database setup per case, with no measured comparison here |
| Database involvement | Repository calls are simulated | Real SQLite SQL over manually seeded minimal tables |
| External services | Simulated or absent | No production SQL Server, SMTP or Ollama |
| Isolation | Independent construction and test-controlled results | Fresh host and open in-memory connection per case |
| Reliability | Predictable input, limited integration evidence | Stronger endpoint evidence, provider- and fixture-specific scope |
| Maintenance | Update only when behavior or contract changes | Maintain test host, seed schema, data cases and HTTP assertions |

## 9. Testing drawbacks and improvements

- **Over-mocking and brittleness.** Assert the business effect first and only verify interactions that are observable at a boundary or necessary to correctness. Mocking every internal step makes harmless refactors costly.
- **Poor data and flaky tests.** Pick distinct coordinates, rows on both sides of the radius, multiple roles and workflow edges. For time-sensitive branches use a controlled clock and test around exact expiry. Isolate host state and avoid arbitrary delays.
- **Coverage without strong assertions.** A test can execute a line without checking its result. Review invalid cases, assertions and concurrency scenarios before interpreting any coverage number.
- **SQL realism.** Add a disposable SQL Server fixture using the actual NTS mapping, geography cases, real joins and representative schema. Add a simultaneous response/invitation acceptance test for the shared donor-lock invariant and a rollback test for partial confirmation failure.
- **Workflow tests.** Add direct tests for confirmation/dispute, cooldown and invitation collaboration. Verify notification persistence and expiry claims with disposable infrastructure, then add a small browser smoke suite around role-based workflows.
- **AI tests.** Stub `IDonorAgentProvider` to return an invalid name, early final, duplicate call and budget exhaustion. Verify scoped tool calls and structured outcomes. Supplement with a synthetic model-quality suite, separate from deterministic CI cases.
- **Execution evidence.** Capture reproducible TRX, test discovery/output and Cobertura reports from a clean authorized environment. Investigate the recorded testhost timeout before deriving pass rates or deciding which suite can gate releases.

## 10. Interview preparation

### Beginner

1. **What is software testing?** It compares observed behavior with an expectation. A test can show that a change broke an important workflow rule.
2. **What is a test scenario?** A behavior to investigate, such as reviewed-donor access. It can include many individual inputs and expected outcomes.
3. **What is a test case?** An executable or manual instance of a scenario. Getting 403 with a Requester principal is a specific case.
4. **What is unit testing?** Testing a small part with controlled inputs and collaborators. For example, exercise the donor matching service while substituting its repository.
5. **What is integration testing?** Testing how real pieces work together. An HTTP fixture can use real routing, roles, service code, EF and a test database.
6. **What is end-to-end testing?** Testing an entire user journey across integrated parts, often through the browser. It can catch interactions excluded from isolated API tests.
7. **What is a regression test?** A test that protects a previously working requirement or a fixed defect. It makes the failure reproducible after later edits.
8. **What is a smoke test?** A small set of quick checks that establishes basic operation. A readiness endpoint and a critical API path can be useful examples.
9. **What is xUnit?** A .NET testing framework that provides test declarations, assertions and lifecycle support. The runner discovers and executes its tests.
10. **What is the difference between Fact and Theory?** A Fact is a standard case with no supplied data parameters. A Theory evaluates behavior across data rows using test parameters.
11. **What does InlineData do?** It supplies an input row directly in an attribute. This is convenient for short primitive values and expected results.
12. **What is Arrange–Act–Assert?** Build the scenario, exercise the behavior and check the result. The sections make it clear which behavior caused a failure.
13. **Why mock a repository?** To control the input the service receives, including an empty result or a failure. It lets the test exercise business logic without involving production storage.
14. **What is a stub?** A collaborator that returns preconfigured results. It supplies an input to the unit being tested.
15. **What is a mock?** A configurable double that can record and verify interactions. The same object can supply canned results and verify relevant calls.
16. **What is code coverage?** A count of connected source lines or branches executed under instrumentation. It does not measure how strong the assertions are.
17. **What is a flaky test?** A test that sometimes changes verdict without a meaningful code change. Shared state, clock boundaries and unreliable dependencies are common causes.
18. **What makes a test deterministic?** The inputs and relevant environment are controlled. A deterministic test settles on the same result for the same code under those conditions.
19. **What is a test fixture?** Setup and teardown that provide the test context. A fixture can prepare a database, construct a host or establish reusable objects.
20. **What is a testing pyramid?** A distribution heuristic that favors fast isolated tests while retaining enough real integration and user-journey scenarios for system risk.

### Intermediate

1. **How do you test an asynchronous method?** Use an async Task test and await the method before asserting output. Await ThrowsAsync when the business contract expects an exception.
2. **When should you use MemberData?** Use it for data from a static member, including more complex or shared rows. Consider ClassData for a reusable external data source.
3. **What does Moq Setup express?** It matches a specific interaction and defines the behavior of that collaborator. Require relevant parameters explicitly so a wrong value changes the test result.
4. **How do ReturnsAsync and ThrowsAsync differ?** One returns an awaitable success containing a value, and the other models a failure in the async operation. Choose the stub that reflects the branch you want the unit to handle.
5. **When use It.IsAny versus It.Is?** It.IsAny works for values irrelevant to the behavior under test. It.Is constrains a value, for example checking the entity’s ownership fields during persistence.
6. **How does Verify work?** It inspects calls recorded by a mock and checks a matching expression and expected count. Verify observable interactions such as avoiding writes on invalid input.
7. **What is the difference between strict and loose mocks?** Strict mocks throw on unconfigured calls. Loose mocks accept them and can return defaults, so useful assertions matter either way.
8. **How does Callback support assertions?** It can capture an argument or simulate persistence, such as assigning the ID returned by a database insert. Assert the meaningful result of that action.
9. **What does Times.Never prove?** The matching mock interaction did not happen in this execution. It does not prove the same guarantee for other participants or all possible runtime inputs.
10. **What should a fixture constructor do?** Set up regular per-test objects. Use async lifecycle support for awaited initialization and cleanup. Avoid sharing mutable state accidentally.
11. **How do you test authorization at HTTP level?** Create principals representing unauthenticated and disallowed/allowed roles, exercise the route and assert status and response visibility. Test production token checks separately if you used a synthetic handler.
12. **Why assert a response field set?** A contract can require omission of contact or internal fields. Checking both exact property keys and selected values catches leaks and mapping regressions.
13. **When should a mapper have tests?** When it converts meaningful shapes such as enum text to domain state. Test representative valid values and behavior for corrupted or unknown input.
14. **How should you choose unit-test data?** Pick meaningful equivalence classes and boundaries. For radius, test valid interior, zero, upper bound and overflow-related cases.
15. **Can SQLite verify SQL Server queries?** It can exercise relational behavior for queries that work on both providers. SQL Server spatial types, locks, stored procedures and collation need provider-specific validation.
16. **Which dependencies should remain real in a domain test?** Use the actual domain entities, value objects and transition logic under test. Only isolate independent collaborators if they complicate the behavior.
17. **What does an automated test gate do?** It runs tests before promotion, so failures can block later pipeline steps. Workflow YAML provides configuration evidence. Running results require pipeline evidence.
18. **Why separate test data from real data?** Synthetic fixtures make tests reproducible and prevent exposure or modification of production records. They also let tests force failures safely.
19. **How do you measure coverage?** Run the suite with instrumented collection, inspect generated reports and document scope. Keep pass rate and line/branch coverage distinct.
20. **How do you test cancellation forwarding?** Use a known token and assert the dependency received it. Use a controllable delayed dependency if you also want to assert cancellation behavior.

### Advanced

1. **Why avoid over-mocking EF Core DbContext?** In-memory LINQ over mock collections can return plausible values without executing provider translation. Use repository doubles for application behavior and SQL Server for provider claims.
2. **How would you test a donor commitment race?** Run competing authorized actions against a disposable SQL Server with shared donor data and coordinated start. Assert one allowable commitment and inspect database state and conflicts.
3. **How do you test transaction rollback?** Force a deterministic failure after an earlier write and observe every relevant row through a fresh context. A mock transaction wrapper cannot provide this evidence.
4. **How should you test expiring requests without flaky clocks?** Supply a controllable time source, choose exact before/after instants, and prevent test order or time zones from affecting assertions.
5. **How would you test database pagination?** Seed records with tied sort keys and mixed eligibility. Assert expected page contents, stable tie-break order and totals for the real provider.
6. **What is the trade-off of a shared database fixture?** It can reduce startup cost but risks test interference. Use per-case transactions, reseeding or isolation suited to the engine and test design.
7. **Do multiple test methods mean strong coverage?** A large method/case count can still leave the highest-risk behavior untested. Map business invariants and interfaces to specific assertions and providers.
8. **How do you detect tests that mirror implementation?** Look for duplicated business expressions or detailed assertions on internal call sequences. Describe the expected rule independently and test the public effect.
9. **How would you test AI orchestration deterministically?** Script provider decisions and tool outputs through mocks, assert scope, retry or duplicate behavior, and verify final and exhausted outcomes without invoking a live model.
10. **How does a model-quality evaluation differ from a unit test?** Evaluate factual alignment and draft extraction on synthetic datasets across model versions. Unit tests verify bounded deterministic code around the provider.
11. **What production risks are missed by a synthetic auth handler?** JWT validation settings, cookie behavior and runtime authentication transport are outside that handler. Add separate auth integration tests for those behaviors.
12. **What can you learn from a failed test discovery run?** Distinguish no discovered tests from an adapter or testhost startup problem. Capture diagnostics and environment information before interpreting any apparent pass count.
13. **How would you add notification tests without relying on timing?** Substitute the transport at unit level and test persistence with a disposable database. For worker integration, use deterministic scheduled inputs and observe durable outcomes.
14. **Why care about a cold-start smoke test?** It can expose missing configuration, database or service dependencies even when unit tests pass. Keep scope small and run against an explicitly authorized target.
15. **What does an exact exception type assertion buy?** It protects the service contract when callers map exception classes to behavior. Avoid asserting exact wording unless it is a public requirement.
16. **How can property-based testing help here?** Generate varied valid points or state sequences and check invariants such as distance symmetry or impossible transitions, while keeping readable fixed regression cases.
17. **How could you test a spatial radius boundary?** Seed known geography points inside, outside and near the chosen boundary. Validate observed kilometers and allow a justified tolerance instead of comparing distant-model results exactly.
18. **How do you isolate state under parallel execution?** Avoid shared mutation or create case-specific stores and identifiers. Share only immutable or explicitly coordinated fixtures.
19. **What is a contract test for an external adapter?** It checks the request and response shape the adapter expects, including errors and version changes. Use recorded synthetic fixtures or a controlled provider environment.
20. **How would you decide which failing tests block a release?** Require deterministic checks of core invariants and contracts, then keep external dependency checks reproducible and explicit. Investigate flaky failures rather than treating them as evidence that the application passed.

### LifeLink scenarios

1. **What packages does LifeLink use for tests?** xUnit, its Visual Studio adapter, Microsoft.NET.Test.Sdk and Moq are core. SQLite supports the HTTP integration fixture, and coverlet is installed for collection.
2. **How are 151 declared cases calculated?** Add 62 Facts and 89 InlineData rows for the 26 Theories. There are 88 test methods across 11 classes. Source count does not establish execution.
3. **Why can’t I claim 151 tests passed?** The prior testhost attempt recorded zero executed tests and did not include the HTTP fixture. An actual completed run report is needed for verdicts.
4. **What test checks nearby-donor forwarding?** GetNearbyDonorsAsync_ValidRequest_CallsRepository configures IDonorRepository and checks page data and invocation arguments. It does not execute a spatial database query.
5. **What catches invalid nearby pagination?** DonorServiceNearbyMatchingTests has invalid page and page-size cases and guards offset overflow. This is service-level validation against a mocked repository.
6. **How does the conflict test simulate a transaction?** The unit-of-work mock calls the operation delegate directly. That exposes branch logic without providing transaction isolation or database locks.
7. **How does LifeLink assert an existing donor commitment?** The service test stubs HasOtherActiveCommitmentAsync to true, expects InvalidOperationException, verifies a donor lock request and verifies no response update.
8. **What test keeps commitments separate from fulfillment?** UpdateResponseStatusAsync_AcceptEnoughDonors_DoesNotFulfillRequestUntilDonationConfirmation checks that the response is accepted and the request stays open. Donation confirmation itself is not executed.
9. **What does the reviewed-donor test host use?** A loopback WebApplication, HttpClient, a synthetic auth scheme and real EF SQLite query components. It registers its own dependencies.
10. **How is the reviewed-donor database initialized?** Open an in-memory SQLite connection, attach a dbo database and seed minimal tables with SQL. The custom read-query DbContext omits mapped entities.
11. **How do you test unauthenticated versus forbidden access?** Omit Test-Role for a 401 case and send Requester or Donor for 403. An Admin principal is used in success tests.
12. **What does the reviewed-donor contract expose?** Each item exposes name, bloodGroup, place and status. The fixture asserts the exact names to catch unwanted fields.
13. **Does the Haversine test validate SQL Server geography?** No. It runs DistanceCalculator in .NET. Geometry translation and SQL units need SQL Server integration coverage.
14. **Where are direct assistant tests?** No dedicated donor-agent or Ollama test class was found. Start by scripting IDonorAgentProvider and verifying the read-only tool contract and failure handling.
15. **What should be tested next for LifeLink?** Prioritize real SQL Server geography and concurrency, two-party donation finalization, and assistant tool boundaries. Retain repeatable run artifacts before publishing quality metrics.

### Two-minute interview explanation

I use xUnit tests at several boundaries in LifeLink. Domain cases exercise request and response transitions directly. Moq-based service cases control repository data, tokens and external collaborators, which lets me test matching inputs, role-dependent reads and conflicting commitments deterministically. In the conflict test I check that the service rejects acceptance, requests the shared lock and performs no response update. The unit-of-work mock executes a delegate, so it does not prove SQL concurrency.

For the reviewed-donor API, a separate ASP.NET Core host runs on a loopback port with SQLite and synthetic role authentication. Real HTTP requests check 401 and 403 behavior, filters, paging and the four-field JSON contract. That setup covers several layers together and leaves SQL Server geography, production JWT transport, delivery infrastructure and full browser workflows for separate tests. The baseline inventory has 151 declared cases, and I would report pass rates or coverage only after a completed run.

### Interview examples

- **Unit case.** “I isolated the service and configured the repository to report an existing active commitment. The public result must be a rejection, and the mock must observe no status write.”
- **Integration case.** “I launched a minimal test host, seeded an in-memory relational database, sent real HTTP requests and asserted access rules and the returned JSON shape.”
- **Improvement.** “I would add disposable SQL Server fixtures for geography and concurrency, then cover donation confirmation and the assistant’s deterministic decision handling.”

## Glossary

- **AAA** — Arrange, Act, Assert.
- **SUT** — System under test, the production unit being exercised.
- **Test double** — A substitute for a collaborator.
- **Stub** — Supplies test-controlled values or failures.
- **Mock** — A double with test-verifiable interactions.
- **Fixture** — Setup and cleanup for the test environment.
- **TRX** — A test results artifact used by the .NET test tooling.
- **Coverage instrumentation** — Collection of which lines or branches executed.

## Revision checklist

- [ ] Write a Fact and a Theory with an explanatory failure case.
- [ ] Show an awaited ThrowsAsync assertion and a cancellation forwarding check.
- [ ] Explain why a mock verification cannot prove database locking.
- [ ] Trace the SQLite HTTP fixture from seed rows to serialized response.
- [ ] Separate declared cases, execution, pass rate and coverage.
- [ ] Name the next tests for geography, donation confirmation and assistant reliability.
