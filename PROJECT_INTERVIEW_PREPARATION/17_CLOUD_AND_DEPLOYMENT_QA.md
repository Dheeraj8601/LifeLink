# CLOUD AND DEPLOYMENT

<a id="q17-1"></a>

## Q17-1

### Question

How is the application wired for Azure and Vercel?

### Difficulty

Intermediate

### Concept

A split deployment can present one browser origin while operating separate services.

### Detailed Answer

Vercel serves static React assets and rewrites API and hub paths to Azure App Service. Azure SQL backs persistence and Hangfire. Production client URLs on the deployment ref are relative, and direct SPA navigation uses the catch-all rewrite.

### Project Implementation

Inspect deployment/azure-vercel:LifeLink.Client/vercel.json and App Service workflow settings. Current develop uses local URLs.

### Source Code Reference

[archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md) · [LifeLink.Client/src/core/api/apiClient.js](../LifeLink.Client/src/core/api/apiClient.js) · [LifeLink.Client/src/core/signalr/notificationService.js](../LifeLink.Client/src/core/signalr/notificationService.js) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs)

### Why This Approach?

Relative calls keep the browser on the frontend origin and simplify cookie behavior across providers.

### Alternatives

A single App Service could host static assets and the API. An edge gateway could also route independent services.

### Real-World Scenario

A user opens a dashboard link directly from a browser bookmark.

### Follow-up Questions

How would you verify SignalR?

Check negotiation and active transport in browser diagnostics in an authorized environment.

### Interview-Ready Answer

The documented topology is Vercel in front of an Azure API and Azure SQL, with relative browser URLs.

---

<a id="q17-2"></a>

## Q17-2

### Question

Why is setting up Azure SQL separate from deploying the API artifact?

### Difficulty

Advanced

### Concept

Executable release and database schema evolution have different rollback and ownership constraints.

### Detailed Answer

The deployment ref has an EF baseline and SQL schema assets. The guide describes reviewing an existing database before recording the initial migration. The API workflow deploys published binaries and has no automatic migration execution.

### Project Implementation

Inspect deployment/azure-vercel:LifeLink.Infrastructure/Data/Migrations and its deployment guide. Develop uses the scaffolded model.

### Source Code Reference

[archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md) · [LifeLink.Infrastructure/Data/LifeLinkDbContext.cs](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs) · [LifeLink.Infrastructure/Repositories/AdminRepository.cs](../LifeLink.Infrastructure/Repositories/AdminRepository.cs)

### Why This Approach?

Schema updates on an existing database need comparison, recovery and migration ownership.

### Alternatives

A gated migration job can automate repeatable reviewed migrations. A dedicated DBA process gives additional oversight.

### Real-World Scenario

A deployment receives 500s from an admin stored procedure absent from the new environment.

### Follow-up Questions

Does registering an EF model create tables?

Context registration alone does not apply migrations.

### Interview-Ready Answer

The API artifact and schema have to be aligned, and the deployment workflow handles the API artifact.
