# TESTING AND QUALITY ASSURANCE

<a id="q14-1"></a>

## Q14-1

### Question

What is the test portfolio’s proven scope?

### Difficulty

Intermediate

### Concept

Test source, observed execution, and code coverage are distinct evidence.

### Detailed Answer

The develop tree declares 151 xUnit cases across 11 classes. Moq covers service seams and the reviewed-donor fixture uses HTTP with SQLite and a synthetic principal. The previous audit’s testhost timed out before running cases and found no coverage report.

### Project Implementation

LifeLink.Tests.csproj, service fixtures and ReviewedDonorsTests show the tools and test boundaries.

### Source Code Reference

[LifeLink.Tests/LifeLink.Tests.csproj](../LifeLink.Tests/LifeLink.Tests.csproj) · [LifeLink.Tests/Api/ReviewedDonorsTests.cs](../LifeLink.Tests/Api/ReviewedDonorsTests.cs) · [LifeLink.Tests/Services/RequestResponseServiceTests.cs](../LifeLink.Tests/Services/RequestResponseServiceTests.cs) · [archive/TESTING_AND_QUALITY.md](archive/TESTING_AND_QUALITY.md)

### Why This Approach?

A source inventory shows planned assertions. Actual results require a completed run.

### Alternatives

Use complementary real SQL Server and browser suites to test provider and end-to-end behavior.

### Real-World Scenario

An interviewer asks whether 151 passed.

### Follow-up Questions

How many HTTP routes have a fixture?

One unique verb/path pair in the develop inventory.

### Interview-Ready Answer

I can discuss 151 declared cases and one HTTP fixture. Runtime pass rate and coverage remain unmeasured.

---

<a id="q14-2"></a>

## Q14-2

### Question

Why is SQLite useful for reviewed donors and insufficient for spatial locking cases?

### Difficulty

Advanced

### Concept

Test substitutes retain some relational behavior while changing the database engine.

### Detailed Answer

The fixture exercises authorization, projections and relational query behavior through a real HTTP handler. SQLite does not reproduce SQL Server geography, UPDLOCK or deployment cookie behavior, so a SQL Server suite and browser deployment smoke tests would address those gaps.

### Project Implementation

ReviewedDonorsTests creates an isolated fixture and uses a synthetic auth handler. DonorRepository and RequestResponseRepository use SQL Server-specific behavior.

### Source Code Reference

[LifeLink.Tests/Api/ReviewedDonorsTests.cs](../LifeLink.Tests/Api/ReviewedDonorsTests.cs) · [LifeLink.Infrastructure/Repositories/DonorRepository.cs](../LifeLink.Infrastructure/Repositories/DonorRepository.cs) · [LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs](../LifeLink.Infrastructure/Repositories/RequestResponseRepository.cs#L197)

### Why This Approach?

A cheap relational fixture is useful for contracts while provider-specific tests target SQL semantics.

### Alternatives

A disposable SQL Server container improves fidelity with higher startup cost and maintenance.

### Real-World Scenario

A query passes on SQLite yet produces an expensive SQL Server plan.

### Follow-up Questions

What result would you retain?

TRX, pinned SDK/runtime, schema version and coverage output if generated.

### Interview-Ready Answer

SQLite is useful for the reviewed-donor contract. I’d use SQL Server for concurrency and geography.
