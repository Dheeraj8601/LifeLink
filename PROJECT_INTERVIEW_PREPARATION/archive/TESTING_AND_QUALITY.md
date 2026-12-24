# Testing and quality engineering

## Test inventory

The `develop` xUnit project references Moq for isolated service tests, EF SQLite for the reviewed-donor HTTP fixture, and coverlet as a collector. There are 88 test methods (62 facts, 26 theories) and 151 declared cases (62 facts + 89 inline data rows). No case-discovery duplicates are included in this source count.

| Test class | Cases | Verified from source |
|---|---:|---|
| `DistanceCalculatorTests` | 20 | Haversine distance, identity, symmetry, coordinate boundary/validation |
| `BloodRequestMapperTests` | 3 | Persistence/domain mapping |
| `PasswordHasherTests` | 3 | Hash and credential verification behavior |
| `RequestResponseMapperTests` | 10 | State mapping cases |
| `RequestResponseTests` | 10 | Domain state and validation |
| `BloodRequestTests` | 12 | Request state and validation |
| `BloodRequestServiceTests` | 25 | Request creation, lifecycle, ownership, paging and cancellation rules |
| `DonorServiceNearbyMatchingTests` | 37 | Compatibility, matching/service validation and radius/paging behavior |
| `DonorServiceTests` | 3 | Donor service behavior |
| `ReviewedDonorsTests` | 11 | Actual HTTP route over a hosted test app with SQLite and synthetic auth |
| `RequestResponseServiceTests` | 17 | Eligibility, conflicting commitments, responses and fulfillment boundaries |
| **Total** | **151** | **11 classes** |

One unique verb/path pair is exercised through HTTP: `GET /api/admin/donors/reviewed`. Four facts and seven theory rows check Admin access, rejected roles, query validation, four-field projection, default/filtered results and empty pages. The fixture uses SQLite and a synthetic test authentication handler. Its behavior is narrower than full production SQL Server, cookie auth and proxy validation. [ReviewedDonorsTests](../../LifeLink.Tests/Api/ReviewedDonorsTests.cs#L23), [test project](../../LifeLink.Tests/LifeLink.Tests.csproj)

Four core business workflows have explicit automated source assertions under this report's grouping: donor matching, request lifecycle, request responses and reviewed-donor access/filtering. This is a source coverage inventory. The password-hasher and mapping tests are component coverage. No browser E2E, frontend component test runner, SQL Server spatial integration suite, deployed smoke suite or dedicated end-to-end tests for SignalR, Hangfire, donation confirmation, invitations, mail or Ollama were identified.

## Execution and build evidence

The audit used temporary output directories and an offline backend restore from the installed NuGet cache. The SQLite HTTP fixture was excluded from execution because it creates and seeds a database. The audit did not run application endpoints, migrations, load tests or production checks.

| Check | Observed result |
|---|---|
| Dependency restore | Succeeded for all five solution projects using .NET SDK 10.0.404 and the local NuGet cache. |
| Backend Release build | The isolated build emitted the Domain and Application assemblies, then stopped reporting progress during the audit. Full backend build status is **NOT MEASURED**. |
| Unit execution | The existing-binary check timed out waiting for the testhost after 90 seconds. Its TRX recorded 0 executed cases. Source declares 140 non-database cases. Observed passed, failed and pass rate are **NOT MEASURED**. |
| HTTP integration execution | 11 source cases identified. This fixture was outside the audit run. |
| Frontend production build | Passed, exit 0. Vite 8.3.8 on Node 22.23.5 transformed 176 modules in the reported 3m 6s. JavaScript was 496.81 kB raw / 142.79 kB gzip. CSS was 254.59 kB raw / 35.74 kB gzip. These are local build output and timing, with installed dependencies and a temporary output path. |
| Frontend ESLint | Failed, exit 1. The CLI reported 14 errors and 0 warnings across 10 files. Nine were `react-hooks/set-state-in-effect`, three were `react-hooks/purity`, and two were `react-refresh/only-export-components`. Examples appear in [DashboardPage](../../LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx#L104), [DonorAIAssistant](../../LifeLink.Client/src/features/donorAgent/components/DonorAIAssistant.jsx#L50), and [AuthContext](../../LifeLink.Client/src/features/authentication/context/AuthContext.jsx#L118). |
| Coverage | **NOT MEASURED**. No report was produced or found. |

The pre-existing-binary TRX is `preexisting-unit.trx` under the audit's temporary `LifeLink-audit-artifact-98f3cb66fe6b4552bd59abe1b5136095` directory. The timed-out harness produced no individual test verdicts.

## Automated quality gates

- The deployment branch defines `dotnet test LifeLink.slnx --configuration Release --no-restore` before publish/deploy. The next steps fail to run by default if testing fails. The deployment branch's test inventory differs from develop because it lacks the reviewed-donor fixture. Passing Actions runs and a branch protection requirement were not verified. [Pipeline analysis](DEVOPS_AND_DEPLOYMENT.md)
- React defines an ESLint command and Vite build command. Neither is declared in the GitHub Actions API workflow. A local build or lint result does not establish that a remote pipeline enforces it.
- Coverlet is installed as a collector. No coverage report was found, so line and branch coverage are **NOT MEASURED**. No coverage threshold, dependency scan gate, frontend test gate or post-deploy gate was evidenced.
- `LifeLink.Api/LifeLink.Api.http` is a manual HTTP artifact. Its presence does not add automated endpoint coverage. Build artifacts found in the checkout lack independent provenance and were only treated as pre-existing artifacts.
