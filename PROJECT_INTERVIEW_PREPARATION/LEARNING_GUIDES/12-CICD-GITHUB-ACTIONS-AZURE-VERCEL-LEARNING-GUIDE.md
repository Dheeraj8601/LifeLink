# Understanding CI/CD — GitHub Actions, Azure App Service and Vercel in LifeLink

**Reading path.** Follow a commit from trigger to artifact, then follow a production browser request through Vercel to the Azure-hosted API. Release evidence comes from `deployment/azure-vercel` at `68fbf55`. Application examples from `develop` at `09c5fd5` are labeled. Provider dashboard settings and live outcomes require separate evidence.

## 1. Why automate integration and releases?

**Continuous integration** builds and verifies changes frequently so integration failures surface quickly. **Continuous delivery** keeps a validated release candidate available and may preserve a manual release decision. **Continuous deployment** automatically releases qualifying changes to a target. A source workflow shows intended behavior. Its run records, deployed revision and runtime checks answer different questions.

| Term | Meaning |
| --- | --- |
| Workflow | Event-driven definition containing jobs |
| Job | Group of steps scheduled on a runner |
| Runner | Machine/environment executing a job |
| Step | Shell command or reusable action within a job |
| Artifact | Build output such as a .NET publish directory or Vite static files |
| Environment | Deployment target with its own settings and optional protections |
| Smoke check | Short verification of critical behavior after release |
| Rollback / roll-forward | Restore an earlier compatible revision or release a fix |

## 2. Evidence and branch layout

| Ref or provider | Repository evidence |
| --- | --- |
| `develop` at `09c5fd5` | Application baseline, including reviewed-donor UI, endpoint and HTTP fixture. No tracked Azure workflow or Vercel rewrites on this ref |
| `deployment/azure-vercel` at `68fbf55` | Azure API workflow, Vercel rewrites, deployment notes and Azure SQL migration baseline. This ref predates Reviewed Donors |
| Documentation branch | Publishes learning material. It is outside the branch filter for the API workflow and the Vercel production branch described in the deployment notes |
| Azure App Service | Linux ASP.NET Core hosting target documented for the API |
| Azure SQL | Managed relational database documented for domain data and SQL-backed Hangfire storage |
| Vercel | Documented Git-connected Vite build and edge rewrite configuration |

The branch names, local objects and committed config are independently checkable. The current production revision, provider settings and historical job outcomes are separate. Inspect release-specific artifacts from the docs branch without changing checkouts:

```powershell
git show deployment/azure-vercel:.github/workflows/deploy-api.yml
git show deployment/azure-vercel:LifeLink.Client/vercel.json
git show deployment/azure-vercel:miscellaneous/LifeLink-Deployment-Process.md
git diff --name-status develop deployment/azure-vercel
```

These commands read Git objects. The deployment document is the source for reported dashboard settings and provider observations, rather than a substitute for current provider access. [Deployment audit](../archive/DEVOPS_AND_DEPLOYMENT.md)

## 3. GitHub Actions — actual API workflow

The YAML declares one `build-and-deploy` job on `ubuntu-latest`, `permissions: contents: read` and SDK selection `10.0.x`. The configured push branch is `deployment/azure-vercel`, and the push must also change a matching path: API, Application, Domain, Infrastructure, Tests, solution or workflow. Frontend-only paths and `global.json` alone are not in that array. `workflow_dispatch` adds a manual trigger, whose availability depends on GitHub’s default-branch workflow rules. The YAML has no pull-request trigger.

| Step | Actual action or command | Why it matters |
| --- | --- | --- |
| 1. Checkout | `actions/checkout@v4` | Materializes the source revision |
| 2. SDK setup | `actions/setup-dotnet@v4` with `10.0.x` | Installs SDK tooling; `global.json` still participates in SDK selection |
| 3. Restore | `dotnet restore LifeLink.slnx` | Resolves .NET solution dependencies |
| 4. Test | `dotnet test LifeLink.slnx --configuration Release --no-restore` | Failing tests normally block later default-success steps |
| 5. Publish | `dotnet publish LifeLink.Api/LifeLink.Api.csproj --configuration Release --no-restore --output ./publish` | Creates deployable API files |
| 6. Deploy | `azure/webapps-deploy@v3` with app name, publish profile and `package: ./publish` | Uploads the published API files to App Service |

These are two adjacent steps from the checked-in workflow.

```yaml
- name: Restore dependencies
  run: dotnet restore LifeLink.slnx

- name: Run tests
  run: dotnet test LifeLink.slnx --configuration Release --no-restore
```

The test step depends on the completed restore and leaves the later publish/deploy steps under normal job success conditions. The API package comes from the same run. This is `deployment/azure-vercel:.github/workflows/deploy-api.yml`. It uses the same job’s `./publish` directory rather than uploading a separately reusable Actions artifact. It declares no environment approval block, explicit concurrency group, migration step, frontend lint/build, post-deploy smoke check or rollback automation. `contents: read` scopes the GitHub token. Azure access for the deploy action comes from the publish-profile secret reference. [GitHub Actions workflow syntax](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax)

```mermaid
flowchart LR
    P["Deployment branch push matching paths"] --> Job["GitHub Actions job"]
    M["Manual dispatch where available"] --> Job
    Job --> S["Checkout, SDK and restore"]
    S --> T["Run Release tests"]
    T --> A["Publish API and deploy package"]
    A --> Azure["Azure App Service"]
    Git["Vercel Git integration as documented"] --> Vite["Build React and Vite"]
    Vite --> Edge["Static site and route rewrites"]
```

## 4. Azure App Service and Azure SQL

App Service hosts the ASP.NET Core process, supplies runtime configuration and exposes logs. Azure SQL stores application data and backs Hangfire storage. The deployment notes describe a Linux App Service and a Free F1 plan at the time. Current plan, instance count, WebSocket settings and effective hosting behavior require provider verification.

- **Deploy identity.** YAML references the secret `AZURE_WEBAPP_PUBLISH_PROFILE` via the deploy action’s `publish-profile` input. Treat the profile as a sensitive credential. Azure documents federated OIDC as another integration choice that can avoid a long-lived profile. It is not the approach in this YAML. [Azure App Service GitHub Actions](https://learn.microsoft.com/azure/app-service/deploy-github-actions)
- **Runtime configuration.** The deployment API reads `ConnectionStrings:LifeLinkDb`, often configured via `ConnectionStrings__LifeLinkDb`. Develop reads the different key `LifeLinkConnection`. Other documented settings include JWT, allowed origins, SMTP and password-reset frontend URL. Runtime settings and the Actions deployment credential have different scopes and lifetimes.
- **Schema lifecycle.** The branch includes `20261215121019_InitialCreate` with designer and snapshot, plus an Azure SQL schema export. The guide reports comparing an existing database and recording its EF baseline. The workflow has no migration step. Validate schema, stored procedures, indexes and Hangfire storage independently during release planning. [EF Core guide](08-EF-CORE-LEARNING-GUIDE.md)
- **External dependencies.** Running the API does not establish that SMTP or Ollama is available. A localhost model URL on an App Service process points to that host, not a developer workstation. Logs and dependency-specific health evidence matter.
- **Scaling.** Multiple instances affect process-local limiting and SignalR group routing. Host sleep and startup delay can affect periodic Hangfire execution. Check Azure settings and observed runtime before making readiness or scaling claims.

## 5. Vercel’s build and rewrite paths

Deployment notes describe Vercel Git integration using `LifeLink.Client` as root, Vite framework, `npm install`, `npm run build`, `dist` output, and `deployment/azure-vercel` as the production branch. The deployment Vite config restricts local HTTPS certificate reading to the development server command instead of requiring that file for a build. Provider project settings are documented, while `vercel.json` is checked in. The API Actions job does not build the frontend.

| Browser path | Release rewrite |
| --- | --- |
| `/api/:path*` | Forward to the Azure API with the API path preserved |
| `/hubs/:path*` | Forward to the Azure SignalR path |
| `/(.*)` | SPA fallback to `/index.html` for matching requests subject to routing and static asset precedence |

A rewrite can proxy a request while retaining the browser-visible URL. A redirect tells the client to navigate to a different URL. In an SPA, direct navigation to an application route such as `/dashboard` needs the HTML entry point. Placing API routing ahead of the general fallback prevents normal API requests from being mistaken for client-side navigation. An ordinary REST response via the proxy does not prove SignalR transport negotiation or WebSocket passage. [Vercel rewrites](https://vercel.com/docs/routing/rewrites), [Vercel Vite configuration](https://vercel.com/docs/frameworks/frontend/vite)

## 6. Browser-to-cloud trace

Actual production-branch Axios base URL selection:

```javascript
const apiBaseUrl =
    import.meta.env.DEV
        ? 'https://localhost:7269/api'
        : '/api'
```

The release client also selects `/hubs/notifications` in production and uses `withCredentials: true`. Guard error messages mention Vite environment variable names, but the shown expressions select hard-coded dev and relative production paths. Variable names in diagnostics are not evidence of runtime lookups.

1. The browser loads the React bundle from Vercel. BrowserRouter resolves the route after the edge returns the SPA entry where needed.
2. `authService.login` posts to the same frontend origin’s `/api/Auth/login`. Vercel matches the API rewrite and forwards the request to the Azure API.
3. The release API processes forwarded headers before HTTPS redirection, uses configured allowed CORS origins and checks Origin or Referer on unsafe methods. It rejects an untrusted supplied origin, and missing/invalid origin information is rejected when in production or when the auth cookie is present.
4. The API looks up the account through EF Core/SQL and returns the JWT in the `LifeLinkAuth` cookie. The deployment ref uses Secure, HttpOnly and SameSite=None. The baseline uses SameSite=Lax. Actual browser cookie acceptance, forwarding and effective TLS/host behavior need live verification.
5. A later `/api/Auth/me` or protected call travels through the same rewrite, and the notification client attempts `/hubs/notifications`. The authenticated API scopes the principal as described in the [JWT guide](06-JWT-AUTHENTICATION-LEARNING-GUIDE.md) and [SignalR guide](05-SIGNALR-REALTIME-COMMUNICATION-LEARNING-GUIDE.md).

```mermaid
sequenceDiagram
    participant B as React browser
    participant V as Vercel frontend origin
    participant A as Azure App Service API
    participant S as Azure SQL
    B->>V: Open dashboard deep link
    V-->>B: SPA entry and assets
    B->>V: POST API login at frontend origin
    V->>A: Rewrite API request
    A->>S: Query account via EF Core
    S-->>A: Account record
    A-->>V: Set-Cookie and user summary
    V-->>B: Forward response
    B->>V: Request API or hub path with eligible credentials
    V->>A: Forward through selected rewrite
    A-->>B: Return result through proxy
```

## 7. Verify and troubleshoot a release

| Symptom | Evidence to gather |
| --- | --- |
| No Actions run | Event ref, changed paths, default-branch rules for dispatch, and workflow permissions |
| Tests failed | Run logs, SDK selection and that release ref’s test inventory |
| App deploy failed | Publish directory, deployment action result, credential availability and target permissions. Do not log secrets |
| API startup failed | Runtime logs, configured connection name, DB permissions and network reachability |
| API returned HTML or deep link 404 | Root/output deployment and precedence of API rewrites and SPA fallback |
| Login returned success, me returned 401 | Browser accepted and sent cookie, rewrite/proxy behavior and API validation diagnostics without token values |
| REST works and hub fails | Check negotiation, transport actually selected, credential handling and edge/App Service support |

A smoke test can validate revision, `/health/live`, aggregate `/health`, city read, session round trip, SPA deep link and realtime inbox behavior separately. SQL readiness is a connection check. It does not establish SMTP, migrations, stored procedures, authorization or live delivery. The deployment notes report selected API and preflight checks. The prior audit recorded a successful local frontend build, ESLint failures and incomplete backend test/build evidence. Neither establishes current release success. [Quality audit](../archive/TESTING_AND_QUALITY.md), [Web API guide](10-ASPNET-CORE-WEB-API-LEARNING-GUIDE.md)

## 8. Release trade-offs and future improvements

| Choice | Benefit | Cost |
| --- | --- | --- |
| GitHub Actions plus App Service and Vercel | Separate static and server runtimes with Git integration | Two release tracks and cross-provider investigation |
| One host for SPA/API | Easier same-origin and revision coordination | Tighter release and scaling coupling |
| Direct cross-origin API calls | Fewer edge proxy dependencies | Cookie, origin and browser policy coordination |
| Deployment slots or protected environments | Controlled release and smoke verification where supported | Hosting, access and schema compatibility planning |
| Containers | Immutable runtime artifact across targets | Registry and image lifecycle operations |

Possible improvements are PR-based CI, a frontend lint/build gate, immutable artifact promotion, short-lived deployment identity, explicit smoke checks, and a rollback/roll-forward plan. Database compatibility matters during rollback, especially with independent frontend/API deployment. No active workflow run, provider dashboard, resource provisioning or production telemetry was accessed for this documentation update.

## 9. Interview preparation

### Beginner

1. **What is CI?** Continuous integration runs repeatable validation against integrated source changes. It helps find incompatibilities before code reaches a deployment target.
2. **What is continuous delivery?** It keeps a tested release candidate ready for deployment. The decision to release can still require approval or another workflow.
3. **What is continuous deployment?** A qualifying validated change is deployed automatically. Whether that means production depends on the configured target.
4. **What is GitHub Actions?** It executes versioned automations when repository events occur. CI/CD is one use of the workflow system.
5. **What is a workflow?** It is an event-triggered automation definition containing one or more jobs. It lives with the source in a YAML file.
6. **What is a job?** It is an execution unit assigned to a runner. Jobs can run independently or declare dependencies.
7. **What is a step?** It is an action or command within a job. Steps usually run consecutively unless configured otherwise.
8. **What is a runner?** It is the environment that executes a job with its checked-out files and installed tools. A workflow may use a GitHub-hosted or self-hosted runner.
9. **What is a deployment artifact?** It is build output prepared for a deploy target. LifeLink publishes API binaries/configuration and separately builds static frontend files.
10. **What does dotnet restore do?** It resolves package dependencies needed by later commands. A successful restore does not validate application behavior.
11. **What does dotnet test do?** It runs tests against the selected source under runner configuration. Read the specific run results before claiming success.
12. **What does dotnet publish do?** It produces files designed for deployment. It does not by itself change a running Azure app.
13. **What is Azure App Service?** It is a managed web hosting service for the server process. The app still needs compatible runtime and application settings.
14. **What is Azure SQL?** It is a managed SQL database service. LifeLink’s API uses a configured SQL connection for persisted data.
15. **What is Vercel?** It is a deployment platform serving the frontend build and routing requests with configured rules. The separate LifeLink API is hosted on Azure.
16. **What is an environment setting?** It is configuration supplied to a process or build target. Separate secrets from public settings and verify which stage reads each value.
17. **What is a workflow secret?** It is a protected input referenced from automation instead of committed in YAML as a literal. The receiving action must still use it safely.
18. **What is a rewrite?** It routes a browser URL to a chosen backend or resource without necessarily changing the visible browser address. This is useful for API proxying and SPA entry fallback.
19. **What is a smoke test?** It is a focused check that essential behavior works after deployment. It does not replace detailed integration or browser tests.
20. **What is a rollback?** It restores a prior release to reduce impact from a bad change. Schema compatibility and irreversible writes can constrain the available rollback options.

### Intermediate

1. **How do workflow branch and path filters combine?** A qualifying push must match both when both are declared. A docs-only or frontend-only change may not trigger the API deployment.
2. **What is workflow_dispatch?** It declares an on-demand workflow trigger. GitHub’s default-branch and permissions rules determine whether and how it is available for a repository.
3. **Why pin or control SDK versions?** It reduces accidental differences across developer machines, runners and deployment. A workflow version range and global.json can interact during selection.
4. **Why run tests before publish/deploy?** It stops a detected regression before the release package is sent. Verify which tests ran and whether later steps use default success conditions.
5. **What does contents: read mean?** It limits repository access through the workflow’s GitHub token. It does not grant or constrain Azure deployment operations supplied by another credential.
6. **What does the App Service publish profile do?** It provides credentials and deployment metadata for the deploy action. Anyone with that credential may have powerful deployment access, so it belongs in a managed secret.
7. **How is OIDC an alternative?** The workflow can exchange a federated identity assertion for short-lived cloud access under configured trust. It requires coordinated cloud and repository setup.
8. **How do build and runtime settings differ?** Build settings can change emitted files. Runtime settings configure the running process. Anything embedded into a public JavaScript bundle must be considered visible to the browser.
9. **What is a Vercel project root?** It tells the platform where to run install and build in a repository. For LifeLink’s documented settings that directory is LifeLink.Client.
10. **What does Vercel serve after a Vite build?** It serves the generated static output. The browser executes React and calls separate API or hub routes at runtime.
11. **Why does BrowserRouter need a fallback?** A hard refresh requests the current client path from the host. Serving the SPA entry allows React Router to render the correct view.
12. **How do redirects differ from rewrites?** A redirect changes the browser’s target and visible URL. A rewrite can proxy that request while keeping the original browser origin.
13. **Why is rewrite precedence important?** API and hub paths should reach their actual backends. A catch-all SPA response to an API route can turn an expected JSON response into HTML.
14. **What does same-origin deployment help with?** The browser addresses the same scheme, host and port for the frontend and proxied requests. Cookie and forwarding behavior still depends on effective response and proxy settings.
15. **Why does a reverse proxy affect auth?** It participates in routing, headers, TLS context and cookie forwarding. The API also needs a deliberate policy for trusting forwarded data.
16. **What is the difference between schema deployment and app deployment?** Schema changes alter database structure and procedure availability. App deploy changes executable code, so each must be compatible during the transition.
17. **How can a health endpoint help distinguish startup failures?** A liveness response shows the host can answer, while SQL readiness can detect an unavailable database connection. Verify additional dependencies separately.
18. **How are preview and production deployments distinct?** They can bind different branches, data, settings and domains. A passing preview is useful evidence but not proof of the production configuration.
19. **What is a deployment slot?** It is a separate target useful for warming or verifying a release before changing traffic when supported. Slot-specific settings and database compatibility still matter.
20. **What is a release revision?** It is the identifiable source or artifact version running in the target. Tracking it helps verify that users are testing the release they intend.

### Advanced

1. **How would you improve supply-chain trust in actions?** Restrict permissions, review dependencies and use approved immutable versions where possible. Keep secret-bearing jobs isolated from untrusted changes.
2. **What does build once, deploy many mean?** Produce and validate an identifiable artifact, then promote the same bytes across environments. Vary runtime settings instead of rebuilding when the artifact is meant to remain equivalent.
3. **How can deployment concurrency cause stale releases?** Several eligible commits may build concurrently and upload out of expected order. Use a deliberate serialization or cancellation strategy and verify the running revision.
4. **How would you coordinate different frontend and API release schedules?** Maintain compatible API contracts through overlapping versions and sequence changes when necessary. Smoke-test the actual deployed pair before enabling new UI flows.
5. **How would you choose a migration strategy?** Plan how old and new code coexist with the schema, test against disposable copies and back up recoverable data. Many teams apply reviewed changes through a separate controlled job.
6. **Why not rollback the API alone after a destructive schema change?** Older code may depend on data or columns that no longer exist. Use expand/contract schema design or a recovery/roll-forward strategy suited to the change.
7. **How would you detect the wrong commit running?** Compare deployment records, artifact provenance and application version metadata. A successful HTTP response is not enough to identify the version.
8. **Why should smoke tests run after deploy?** Builds and unit tests cannot expose all startup, proxy and dependency differences. Test the release target with approved synthetic traffic.
9. **What should be measured for delivery performance?** Track build and deployment durations, queue waits, failures and recovery times from actual runs. Distinguish CI time from app startup and user-visible downtime.
10. **How would you harden deployment identity?** Prefer short-lived credentials where practical, restrict scopes and environment trust, and plan rotation and attribution. Ensure deployment identity is not reused for application database access.
11. **How do you verify GitHub workflow protections?** Inspect current repository settings, required checks and environment controls with authorized access. The presence of YAML and a test command does not establish branch protection.
12. **What does a workflow running on ubuntu-latest imply?** Hosted tooling and image contents can update. Use deliberate version constraints and reproducible dependency installation where it matters.
13. **How do npm install and npm ci differ?** npm ci targets reproducible lockfile installs and expects package metadata consistency. The release notes document npm install for Vercel. Verify actual platform configuration before claiming a locked install strategy.
14. **Why can an external rewrite work for API JSON but not for SignalR?** Hubs require transport negotiation and may need a long-lived or upgraded connection. Validate the actual edge capabilities and fallback behavior instead of inferring it from one GET.
15. **How do process-local limits change with scaling?** Requests can hit different instances and counters. Use trusted forwarding and an appropriate distributed or edge policy if cross-instance consistency is required.
16. **How does the managed database affect App Service readiness?** Network rules, authentication and connection settings can make a deployable process unable to use SQL. Even connectivity does not guarantee the expected procedures and schema are present.
17. **What is the role of observability in rollback?** Compare error, dependency and request metrics for a known revision before reverting or rolling forward. Preserve enough logs to identify the actual cause after mitigating impact.
18. **How would you isolate production secrets from previews?** Assign least-privilege settings per target and avoid giving preview code production credentials. Test with separate synthetic data and verify deployed scopes.
19. **Why does a docs push need no runtime deploy here?** The configured Azure push workflow targets a different branch and restricts relevant source paths. Vercel’s documented production branch is also the deployment ref.
20. **What would a proper end-to-end deploy test record?** Record revision, environment, route/status outcomes and sanitized client/host diagnostics. Include cookie behavior, deep links, realtime transport and dependency checks appropriate to the release.

### LifeLink scenarios

1. **Where is the Azure workflow?** It is .github/workflows/deploy-api.yml on deployment/azure-vercel at the audited ref. The develop application ref does not contain it.
2. **How many jobs and steps are in the API workflow?** One Ubuntu job has six steps: checkout, setup SDK, restore, test, publish and deploy. The steps do not include building the React app.
3. **What starts an automatic API release?** A push to the deployment branch that matches a configured source/workflow path can start the job. A manual dispatch is separately declared.
4. **Which SDK does the job request?** setup-dotnet requests the 10.0.x SDK series. The source global.json selects a specific release with a roll-forward policy, so actual runner setup should be confirmed from a run.
5. **How does LifeLink authenticate the deployment action?** The job passes a GitHub secret reference as the Azure publish profile. The secret’s active value and authorization were not checked.
6. **What database setting does production code expect?** Deployment startup reads LifeLinkDb via ASP.NET Core connection configuration. The develop baseline expects LifeLinkConnection instead.
7. **Does the workflow apply the Azure SQL migration?** No. The deployment ref contains an initial EF baseline and schema artifacts, while the workflow publishes the API package without a migration command.
8. **How is the frontend deployed?** Deployment notes describe a Vercel Git integration with LifeLink.Client root, Vite build and dist output for the deployment branch. Current dashboard settings were not independently verified.
9. **Which routes are rewritten?** /api and /hubs paths proxy to Azure, and the catch-all supports index.html for SPA navigation. Exact destinations and route syntax are in the branch’s vercel.json.
10. **Why do production client URLs use relative paths?** The browser calls the frontend origin and edge rewrites forward to the API. This avoids relying on direct cross-origin frontend API requests in that configuration.
11. **What cookie change exists on the deployment branch?** The credential remains Secure and HttpOnly and the deployment controller uses SameSite=None. The baseline uses Lax. Effective browser behavior still depends on the proxy and session path.
12. **What if the reviewed-donor UI is missing from a release?** The audited deployment ref predates both the reviewed-donor API contract and UI/fixture. Verify branch ancestry and deployed revision before diagnosing the provider.
13. **Does the API test step execute frontend lint?** No. Its command runs the .NET solution tests. Frontend lint and build are distinct client scripts and Vercel build behavior.
14. **Can you claim production WebSockets are verified?** No. The branch has a hub rewrite and client configuration, while negotiation and transport require controlled runtime observation.
15. **What release measurements are established here?** Source confirms trigger, step and rewrite configuration and notes report selected historical checks. Current deployed revision, production availability and run success rate were not reverified.

### Two-minute interview explanation

LifeLink’s API release workflow lives on deployment/azure-vercel. Matching backend pushes or an available manual dispatch run a single Ubuntu job that checks out code, installs .NET, restores, runs Release tests, publishes the API into a directory and deploys it to Azure App Service using a protected publish-profile secret. Azure SQL schema setup is a separate lifecycle. The branch carries an initial migration baseline and the workflow does not apply it.

Vercel builds the React/Vite client separately according to the documented Git integration. Production Axios and SignalR paths are relative to Vercel, whose rewrites forward API and hub traffic to Azure and let deep links load the SPA. I would verify commit and run provenance, live cookie round trips, both health checks and the actual hub transport before asserting a successful full release. The audited deployment ref predates the reviewed-donor feature on develop.

## Glossary

- **CI** — Repeatable integration validation.
- **Workflow** — Triggered GitHub Actions automation definition.
- **Runner** — Compute environment executing a job.
- **Publish profile** — Sensitive App Service deployment credential/configuration.
- **Rewrite** — Routing without a browser navigation to a new visible URL.
- **Artifact** — Deployable output tied to a source revision.
- **Smoke test** — Small behavior check after a release.

## Revision checklist

- [ ] Reconstruct the six Actions steps and their actual triggers.
- [ ] Distinguish API publish from Azure SQL schema deployment.
- [ ] Explain Vercel build/root/output and all three rewrites.
- [ ] Trace the production cookie and hub paths through the proxy.
- [ ] Separate Git evidence, historical notes and verified live behavior.
