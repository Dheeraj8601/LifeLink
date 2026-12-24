# DEVOPS AND CICD

<a id="q16-1"></a>

## Q16-1

### Question

What does the deployment workflow actually automate?

### Difficulty

Intermediate

### Concept

A pipeline turns a source revision into tested, packaged release output.

### Detailed Answer

On the deployment branch one GitHub Actions job checks out the repo, sets up .NET 10, restores, runs Release tests, publishes the API and deploys to Azure App Service. Its path trigger and workflow dispatch are defined in YAML. Live success is separate run evidence.

### Project Implementation

Inspect deployment/azure-vercel:.github/workflows/deploy-api.yml. The tracked audit describes the six steps.

### Source Code Reference

[archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md) · [LifeLink.slnx](../LifeLink.slnx) · [global.json](../global.json)

### Why This Approach?

Testing before publish reduces avoidable release failures and makes the sequence repeatable.

### Alternatives

Artifact promotion through separate build and deploy jobs improves provenance and environment gating.

### Real-World Scenario

A backend change triggers the workflow, but a frontend change is handled through Vercel configuration.

### Follow-up Questions

Does CI apply migrations?

The YAML does not contain a schema migration step.

### Interview-Ready Answer

The branch configures six API release steps. I would use GitHub Actions run records to verify deployments.

---

<a id="q16-2"></a>

## Q16-2

### Question

What gate would most improve release confidence?

### Difficulty

Advanced

### Concept

A useful release gate targets the risks of the branch being promoted.

### Detailed Answer

Enforce build, tests and lint as separate checks. Capture results against the exact SHA. Add a scoped readiness and login smoke in an authorized staging environment and establish rollback. Keep production SQL migration review separate.

### Project Implementation

The current Azure workflow gates publish on backend tests. The client manifest exposes lint/build, and the local audit reported lint errors.

### Source Code Reference

[archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md) · [LifeLink.Client/package.json](../LifeLink.Client/package.json) · [archive/TESTING_AND_QUALITY.md](archive/TESTING_AND_QUALITY.md) · [LifeLink.Api/Health/HealthCheckEndpointExtensions.cs](../LifeLink.Api/Health/HealthCheckEndpointExtensions.cs)

### Why This Approach?

Independent gates make a lint issue visible even when Vite can still bundle successfully.

### Alternatives

A single deploy job is simple. A promoted artifact and approvals provide stronger release control.

### Real-World Scenario

A login regression builds successfully but appears only behind the production proxy.

### Follow-up Questions

Which checks already exist?

The deployment YAML runs backend tests before publish. Additional gates are proposals.

### Interview-Ready Answer

I’d add frontend and branch-parity gates plus a staging smoke for authenticated browser traffic.
