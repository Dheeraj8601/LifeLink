# Understanding React — How the LifeLink Client Renders, Fetches and Updates

**Reading path.** Start with React’s render model, then trace route entry, form submission, Admin paging and notification-driven refreshes. The primary source is LifeLink’s `develop` baseline at `09c5fd5`. Relative production URLs belong to the deployment ref called out below.

## 1. Why use React for this client?

React lets the UI describe what should appear for current inputs instead of imperatively rebuilding the DOM after every user action. A donor dashboard has independent loading, empty, error and ready states. It also displays UI based on the account’s role and refreshes data when events arrive. Components make those changes local and reusable.

| Term | Meaning in practice |
| --- | --- |
| Component | A unit that describes UI from its current inputs |
| JSX | Syntax for element descriptions in JavaScript |
| Props | Inputs owned by the component’s caller |
| State | Data React remembers for a component instance |
| Context | A way to provide a value across a subtree |
| Effect | Synchronization with something outside rendering, such as an event stream or request |
| Key | Identity for items relative to siblings in a rendered list |
| Hook | A React API that couples component behavior to rendering or lifecycle |

JSX is transformed by the tooling. A component function runs to compute the next tree. React **commits** necessary DOM changes afterward, and a browser paints the result. A re-render is a calculation that may yield no DOM changes. State belongs to each component’s position and identity. A different key can intentionally recreate a component’s state. [Render and commit](https://react.dev/learn/render-and-commit), [state as a snapshot](https://react.dev/learn/state-as-a-snapshot)

## 2. Props, state and forms

Props flow from a parent. A child can notify its parent through an event callback. `useState` retains data between renders and queues an update that affects the next render. Each handler closes over the values from its render. If the next state depends on the previous queued value, use a functional update. Replace arrays and objects instead of changing them in place.

```jsx
function CityField({ cities, cityId, onCityChange }) {
    return (
        <label>
            City
            <select value={cityId} onChange={event => onCityChange(event.target.value)}>
                <option value="">Choose a city</option>
                {cities.map(city => (
                    <option key={city.id} value={city.id}>{city.name}</option>
                ))}
            </select>
        </label>
    );
}
```

The value is controlled by state owned by the parent, and `onChange` passes back the raw select value. Browser fields often return strings even when an API expects an integer. Convert at the boundary and validate again on the server. Use an HTML label and a stable data-derived key where the response contract provides one.

## 3. Effects, events, cancellation and stale state

Rendering should be pure. Start an interactive mutation from an event handler. Use an effect when a component must synchronize mounted state or reactive inputs with an external system. Dependencies tell React what the synchronization uses. Cleanup runs before an updated effect is set up and when the component unmounts. StrictMode deliberately exercises setup/cleanup again in development to reveal unsafe effects.

A frequent bug is responses arriving in the opposite order of requests. Cancel obsolete fetches where possible and ignore their results after cleanup. Cancellation is a client boundary. The API can already have acted, so a cancelled browser mutation needs a separate server-side idempotency policy. For derived UI data, compute values from current state unless a separate source of truth is necessary. `useCallback` can stabilize a function passed across a boundary or used in another hook dependency. It is not a data cache. [Synchronizing with effects](https://react.dev/learn/synchronizing-with-effects), [StrictMode](https://react.dev/reference/react/StrictMode)

## 4. LifeLink’s client composition

`LifeLink.Client/package.json` declares React/React DOM `^19.3.1`, React Router DOM `^7.18.6`, Vite `^8.3.6`, Bootstrap, Axios and the JavaScript SignalR client. These are manifest ranges. The lockfile records resolved versions. `main.jsx` mounts the application and loads Bootstrap and global CSS. Feature folders group pages, components, providers and API services. Local UI state belongs in the feature. Application-wide auth and notifications use Context.

```jsx
<React.StrictMode>
    <BrowserRouter>
        <AuthProvider>
            <NotificationProvider>
                <App />
            </NotificationProvider>
        </AuthProvider>
    </BrowserRouter>
</React.StrictMode>
```

This is the actual provider nesting in `main.jsx`. Notification state consumes auth context, so `AuthProvider` is outside it. `App` renders `AppRoutes` and shows the general FAQ widget after auth loading, except for donors, who have a dedicated assistant UI. `AppRoutes` statically imports route pages rather than using route-level lazy loading. [Entry](../../LifeLink.Client/src/main.jsx), [App](../../LifeLink.Client/src/App.jsx), [route tree](../../LifeLink.Client/src/routes/AppRoutes.jsx), [manifest](../../LifeLink.Client/package.json)

```mermaid
flowchart LR
    Entry["main.jsx and BrowserRouter"] --> Auth["AuthProvider"]
    Auth --> Notify["NotificationProvider"]
    Notify --> Routes["App and route guards"]
    Routes --> Features["Feature pages and local state"]
    Features --> Services["Feature API services"]
    Services --> Axios["Shared Axios client"]
    Axios --> API["ASP.NET Core Web API"]
    Notify --> Hub["SignalR module and inbox API"]
```

## 5. Login, route entry and API errors

1. `LoginForm.handleSubmit` calls `AuthProvider.login`, which uses `authService.login` and the credentialed Axios instance. The API writes the HttpOnly JWT cookie and returns a user summary. React stores the summary and authentication/loading state. It does not read the cookie as a token string.
2. On reload, `AuthProvider` calls `authService.getCurrentUser` through `GET /api/Auth/me`. Until the check finishes, `ProtectedRoute` shows a loading spinner. It redirects unauthenticated users to login, checks permitted roles for navigation and renders nested routes through `Outlet`. `GuestRoute` handles the reverse navigation for guest-only screens.
3. Requesters and donors share `/dashboard`, the admin route is `/admin/dashboard`, and the creation route `/blood-requests/create` is requester-only. Server-side policies and ownership checks remain the authority even if a caller bypasses frontend navigation.
4. The shared `apiClient` shapes errors as `status`, `message` and `data`. It broadcasts `auth:unauthorized` for a non-login 401. `AuthProvider` listens and clears session state. The normalization means components should treat the resulting error shape as their contract. Some older catches still look for `error.response` and may show a generic fallback instead of the server message.
5. The application baseline calls the localhost HTTPS API directly. The deployment ref chooses a localhost URL in dev mode and relative `/api` in production, behind Vercel rewrites.

[Login form](../../LifeLink.Client/src/features/authentication/components/LoginForm.jsx), [auth provider](../../LifeLink.Client/src/features/authentication/context/AuthContext.jsx), [auth service](../../LifeLink.Client/src/features/authentication/services/authService.js), [route guard](../../LifeLink.Client/src/routes/ProtectedRoute.jsx), [Axios client](../../LifeLink.Client/src/core/api/apiClient.js), [JWT guide](06-JWT-AUTHENTICATION-LEARNING-GUIDE.md)

## 6. Form trace — from state to a persisted request

`CreateBloodRequestPage` loads cities and stores editable `formData`. Browser geolocation can populate latitude and longitude using a user action. Failure sets a location message. `handleAIExtraction` is a separate action that submits prose to the extraction endpoint, matches a returned city name against the city list and merges suggestions into existing form fields. Missing values keep the prior input. It neither captures coordinates nor creates a saved request.

`handleSubmit` prevents default HTML form submission, checks that location values are both present or both absent, converts numeric fields, trims text and maps empty optional values to `null`. It sets loading/submission state and calls `bloodRequestService.createBloodRequest`, which POSTs to the API. Successful creation shows a success message and clears fields. The API validates the trusted actor and persists. The same nearby-donor search later uses the saved request coordinates, not the browser’s current position at search time. [Form and submission](../../LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx#L168), [service](../../LifeLink.Client/src/features/bloodRequests/services/bloodRequestService.js), [API guide](10-ASPNET-CORE-WEB-API-LEARNING-GUIDE.md), [AI guide](02-LLM-OLLAMA-AGENT-LEARNING-GUIDE.md)

## 7. Read trace — reviewed donor status and page changes

1. `ReviewedDonors` initializes `request` with Accepted and page 1, and stores the result separately. Clicking another status replaces the request and resets page to 1. Refresh replaces the request object with the current status and page 1. The request object identity distinguishes results from different loads even when field values match.
2. The effect creates an `AbortController`. `adminService.getReviewedDonors(status, pageNumber, signal)` forwards the signal and query parameters to Axios. The component starts the load in `queueMicrotask` only if cleanup has not already aborted. This helps with development StrictMode’s immediate cleanup cycle.
3. When the effect ends, cleanup cancels the previous request. A success or error updates state only if the signal is still active. The current render uses an extra identity check:

```jsx
const { status, pageNumber } = request;
const currentResult = result?.request === request ? result : null;
const page = currentResult?.page;
```

Old requests therefore do not supply a page to a new filter render. The component renders loading, error, globally empty, empty-page or table states, and uses `hasPreviousPage`/`hasNextPage` from the API. It currently uses row indexes as keys. A future interactive/reordered list would benefit from a stable public identifier if the API contract can safely expose one. [Component and cleanup](../../LifeLink.Client/src/features/admin/components/ReviewedDonors.jsx#L7), [service binding](../../LifeLink.Client/src/features/admin/services/adminService.js#L16), [server endpoint](../../LifeLink.Api/Controllers/ReviewedDonorsController.cs)

```mermaid
sequenceDiagram
    actor U as Admin user
    participant R as ReviewedDonors component
    participant A as Admin client service and Axios
    participant P as Reviewed donors API
    U->>R: Select status or page
    R->>R: Replace request state and hide stale result
    R->>A: Start current GET with AbortSignal
    A->>P: Get filtered page
    P-->>A: Items and paging metadata
    A-->>R: Resolve request
    R->>R: Store active request result and render
    Note over R,A: On effect cleanup abort prior fetch
```

## 8. Live dashboard updates and offline state

Auth state controls whether the module-level SignalR client connects. `NotificationProvider` registers and cleans up event handlers and pulls the persisted inbox after authentication and on a received notification. If the refresh fails after a real-time event, it can insert a temporary unread item. The bell’s unread count is computed over the loaded page. Notification version counters let `DashboardPage` refresh donor profile or requester request data after relevant changes. Invitation and response components use their own counters. React does not receive command authority from the notification. It fetches current data through authorized endpoints.

The client enables automatic reconnect and logs callbacks. The reconnect callback alone does not fetch missed notifications. The inbox remains the durable read path. A user’s tabs each have their own client/runtime state. No cross-tab state synchronization was identified. [Notification context](../../LifeLink.Client/src/features/notifications/context/NotificationContext.jsx), [dashboard](../../LifeLink.Client/src/features/dashboard/pages/DashboardPage.jsx#L104), [SignalR guide](05-SIGNALR-REALTIME-COMMUNICATION-LEARNING-GUIDE.md)

## 9. Build, quality and trade-offs

Vite’s development server supplies fast iteration and plugins. `npm run build` creates optimized static files; `npm run preview` serves a local preview of that built output. BrowserRouter history paths require a server-side SPA fallback on direct navigation. The development Vite config uses a local HTTPS certificate. Follow authorized local setup rather than reusing checked-in development credential configuration. Anything bundled for a browser can be read by that browser. Keep server credentials in server-side runtime settings.

| Technique | Effect in LifeLink | Trade-off |
| --- | --- | --- |
| Context plus local state | Simple shared auth/notifications and feature-owned form data | Subscription updates can re-render consumers. Shared state does not provide request caching |
| Effects plus explicit API services | Fetch logic and lifecycle remain visible | Each feature must handle cancellation, stale responses, retries and race conditions |
| Data-fetching/cache library | Can standardize invalidation, deduplication and request lifecycle | Additional abstractions and migration decisions. No such integration identified |
| SignalR plus REST | Timely hints plus persisted data recovery | Burst events can cause multiple fetches and reconnect needs deliberate reconciliation |
| SPA routing | Fast client navigation after startup | Direct deep links depend on a host rewrite and protected calls depend on API auth |

The prior audit recorded a passing Vite production build and 14 ESLint errors on its audited baseline. It did not verify browser behavior, accessibility compliance, or frontend component/E2E suites. There is no observed route-level lazy loading configuration in the inspected route file. For an interview, explain the working mechanisms and what evidence would support improvement claims. [Vite config](../../LifeLink.Client/vite.config.js), [testing audit](../archive/TESTING_AND_QUALITY.md), [Vite deployment guide](https://vite.dev/guide/static-deploy.html), [cloud guide](12-CICD-GITHUB-ACTIONS-AZURE-VERCEL-LEARNING-GUIDE.md)

## 10. Interview preparation

### Beginner

1. **What is React?** It is a library for describing interfaces with components. Rendering relates what the user sees to the component’s current data.
2. **What is JSX?** It is syntax for expressing UI element descriptions in JavaScript. Vite’s React tooling transforms it as part of the client build.
3. **What is a component?** A component is a unit that describes part of the UI from its inputs. Helpers or nested components can keep feature responsibilities clear.
4. **What are props?** Props are inputs supplied by a parent. A child should use callback props to communicate changes rather than mutating the input object.
5. **What is state?** State is React-managed component data that can change across renders. Updating it schedules another render.
6. **What is rendering?** React executes components to compute an element tree. It then commits required DOM changes as a separate step.
7. **What is a hook?** A hook gives function components access to React capabilities such as state, context and effects. Hook calls follow consistent ordering across renders.
8. **What is useState?** It creates local state with a setter. The setter updates future renders rather than changing the value captured by the current event callback.
9. **What is useEffect?** It synchronizes UI with an external system after a committed render. Subscriptions and requests can need cleanup when inputs change.
10. **What is Context?** It supplies a value to consumers under a provider. LifeLink uses Context for auth and notification state.
11. **What is a controlled input?** Its displayed value comes from React state and onChange requests an update. This makes form input and submitted payload easier to coordinate.
12. **What are keys in React lists?** Keys tell React which sibling item corresponds to which previous item. Good keys stay stable when sorting or inserting records.
13. **What is conditional rendering?** The component returns different UI for different state or props. A page can show loading, error, empty or a results table.
14. **What is a SPA?** A single-page application uses client-side navigation after loading a main entry document. Deep links still require a suitable host response.
15. **What is React Router?** It matches browser locations to route elements, including nested layouts and guards. It does not authorize API requests.
16. **What is Axios?** It is an HTTP client that can define a shared base URL and intercept responses. LifeLink uses it to return feature data and centralize error shaping.
17. **What is Vite?** It supplies the development server and builds static frontend output. It is not the API runtime or a production authentication layer.
18. **What is StrictMode?** It enables React development checks that can repeat operations like effect setup and cleanup. These checks help identify side effects that assume they only run once.
19. **What is a loading state?** It conveys that data for the current screen or action is not ready. It should be distinct from a successful response containing no items.
20. **What does an event handler do?** It runs in response to a user or browser event. Save commands often belong in handlers because they correspond to explicit user intent.

### Intermediate

1. **What does state as a snapshot mean?** A render’s handlers see the values from that render. State setters affect the next render rather than synchronously altering captured variables.
2. **When use a functional state update?** Use it when the next value depends on the previous queued value, for example incrementing a counter after an event. React supplies that value to your updater.
3. **Why avoid mutating state objects?** Mutation can leave React and derived logic with stale assumptions about object identity. Constructing a replacement makes the transition explicit.
4. **When should derived data be computed during rendering?** If it depends entirely on current props/state, calculate it directly to avoid duplicating truth. Store separate state only when it has an independent lifecycle.
5. **Why should a render stay pure?** React can run rendering calculations more than once and discard work. Sending requests or changing unrelated state there can repeat irreversible effects.
6. **What is an effect cleanup?** It reverses synchronization when dependencies change or the component unmounts. Cancel fetches or detach subscriptions so obsolete callbacks cannot overwrite current UI.
7. **What belongs in an effect dependency list?** Reactive values the synchronization reads. An incomplete list can retain stale closures. Unstable values may repeat setup.
8. **How does AbortController help?** Its signal can cancel an obsolete Axios request. The component should still gate results and distinguish cancellation from a real network error.
9. **Why not store all state in Context?** Local state keeps feature-specific changes close to the component and avoids broad rerendering. Context fits a shared value needed across several levels.
10. **What is a route guard?** A navigation component that renders a matching route or redirects based on client state. API roles and resource checks independently enforce security.
11. **How should the UI handle auth restoration on reload?** Begin in an unknown/loading state, call the server session endpoint, then resolve the destination UI. Assuming unauthenticated before the read can cause a misleading redirect.
12. **Why is withCredentials relevant?** It enables the HTTP client to include eligible credentials where applicable. Cookie settings and browser and origin policy still determine whether the cookie travels.
13. **What is an interceptor?** It is work applied consistently before a request or after a response. LifeLink uses one to normalize errors and signal unexpected 401 results.
14. **How do you distinguish 401 from 403 in the UI?** A 401 can indicate missing/expired auth. A 403 usually denies an operation despite identity, so the application can preserve login while showing permission feedback.
15. **Why use API service modules?** They centralize endpoints and parameters for features. Components can focus on interactions and rendering rather than URL and status details.
16. **What’s the difference between a live event and current data?** An event tells the client something changed. Reading the current persisted view gets resilient state even if events were missed.
17. **Why use stable list keys?** React associates prior component state with item identity. Index keys can associate state with a different item after reordering.
18. **How does a deep link resolve in a SPA?** The server first returns the entry document for the path and React Router matches it in the browser. Missing host fallback can make reload fail while in-app navigation works.
19. **Can useCallback eliminate expensive rendering?** It stabilizes a function reference based on dependencies. It does not memoize rendered output or guarantee fewer network calls.
20. **Why do built Vite variables differ from server settings?** Vite can embed public values into static output during the build. Server runtime settings live in the API process and should hold protected configuration.

### Advanced

1. **How would you debug a stale data race on filter changes?** Trace dependency changes, request identity and resolution order. Cancel obsolete requests and assert the latest request is the only one that can render its data.
2. **What does StrictMode reveal about fetches?** It stresses cleanup and repeatability of setup in development. The correct fix is safe synchronization, not depending on one particular timing.
3. **How do you separate server data from UI state?** Store selections, pending actions and visibility locally as UI facts, while authoritative records come from the API. Cache or invalidate server state deliberately.
4. **When is a data fetching library worth adding?** It can standardize request deduplication, caching and invalidation across repeated use cases. Adopt it when those benefits justify additional state semantics and dependencies.
5. **How could version counters cause excess traffic?** A burst of live events can trigger several refetches of the same view. Coalesce refresh work or track server versions if measurements show a real need.
6. **How do you reconcile offline updates?** Persist an inbox or authoritative state and fetch on reconnect or return to the view. A live push channel alone cannot reconstruct the missed history.
7. **What is an optimistic UI update?** The client predicts a successful server mutation and reconciles or rolls back when the response arrives. It needs clear failure and conflict behavior.
8. **Why not optimistically mark a donation fulfilled?** Final status depends on successful server-side transaction and concurrency checks. Show pending feedback while waiting for authoritative confirmation.
9. **How would you measure rendering cost?** Profile the real component tree and browser workload with representative data. Network waits, scripting, DOM size and re-render calculation are separate costs.
10. **What is route-level code splitting?** It dynamically loads route chunks instead of importing all route code upfront. Measure bundle and navigation impact and handle failed chunk loading.
11. **Why does blocking a button not ensure idempotency?** It only limits one user interaction in one browser state. Retries, multiple tabs and interrupted responses can still produce duplicate submissions.
12. **How would you test a responsive administrative table?** Check meaningful keyboard navigation, feedback semantics and mapping for empty/loading/error states. Verify with actual browser sizing and assistive technology rather than styling alone.
13. **Which accessibility details help a paged list?** Use real buttons, labels, scoped headers and appropriate status/alert semantics. Manage focus and announce page feedback without making every render intrusive.
14. **How would you improve API error handling across components?** Treat the shared normalized object as the public shape and map server validation details consistently. Add tests for auth, validation and transport failure branches.
15. **How should a UI handle 403 after a stale role change?** Display a permissions outcome and refresh trusted user state when appropriate. Hiding a menu is not authority to access a record.
16. **What are development and production route pitfalls?** Local Vite and deployed edge routing can differ, particularly with certificates, base paths and SPA rewrites. Test a hard refresh and credentialed calls on the actual target configuration.
17. **Why is Context not a security boundary?** Browser state is only UI state and can be altered by the caller. Authoritative authorization stays in the backend middleware and application data scopes.
18. **How would you avoid credential disclosure in the UI?** Keep bearer secrets out of browser JS when the architecture supports HttpOnly cookies and avoid logging personal payloads unnecessarily. Server-side settings remain on the server.
19. **What would a smoke test cover after deploy?** Verify a direct route entry, login/me, an allowed request, a disallowed role or resource, and targeted live update with synthetic data. The test should distinguish REST success from SignalR delivery.
20. **How would you assess whether to split a large form component?** Identify independent state lifetimes and distinct external effects, such as city loading, location and extraction. Extract a focused component or hook if it makes dependencies and validation easier to verify.

### LifeLink scenarios

1. **Where is the React application mounted?** main.jsx uses createRoot inside StrictMode, then places BrowserRouter around AuthProvider and NotificationProvider. The notification context consumes auth state.
2. **Which routes are protected in the client?** Donor and requester share the dashboard, Admin has a separate dashboard and requester alone can enter create request. ProtectedRoute uses current context state. APIs enforce the real policy.
3. **How is a browser refresh handled?** AuthProvider fetches /api/Auth/me to restore identity from the cookie. The route guard displays loading while the check is in flight.
4. **Does React hold the raw JWT?** The login response provides user metadata. The browser holds the HttpOnly cookie. Axios sends eligible credentials without React reading the token.
5. **How does the app handle a non-login 401?** The shared client dispatches auth:unauthorized and normalizes the error. AuthProvider clears session state and its SignalR lifecycle follows.
6. **Where does the request form get coordinates?** Its browser location action can fill a scalar pair in form state. The nearby search later uses the coordinates persisted on the request.
7. **Does extraction submit the request?** No. The AI draft is merged into editable form values and the regular submit handler sends the actual create command.
8. **How does the form convert HTML inputs to API data?** It normalizes fields such as city and units to numbers, trims text and maps optional empty values to null. API validation still applies.
9. **How is reviewed-donor request state modeled?** ReviewedDonors keeps a status/page request object and separate result state. Only the result for the current request identity is shown.
10. **What prevents old review results from overwriting the UI?** There is effect cleanup with AbortController, selection-aware request identity and result guards. The Axios feature method receives the signal.
11. **What happens when the review status changes?** The component creates a new request for the selected status and resets the page to one. The API filters the dataset before paging.
12. **How does a live donation event refresh a donor profile?** NotificationContext increments donationVersion on selected events. DashboardPage consumes it and re-fetches profile data for a donor.
13. **How does the bell calculate unread count?** It derives the count from unread entries in the currently loaded notification list. It does not fetch a total across all pages.
14. **Does a reconnect refresh missing notifications immediately?** The current reconnect callback logs the lifecycle event and does not fetch the inbox. A subsequent inbox load or event can reconcile persisted state.
15. **Which frontend quality results are supported?** The prior audit reports a passing Vite build and 14 ESLint errors at its baseline. It does not establish browser interoperability or an automated UI pass rate.

### Two-minute interview explanation

LifeLink uses React and Vite with browser routing, auth and notification providers at the root and feature-level components and HTTP services. React keeps user metadata while the browser stores the HttpOnly JWT cookie. On reload it restores auth with the me endpoint, then route guards support navigation without replacing backend policies. The request form converts browser inputs to a reviewed payload, while AI drafting and geolocation are separate interactions. The reviewed-donor screen guards asynchronous state by pairing each response with the current request and aborting obsolete fetches. SignalR tells React when durable state has changed, and relevant version counters trigger further reads. The deployment ref changes the frontend network entry points to relative edge routes.

## Glossary

- **Commit** — Applying the computed React changes to the host tree.
- **Controlled input** — Element driven by React state.
- **Effect cleanup** — Cancellation or teardown before synchronization restarts.
- **Context** — Mechanism for sharing provider data across descendants.
- **SPA fallback** — Host serves the HTML entry document for a client route.
- **Request identity** — Input or key associated with a particular fetch result.

## Revision checklist

- [ ] Distinguish rendering, DOM commits, events and effects.
- [ ] Draw the provider and routing tree and trace a 401.
- [ ] Trace request draft, geolocation and actual POST as separate interactions.
- [ ] Explain reviewed-donor cancellation and stale-result protection.
- [ ] Trace a live notification into a durable refresh and describe its limits.
