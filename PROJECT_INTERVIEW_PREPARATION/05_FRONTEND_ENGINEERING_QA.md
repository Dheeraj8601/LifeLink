# FRONTEND ENGINEERING

<a id="q05-1"></a>

## Q05-1

### Question

How do authentication state and routing interact in React?

### Difficulty

Intermediate

### Concept

Client-side route guards hold navigation state. Server authorization establishes access.

### Detailed Answer

The app resolves the current session using a credentialed request and exposes it through AuthContext. ProtectedRoute checks authentication and allowed roles after the loading state. Server controllers still enforce claim and ownership checks.

### Project Implementation

AppRoutes defines eight concrete screens. Axios emits a session event on certain 401 results.

### Source Code Reference

[LifeLink.Client/src/features/authentication/context/AuthContext.jsx](../LifeLink.Client/src/features/authentication/context/AuthContext.jsx) · [LifeLink.Client/src/routes/ProtectedRoute.jsx](../LifeLink.Client/src/routes/ProtectedRoute.jsx) · [LifeLink.Client/src/routes/AppRoutes.jsx](../LifeLink.Client/src/routes/AppRoutes.jsx) · [LifeLink.Client/src/core/api/apiClient.js](../LifeLink.Client/src/core/api/apiClient.js)

### Why This Approach?

One session source avoids inconsistent role navigation across pages.

### Alternatives

A query cache can coordinate revalidation. Server-rendered route protection shifts initial checks toward the server.

### Real-World Scenario

A saved dashboard URL redirects after a session expires.

### Follow-up Questions

Why exclude a failed login from the global 401 handler?

Invalid credentials should remain a form-level failure.

### Interview-Ready Answer

React uses context and route guards for navigation while the API decides which operations the session can perform.

---

<a id="q05-2"></a>

## Q05-2

### Question

How do live events influence the dashboard UI?

### Difficulty

Advanced

### Concept

Push can invalidate an authoritative snapshot or deliver changes directly.

### Detailed Answer

The notification context fetches persisted inbox entries and listens to SignalR. Some events update revision state, which causes related dashboard data to refetch. This avoids using every event payload as the only copy of business state.

### Project Implementation

NotificationContext and DashboardPage coordinate notification revisions. NotificationService maintains the connection and handlers.

### Source Code Reference

[LifeLink.Client/src/features/notifications/context/NotificationContext.jsx](../LifeLink.Client/src/features/notifications/context/NotificationContext.jsx) · [LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx](../LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx) · [LifeLink.Client/src/core/signalr/notificationService.js](../LifeLink.Client/src/core/signalr/notificationService.js)

### Why This Approach?

Refetching makes the UI converge on server state after related changes.

### Alternatives

A normalized query cache can target invalidations. Applying full event payloads avoids calls but needs ordering and version handling.

### Real-World Scenario

A donor accepts an invitation while the requester views their dashboard.

### Follow-up Questions

What about reconnect gaps?

The persisted inbox can be fetched, and dashboard state should be refreshed or replayed as a separate strategy.

### Interview-Ready Answer

Events let the dashboard react quickly, and REST reads provide the current state.
