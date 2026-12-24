# LOGGING AND MONITORING

<a id="q19-1"></a>

## Q19-1

### Question

What can the liveness and readiness routes actually tell you?

### Difficulty

Intermediate

### Concept

A liveness check reports process health. A readiness check includes dependencies needed to serve traffic.

### Detailed Answer

The live route selects a self check. Readiness includes SQL connectivity. Both can return data while the host is running. Registering Hangfire recurring jobs before serving can make SQL an early startup dependency.

### Project Implementation

HealthCheckEndpointExtensions maps the routes and SqlServerHealthCheck calls CanConnectAsync.

### Source Code Reference

[LifeLink.Api/Health/HealthCheckEndpointExtensions.cs](../LifeLink.Api/Health/HealthCheckEndpointExtensions.cs) · [LifeLink.Api/Health/SqlServerHealthCheck.cs](../LifeLink.Api/Health/SqlServerHealthCheck.cs) · [LifeLink.Api/Program.cs](../LifeLink.Api/Program.cs)

### Why This Approach?

Different probes help distinguish an unavailable dependency from a dead process.

### Alternatives

A deeper synthetic probe can check a query or business flow at greater cost and without running on every liveness interval.

### Real-World Scenario

Readiness becomes degraded during a SQL outage.

### Follow-up Questions

Does connectivity prove stored procedures exist?

A connection probe does not validate all schema or account permissions.

### Interview-Ready Answer

I use liveness to see whether the process responds and readiness to verify the SQL dependency is reachable.

---

<a id="q19-2"></a>

## Q19-2

### Question

What operational logging is present and what evidence is missing?

### Difficulty

Advanced

### Concept

Operational visibility combines event logs, metrics, traces and externally retained history.

### Detailed Answer

ILogger events exist around selected services and jobs. Hangfire exposes a protected dashboard and the guide describes Azure Log Stream. The repository does not establish App Insights instrumentation, centralized traces, alerting or uptime history.

### Project Implementation

BloodRequestService, jobs and the Hangfire dashboard filter show source evidence. Deployment evidence is archived.

### Source Code Reference

[LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L143) · [LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs) · [LifeLink.Api/Authorization/HangfireDashboardAuthorizationFilter.cs](../LifeLink.Api/Authorization/HangfireDashboardAuthorizationFilter.cs) · [archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md)

### Why This Approach?

Structured failures aid local diagnosis while metrics and traces link symptoms across requests and jobs.

### Alternatives

Add correlation propagation, OpenTelemetry and appropriate retention after deciding what identifiers are safe.

### Real-World Scenario

An invitation appears in SQL and the donor reports no live alert.

### Follow-up Questions

What identifiers should be logged?

Correlate an opaque workflow ID and event type. Avoid tokens and unnecessary personal data.

### Interview-Ready Answer

I can show application logging and job visibility. SLOs and centralized monitoring still need evidence.
