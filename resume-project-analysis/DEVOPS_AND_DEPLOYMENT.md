# DevOps, deployment and contribution history

## Source and environment boundaries

| Environment | Evidence |
|---|---|
| Local development | `develop` at `09c5fd5` uses local HTTPS URLs, launch profiles, a localhost Vite certificate and SQL Server configuration. Swagger is Development-only. |
| Staging | No separately named staging setup, test environment definition or verified environment observed. Vercel preview availability is **NOT MEASURED**. |
| Documented production configuration | `deployment/azure-vercel` at `68fbf55` contains Vercel and Azure configuration, an EF baseline migration and deployment notes. The notes describe a Vercel frontend, Azure App Service on Linux and Azure SQL. Physical resources and current health were not independently observed. |

There is a material branch difference. `develop` has the reviewed-donor endpoint, dashboard component and integration fixture. The deployment ref lacks them. `develop` also lacks the tracked deployment workflow and Vercel rewrites. Local refs point to both branch tips. The public GitHub repository and Actions pages were inaccessible from this audit. Branch protection, current default branch, Actions runs and cloud state remain unverified. The branch guide records that the deployment branch was selected as the default/production branch at the time. [Repository](https://github.com/Dheeraj8601/LifeLink), [Actions](https://github.com/Dheeraj8601/LifeLink/actions)

## Development to deployment

1. **Local setup.** Use the pinned .NET SDK, Node/npm, SQL Server and approved local configuration. The API uses `LifeLink.Api/Properties/launchSettings.json` and the client Vite settings point to HTTPS on localhost. Configure environment-specific SQL connection and JWT values, plus SMTP and Ollama if those workflows are needed. Develop uses `ConnectionStrings__LifeLinkConnection`. The deployment branch uses `ConnectionStrings__LifeLinkDb` through the ASP.NET Core configuration provider.
2. **Version control.** Feature, bugfix and milestone branches feed feature PR merges into `develop`. The deployment branch contains separate release and proxy changes. Four milestone refs record the pre-AI baseline and three later chatbot/assistant stages. Git history is a record of committed changes and merges. Release frequency cannot be inferred from commit frequency.
3. **Database setup.** The deployment ref carries SQL schema and stored-procedure artifacts and EF migration `20261215121019_InitialCreate` with its snapshot and designer. The guide describes comparing an existing Azure SQL schema, adding missing indexes, and marking the baseline migration in migration history. Administrative stored procedures and Hangfire storage need independent readiness checks. The CI workflow has no database migration step.
4. **API pipeline.** One GitHub Actions workflow, `.github/workflows/deploy-api.yml`, triggers on relevant path changes pushed to `deployment/azure-vercel` or on manual dispatch. A single Ubuntu job uses six steps: checkout, setup .NET 10, restore, run Release tests, publish API, deploy published output with `azure/webapps-deploy@v3`. It uses a publish-profile secret reference and declares contents-read permission. The test step is before publish/deploy. There is no scripted smoke check, rollback, frontend build, coverage gate or migration in that workflow.
5. **Frontend pipeline.** The deployment notes specify Vercel Git integration, root `LifeLink.Client`, Vite, npm build, `dist`, and the deployment branch. Production browser requests use relative API and hub routes. Three rewrites route `/api/*` and `/hubs/*` to the Azure API and deep links to `index.html`. The Git configuration establishes the rewrites, while settings in Vercel require dashboard evidence.
6. **Runtime settings.** ASP.NET Core config covers SQL, JWT issuer/audience/signing/expiry, SMTP, password-reset links, donor cooldown, expiration pacing, allowed CORS origins on the deployment ref, forwarded headers and Ollama. The guide identifies Central India and a Free F1 Linux App Service plan, with managed provider HTTPS endpoints. These are documented provisioning details. Custom DNS, certificate lifecycle, TLS enforcement at the edge, SignalR transport behavior and provider policies are **NOT MEASURED**.
7. **Verification and monitoring.** The guide records an HTTP 200 for the city catalog and describes checking Azure Log Stream and browser auth/SignalR behavior. These are author-reported observations. API source provides readiness, liveness, ILogger logging and a role-protected Hangfire dashboard. Application Insights instrumentation, alerting, dashboards, uptime history, deployment counts and run durations are unverified.

Branch-only evidence can be reviewed with `git show deployment/azure-vercel:.github/workflows/deploy-api.yml`, `git show deployment/azure-vercel:LifeLink.Client/vercel.json`, and `git show deployment/azure-vercel:miscellaneous/LifeLink-Deployment-Process.md`.

## History and individual contribution

| Evidence | Defensible attribution |
|---|---|
| `git rev-list --count HEAD` / `git rev-list --count --all` | 42 commits on develop ancestry and 57 unique commits across local refs. Respectively 20 and 22 are merges. |
| `git shortlog -sn HEAD` / `git shortlog -sn --all` | Develop: 22 `Dheeraj8601` and 20 `Dheeraj s`. All refs: 31 and 26 respectively. Commit author fields establish attribution to those Git identities. |
| Origin path and numbered PR merge messages | The remote namespace and author/branch labels identify `Dheeraj8601` as the account associated with the repository. Whether both author labels belong to the same individual, whether that person is the current user, and whether all work was solo require confirmation. |
| `144470e`, `093dde8`, `0f84d3f`, `26d7048` | Initial setup and early feature phases. Early generic commit messages require inspecting file diffs for individual claims. |
| `045cddb`, `c02b3f5`, `5bc9ede`, `b566eb2`, `bf5198a` | `Dheeraj8601` credits for statistics, targeted invitations, dual confirmation, cooldown and expiration/reopen. |
| `282aadf`, `78c33c9`, `15cf744` | Password recovery, rate limiting, caching and probe changes. |
| `7ab48f8`, `6beeac7`, `c24ce45` | Rule-based chatbot, Ollama request drafting and donor AI assistant. |
| `e79bae2`, `66f1c1f`, `d327f5f`, `bf286f1` | Bug-fix branch, Vercel SPA routing fix, same-origin proxy and reviewed-donor feature. |
| `d1c722c`, `bcd868f`, `90dafc3`, `0111c6c` | Azure/Vercel preparation, automated API deployment and deployment documentation by `Dheeraj8601`. Claim pipeline/configuration authorship if that is your account. Claim cloud operation based on verified logs or personal records. |

Counts, operating limits and confidence levels are consolidated in [Metrics and Evidence](METRICS_AND_EVIDENCE.md).
