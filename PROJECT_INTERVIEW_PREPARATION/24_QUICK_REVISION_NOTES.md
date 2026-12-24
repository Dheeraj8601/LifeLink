# Quick revision notes

## Two-minute pitch

LifeLink is a React and ASP.NET Core platform for coordinating blood requests. Requesters post demand and search for eligible nearby donors, donors manage availability and respond to requests or invitations, and Admins perform verification. EF Core uses SQL Server geography for radius filtering and sorted paging. The application separates acceptance from donation fulfillment, and requester confirmation updates progress and cooldown in a transaction. Hangfire processes donor outreach and expiry. SignalR publishes live updates backed by a persisted inbox. The deployment ref uses an Azure API and SQL database behind a Vercel SPA and same-origin rewrites.

## Memory cues

| Topic | What to say aloud |
|---|---|
| Architecture | Four backend layers, one API host. Contracts at the application boundary, providers registered in startup. |
| Request flow | Requester-only create. Owner checks for management. Expiration job plus action-time lifecycle guards. |
| Eligibility | Compatible blood group, verified and available donor, cooldown, coordinates and radius. SQL-side sort and page. |
| Concurrency | Shared donor lock on two participation paths, request-level locking where used, unique request/donor pairs. |
| Completion | Response acceptance is intent. Donation confirmation is the counted event. Dispute and cooldown have separate state effects. |
| Auth | Password hasher, JWT in Secure HttpOnly cookie, three roles, resource ownership and a hashed one-time reset credential. |
| Delivery | Request write, enqueue, recipient eligibility, inbox persistence, SignalR event, client refetch. Point out commit boundaries. |
| AI | Rule FAQ, Ollama draft, bounded donor assistant. Six allowed tools, five decision iterations, trusted donor identity. |
| Testing | 151 declared cases on develop, one HTTP route in SQLite with test auth. Prior execution failed to reach case execution. Vite passed, ESLint reported 14 errors. |
| Deployment | Different ref. Six API pipeline steps, Vercel API/hub/SPA rewrites, schema baseline with separate deployment responsibility. |
| Reliability | Readiness checks SQL, liveness is self. Claims for actual delivery, capacity and uptime need evidence. |

## Before the interview

Open [source references](25_PROJECT_CODE_REFERENCE.md) and choose three paths you can trace without the screen. Practice explaining one design choice and one rejected alternative for each. Pick one role-specific workflow, one concurrency failure and one deployment failure from [mock interviews](23_MOCK_INTERVIEWS.md). Use your confirmed Git commits for first-person ownership claims.
