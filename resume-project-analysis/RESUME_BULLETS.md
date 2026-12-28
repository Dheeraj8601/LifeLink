# Resume-ready achievements

**Project stack:** C#, ASP.NET Core, EF Core, SQL Server, NetTopologySuite, React, JavaScript, SignalR, Hangfire, xUnit, GitHub Actions, Azure App Service and Vercel.

Use the bullets that match your own work. The commit history supports individual credit under `Dheeraj8601` for many features and the deployment configuration. Confirm your account and role before using first-person achievements. Counts describe code scope and configured automation. Runtime and business impact require their own evidence.

## Five strongest

1. Engineered radius-based donor discovery with EF Core, NetTopologySuite and SQL Server `geography`, applying blood-group compatibility, verification, availability and cooldown filters before returning distance-ranked, paginated results.
2. Implemented two-party donation confirmation in ASP.NET Core and SQL Server, using transactional updates to calculate fulfillment from confirmed units and update donor cooldown on completion.
3. Built two donor participation workflows with C# and React, using transactional donor locks and active-commitment checks across open-request responses and targeted invitation acceptance.
4. Implemented a SQL-backed Hangfire notification workflow with SignalR and React, combining asynchronous donor fan-out, recurring expiration and a persisted user inbox.
5. Configured a six-step GitHub Actions pipeline to test, publish and deploy an ASP.NET Core API to Azure App Service, and wired three Vercel rewrites for same-origin API requests, SignalR and SPA deep links.

## Ten additional technical achievements

1. Developed a four-layer ASP.NET Core application with dependency-injected repositories and domain state rules, exposing 46 controller actions across 12 controllers on the develop branch.
2. Built React experiences for three roles across eight routed screens, using React Router, shared Axios handling and Context-based authentication and notification state.
3. Designed an EF Core persistence model with nine application entities, 13 explicit relationships and six explicit unique index mappings for identity and workflow integrity.
4. Delivered a paginated admin review queue with status filtering, a four-field projection and an 11-case HTTP test fixture covering access control, filtering, validation and empty results.
5. Built an xUnit suite with 151 declared cases across 11 classes, covering Haversine calculations, request transitions, donor matching, response rules, password hashing, mappings and HTTP behavior.
6. Implemented JWT-based sessions and three role policies in ASP.NET Core, with secure HttpOnly cookies, resource ownership checks and endpoint-specific throttling for authentication and registration.
7. Built a MailKit-backed recovery workflow with expiring hashed reset tokens, generic recovery responses and a database update that clears the token after password reset.
8. Implemented request expiry, reminders, reopen and cancellation rules in C#, using a recurring Hangfire job and persistence checks to keep time-based transitions consistent.
9. Integrated two Ollama-assisted workflows, converting requester text to a reviewable form draft and providing authenticated donors with scoped workflow information.
10. Added separate API liveness and SQL readiness probes and versioned in-process donor caching, supporting health diagnosis and reuse of eligible donor data.

The strongest bullets map to [geospatial and workflow code](DEVELOPMENT_ANALYSIS.md), [test evidence](TESTING_AND_QUALITY.md) and [release configuration](DEVOPS_AND_DEPLOYMENT.md). Use verified test results from the quality report when including pass rates. Use **Configured** for the DevOps bullet until you can substantiate your personal deployment work. With that evidence, an appropriate Format E opening is **Deployed LifeLink to Azure App Service and Vercel using a six-step GitHub Actions API pipeline and three frontend routing rules**.

## Three resume project descriptions

- **Full-stack focus:** LifeLink is a React and ASP.NET Core web application that lets requesters find nearby donors, coordinates participation, and tracks confirmed donations. It combines SQL Server spatial queries, role-based APIs and live notifications.
- **Backend focus:** LifeLink is a four-layer C# application that models blood requests, donor responses, invitations and donations as separate workflows. It uses EF Core, SQL Server transactions, Hangfire and SignalR.
- **Delivery focus:** LifeLink is a React/Vite and .NET 10 application prepared for Vercel, Azure App Service and Azure SQL. The deployment branch includes test-before-deploy GitHub Actions automation, same-origin rewrites and an EF schema baseline.

## LinkedIn summary

Built LifeLink, a full-stack portfolio project for coordinating blood requests and donor participation. The application combines SQL Server geospatial discovery, role-based React dashboards, two-party donation confirmation, and persistent real-time notifications. The deployment branch includes Azure App Service automation and a Vercel same-origin proxy for authenticated API and SignalR traffic.

See [Interview Preparation](INTERVIEW_PREPARATION.md) for a spoken explanation and follow-up questions.
