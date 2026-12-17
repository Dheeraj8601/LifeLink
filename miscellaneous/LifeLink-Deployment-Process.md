# LifeLink Deployment Process

## 1. Architecture

LifeLink uses a split deployment:

  Component        Technology                Hosting
  ---------------- ------------------------- ---------------------------
  Frontend         React + Vite              Vercel
  Backend          ASP.NET Core 10 Web API   Azure App Service (Linux)
  Database         SQL Server                Azure SQL Database
  Source control   Git                       GitHub
  Backend CI/CD    GitHub Actions            Azure App Service
  Frontend CI/CD   Vercel Git integration    Vercel

### Request flow

The browser loads the React application from Vercel. The frontend sends
API and SignalR requests to relative paths on the same Vercel origin.
Vercel rewrites those paths to the Azure API.

``` text
Browser
  |
  v
Vercel - React/Vite
  |  /api/* and /hubs/*
  |  Vercel rewrites
  v
Azure App Service - ASP.NET Core 10 API
  |
  v
Azure SQL Database
```

This same-origin proxy was introduced to avoid browser
third-party-cookie restrictions affecting authentication.

## 2. Resources used

  -----------------------------------------------------------------------------------------------------------------------
  Resource                            Value
  ----------------------------------- -----------------------------------------------------------------------------------
  GitHub repository                   `https://github.com/Dheeraj8601/LifeLink.git`

  Deployment branch                   `deployment/azure-vercel`

  Feature branch                      `feature/vercel-same-origin-proxy`

  Azure resource group                `LifeLink-RG`

  Azure App Service                   `lifelink-api-dheeraj`

  Azure SQL server                    `lifelink-sql-001`

  Azure SQL database                  `LifeLinkDb`

  Vercel project                      `life-link`

  Frontend URL                        `https://life-link-sepia-tau.vercel.app/`

  API host                            `https://lifelink-api-dheeraj-feg5dvbvb9b9ahhm.centralindia-01.azurewebsites.net`
  -----------------------------------------------------------------------------------------------------------------------

Never commit credentials, publish profiles, JWT keys, email app
passwords, or connection strings containing passwords.

## 3. Git deployment branch

A dedicated branch was used for deployment:

``` powershell
git switch -c deployment/azure-vercel
git push -u origin deployment/azure-vercel
```

The branch was made the GitHub default branch and connected to the
deployment workflows.

## 4. Azure SQL Database

An Azure resource group was created:

-   Resource group: `LifeLink-RG`
-   Region: Central India

Azure SQL resources:

-   Server: `lifelink-sql-001`
-   Server FQDN: `lifelink-sql-001.database.windows.net`
-   Database: `LifeLinkDb`

### Database schema preparation

The existing application schema was imported/created in Azure SQL and
reviewed against the EF Core model. The application tables were:

-   `AIInteractionLogs`
-   `BloodRequests`
-   `Cities`
-   `Donations`
-   `DonorInvitations`
-   `DonorProfiles`
-   `Notifications`
-   `RequestResponses`
-   `Users`

Hangfire tables and stored procedures were also present. The review
covered columns, SQL types, nullability, foreign keys, indexes, and
constraints. Missing indexes found during the review were added.

The database was not empty, so the initial EF migration was not blindly
applied. After reviewing the existing schema and aligning it with the
model, the initial migration was recorded in `__EFMigrationsHistory`:

-   Migration ID: `20261215121019_InitialCreate`
-   EF Core product version: `10.0.4`

**Important:** Never run `dotnet ef database update` against an existing
production database until you have confirmed what the migration will do
and verified the schema. Take and verify a backup before schema changes.

A dedicated database user, `lifelink_app`, was created for the
application and granted the required permissions. Use a least-privilege
account and rotate its password if it has been exposed.

## 5. Azure App Service

An Azure App Service was created with:

-   Name: `lifelink-api-dheeraj`
-   OS: Linux
-   Runtime: .NET 10
-   Region: Central India
-   Plan used: Free F1

The API host was:

`https://lifelink-api-dheeraj-feg5dvbvb9b9ahhm.centralindia-01.azurewebsites.net`

### App Service application settings

In the Azure portal, open the App Service and configure its environment
variables/application settings. The following configuration keys were
used:

``` text
JwtSettings__SecretKey
JwtSettings__Issuer
JwtSettings__Audience
JwtSettings__ExpirationMinutes

EmailSettings__Host
EmailSettings__Port
EmailSettings__Username
EmailSettings__Password
EmailSettings__FromName
EmailSettings__FromEmail
EmailSettings__UseStartTls

DonorCooldown__CooldownDays

BloodRequestExpiration__ExpirationHours
BloodRequestExpiration__ReminderHoursBeforeExpiration
BloodRequestExpiration__ProcessingIntervalMinutes

PasswordReset__TokenLifetimeMinutes
PasswordReset__FrontendBaseUrl

Cors__AllowedOrigins__0
ASPNETCORE_FORWARDEDHEADERS_ENABLED
```

Configured non-secret values included:

``` text
JwtSettings__Issuer=LifeLink
JwtSettings__Audience=LifeLink
JwtSettings__ExpirationMinutes=15

EmailSettings__Host=smtp.gmail.com
EmailSettings__Port=587
EmailSettings__FromName=LifeLink
EmailSettings__UseStartTls=true

DonorCooldown__CooldownDays=90

BloodRequestExpiration__ExpirationHours=48
BloodRequestExpiration__ReminderHoursBeforeExpiration=6
BloodRequestExpiration__ProcessingIntervalMinutes=5

PasswordReset__TokenLifetimeMinutes=15
PasswordReset__FrontendBaseUrl=https://life-link-sepia-tau.vercel.app

Cors__AllowedOrigins__0=https://life-link-sepia-tau.vercel.app
ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
```

Supply the actual email address, passwords, JWT secret, and other
environment-specific values privately in Azure. Do not put them in this
file or source control.

### Database connection

Configure the connection string using the configuration name expected by
the application (the deployment used `LifeLinkDb`). It should point to:

-   Server: `lifelink-sql-001.database.windows.net`
-   Database: `LifeLinkDb`
-   User: dedicated application database user
-   Password: securely stored
-   Encryption: enabled

Do not include the real connection string in GitHub or documentation.

### Verify the API

After deployment:

1.  Confirm the App Service is Running.
2.  Check Log stream for startup errors.
3.  Confirm EF Core connects to Azure SQL.
4.  Call a known endpoint:

``` powershell
curl.exe -i "https://<your-app-service-host>/api/cities"
```

The deployed `/api/cities` endpoint returned HTTP 200 with the seeded
cities. Swagger was enabled only in Development, so a Production
`/swagger` 404 was expected.

## 6. GitHub Actions backend CI/CD

The workflow file was:

``` text
.github/workflows/deploy-api.yml
```

It was configured to run on pushes to `deployment/azure-vercel` when
relevant backend/solution paths changed. Its steps:

1.  Check out the repository.
2.  Set up .NET 10.
3.  Restore dependencies.
4.  Run tests.
5.  Publish `LifeLink.Api`.
6.  Deploy the published output to Azure using
    `azure/webapps-deploy@v3`.

Deployment details:

-   App Service: `lifelink-api-dheeraj`
-   GitHub Actions secret: `AZURE_WEBAPP_PUBLISH_PROFILE`

### Configure the publish profile secret

1.  Download the publish profile from the Azure App Service deployment
    settings.
2.  Add its content as a GitHub repository secret named
    `AZURE_WEBAPP_PUBLISH_PROFILE`.
3.  Reference the secret from the workflow.
4.  Never commit or share the publish profile.
5.  If exposed, reset it in Azure and replace the GitHub secret.

Check the GitHub Actions tab after a push to confirm the workflow
succeeds.

## 7. Vercel frontend deployment

The GitHub repository was imported into Vercel with these project
settings:

  Setting             Value
  ------------------- ---------------------------
  Project name        `life-link`
  Root directory      `LifeLink.Client`
  Framework           Vite
  Install command     `npm install`
  Build command       `npm run build`
  Output directory    `dist`
  Production branch   `deployment/azure-vercel`

Frontend URL:

`https://life-link-sepia-tau.vercel.app/`

Vercel automatically builds and deploys commits pushed to its configured
production branch.

## 8. Same-origin proxy for API and SignalR

### Why it was needed

Originally, the frontend called the Azure API directly from the Vercel
website. Login returned HTTP 200 and the browser stored the
authentication cookie, but protected requests from another
device/browser returned HTTP 401 because the browser did not send the
cross-site cookie under its third-party-cookie restrictions.

Temporarily allowing third-party cookies made the protected request
succeed, confirming the cookie restriction was the cause.

### Vercel rewrite configuration

The final `LifeLink.Client/vercel.json` was:

``` json
{
  "rewrites": [
    {
      "source": "/api/:path*",
      "destination": "https://lifelink-api-dheeraj-feg5dvbvb9b9ahhm.centralindia-01.azurewebsites.net/api/:path*"
    },
    {
      "source": "/hubs/:path*",
      "destination": "https://lifelink-api-dheeraj-feg5dvbvb9b9ahhm.centralindia-01.azurewebsites.net/hubs/:path*"
    },
    {
      "source": "/(.*)",
      "destination": "/index.html"
    }
  ]
}
```

The first rewrite forwards API requests to Azure. The second forwards
SignalR hub requests. The final catch-all rewrite serves the React
application and preserves client-side routes such as `/reset-password`.

### Update `apiClient.js`

File:

`LifeLink.Client/src/core/api/apiClient.js`

The base URL was changed to:

``` javascript
const apiBaseUrl =
    import.meta.env.DEV
        ? 'https://localhost:7269/api'
        : '/api'
```

The Axios instance retains credential support:

``` javascript
const apiClient = axios.create({
    baseURL: apiBaseUrl,
    withCredentials: true,
    headers: { 'Content-Type': 'application/json' },
})
```

Keep the existing response interceptor and other API-client behavior.

### Update `notificationService.js`

File:

`LifeLink.Client/src/core/signalr/notificationService.js`

The hub URL was changed to:

``` javascript
const HUB_URL =
    import.meta.env.DEV
        ? 'https://localhost:7269/hubs/notifications'
        : '/hubs/notifications'
```

The SignalR connection retains:

``` javascript
.withUrl(HUB_URL, { withCredentials: true })
```

### How the proxy helps

The browser now addresses the Vercel origin for `/api/...` and
`/hubs/...`. Vercel forwards those requests to Azure. This avoids the
browser directly making cross-origin requests to the Azure hostname,
which was causing the third-party-cookie issue.

Verify the behavior after deployment in the browser. In particular, test
authentication cookies and SignalR rather than assuming that a
successful frontend build proves the proxy works.

## 9. Build and deployment verification

Before pushing the proxy changes, both local builds succeeded:

``` powershell
dotnet build LifeLink.slnx
```

``` powershell
cd LifeLink.Client
npm run build
```

### API and CORS tests

The API endpoint was tested:

``` powershell
curl.exe -i "https://<your-app-service-host>/api/cities"
```

A CORS preflight was also checked for the Vercel origin:

``` powershell
curl.exe -i -X OPTIONS "https://<your-app-service-host>/api/cities" `
  -H "Origin: https://life-link-sepia-tau.vercel.app" `
  -H "Access-Control-Request-Method: GET" `
  -H "Access-Control-Request-Headers: content-type"
```

It returned HTTP 204 with the expected allowed-origin and credentials
headers.

### Browser verification checklist

After Vercel deploys, verify:

-   Home page loads.
-   Registration and login work.
-   Protected pages load after login.
-   Refreshing a protected page preserves authentication.
-   Logout works.
-   Password-reset route loads directly.
-   Blood request and donor workflows work.
-   Notifications load.
-   SignalR connects and receives updates.
-   The application works in another browser/device with third-party
    cookies blocked.

In Developer Tools → Network, check that frontend requests use the
Vercel host with `/api/...` and `/hubs/...` paths.

## 10. Feature branch, commit, merge, and push

The proxy change was committed on a separate feature branch and merged
into the deployment branch.

### Create feature branch

``` powershell
git switch deployment/azure-vercel
git switch -c feature/vercel-same-origin-proxy
```

### Stage only the three changed files

``` powershell
git add LifeLink.Client/src/core/api/apiClient.js `
        LifeLink.Client/src/core/signalr/notificationService.js `
        LifeLink.Client/vercel.json
```

Review before committing:

``` powershell
git diff --cached
git status
```

The unrelated `miscellaneous/InitialCreate-review.sql` file was
intentionally left untracked and excluded.

### Commit

``` powershell
git commit -m "feat: add Vercel same-origin API proxy"
```

Feature commit:

``` text
d327f5f feat: add Vercel same-origin API proxy
```

### Merge into deployment branch

``` powershell
git switch deployment/azure-vercel
git merge --no-ff feature/vercel-same-origin-proxy -m "merge: add Vercel same-origin API proxy"
```

Merge commit:

``` text
73f6d45 merge: add Vercel same-origin API proxy
```

### Push

``` powershell
git push origin deployment/azure-vercel
```

The push triggers the configured deployment pipelines according to their
branch and path filters. Confirm the GitHub Actions run and Vercel
deployment status.

## 11. Operational considerations

-   The App Service used the Free F1 plan. It has resource limitations
    and can unload when idle.
-   Ollama was used locally during development. An Azure-hosted API
    cannot access a developer machine's `localhost:11434`. AI
    functionality relying on local Ollama needs a separately hosted,
    reachable service or an appropriate fallback.
-   Swagger was restricted to Development.
-   Keep backups and test restoration periodically.
-   Monitor Azure App Service logs, GitHub Actions, Vercel deployment
    logs, and Azure SQL.
-   Review authentication, authorization, rate limiting, email delivery,
    password reset, and background jobs after deployment.
-   Store secrets in Azure/GitHub/Vercel secret settings, not in source
    control.
-   Rotate any credential that has been exposed in a backup, log,
    screenshot, repository, or chat.

## 12. Deployment completion checklist

-   [x] GitHub deployment branch configured.
-   [x] Azure resource group and App Service created.
-   [x] Azure SQL database provisioned and schema reviewed.
-   [x] EF Core initial migration baseline recorded after schema review.
-   [x] Dedicated application database user configured.
-   [x] App Service settings and database connection configured.
-   [x] GitHub Actions backend deployment workflow configured.
-   [x] Vercel frontend project configured.
-   [x] SPA rewrite retained for React routes.
-   [x] Same-origin API and SignalR proxy configured.
-   [x] .NET solution build passed.
-   [x] Frontend production build passed.
-   [x] API endpoint and CORS preflight tested.
-   [x] Proxy change committed on a feature branch and merged into the
    deployment branch.
-   [x] User verified the deployed application works with third-party
    cookies blocked.

**Deployment status:** The user verified that the deployed application
continued working with third-party cookies blocked after the same-origin
proxy changes. Continue monitoring and validate all critical business
workflows in production.
