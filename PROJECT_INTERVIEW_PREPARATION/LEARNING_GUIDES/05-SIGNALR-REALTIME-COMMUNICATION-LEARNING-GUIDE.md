# Understanding Real-Time Communication in .NET — SignalR and LifeLink Implementation

**Reading path.** Start with how browsers learn about new data, then trace an invitation from a saved database row to a donor’s notification bell. Code links refer to the application baseline inherited from `develop` at `09c5fd5`. Deployment-ref differences are labeled.

## 1. Communication fundamentals

A **client** asks a **server** for data or a change. With ordinary HTTP request-response, the browser sends a request and the server replies. An HTTP connection can be reused for multiple requests. Connection reuse alone does not define a server-to-browser event channel.

| Concept | Behavior | Example |
| --- | --- | --- |
| Short polling | Client requests updates at fixed intervals | Fetch inbox every 20 seconds, including when nothing changed |
| Long polling | Server holds an open request until data arrives or the request times out, then client repeats | Fetch the next alert without a fixed 20-second wait |
| Persistent connection | A logical session stays open for a period | A browser connected to a notification service |
| One-way communication | Application messages primarily travel from one side | Server sends build status over an SSE stream |
| Full duplex | Both endpoints can send independently over the same established channel | Two clients exchange chat messages through a WebSocket server |
| Real-time communication | Updates are delivered promptly enough for the interaction | A donor sees a new invitation without refreshing the page |

**WebSocket** establishes a persistent bidirectional protocol over a negotiated connection. In a typical HTTP/1.1 flow it starts with an HTTP Upgrade handshake. Once established, data travels in WebSocket frames rather than as one HTTP response per event. SignalR offers an application messaging protocol over transports such as WebSockets.

## 2. Why add live delivery?

HTTP remains effective for creating and retrieving durable data. The browser cannot learn that another user acted without polling or a server push mechanism. SignalR gives LifeLink a quick hint that a workflow changed. The browser then reads authoritative state through normal API routes. This reduces the need to guess an appropriate poll interval.

Examples include recipient notifications in LifeLink, chat messages, tracking dashboards and collaborative edits. Implemented LifeLink events cover invitations, nearby requests, response and donation states, and expiry/cancellation. The notification count is computed by React after loading or refreshing notifications. A separate synchronized global count and real-time chat among donors are not evidenced by those events.

## 3. SignalR fundamentals and addressing

ASP.NET Core SignalR manages connection negotiation, routing and transport abstractions. A **Hub** is a server-side endpoint with an invocation protocol and connection lifecycle hooks. A **Hub method** can be invoked by a client if exposed and authorized. A **client event** is a named server-to-client message matched by a registered browser callback. A **connection ID** identifies a single live connection. A user identity can be associated with multiple sockets or tabs. A **group** is a named set of connections.

| Send target | Meaning |
| --- | --- |
| `Clients.All` | All connections in the hub scope |
| `Clients.Caller` | Connection that invoked the current hub method |
| `Clients.Client(id)` | One connection ID |
| `Clients.User(id)` | Connections assigned that user identifier |
| `Clients.Group(name)` | Connections currently associated with a group |

Groups implement routing. Group membership requires an application decision and should follow authenticated claims or a trusted authorization check. A per-user group can express the same intended audience as `Clients.User` through a different address. LifeLink uses per-user groups.

## 4. Transports, negotiation and reconnect

| Transport | How it carries messages | Constraints |
| --- | --- | --- |
| WebSockets | Bidirectional frames on one persistent connection | Proxy and load balancer must support the chosen connection and timeout behavior |
| Server-Sent Events | One streaming HTTP response for server-to-client events, with separate HTTP sends for client-to-server traffic when used by SignalR | Intermediary buffering and browser APIs affect behavior |
| Long polling | A sequence of held HTTP requests with later polls after completion | More per-request overhead and more dependence on gateway request timing |

During typical negotiation the client contacts the hub’s negotiate endpoint, learns available transports and establishes a compatible connection. The hub protocol then performs its own handshake. If a configured transport cannot be established, compatible alternatives may be tried. An application that pins WebSockets and skips negotiation gives up normal transport selection. LifeLink leaves transport selection to the client library and server configuration. Production transport usage was not verified.

A **heartbeat** makes an idle connection observable. The standard reconnect policy supplied by the JavaScript client without arguments schedules attempts after 0, 2, 10, and 30 seconds from the preceding failure, then stops if the attempts fail. Send interval and timeout need to leave enough room for transient network delays. Reconnection attempts can establish a new connection ID and renew group membership. A reconnect callback is a good place to request persisted state where missed events matter. Ordinary automatic reconnect does not by itself replay the application’s missed events. [SignalR configuration](https://learn.microsoft.com/aspnet/core/signalr/configuration?view=aspnetcore-10.0), [JavaScript client](https://learn.microsoft.com/aspnet/core/signalr/javascript-client?view=aspnetcore-10.0)

```mermaid
flowchart LR
    Browser["Browser client and event handlers"] --> Hub["Authenticated hub endpoint"]
    Hub --> Map["Connection and group routing"]
    Producer["API service or worker"] --> Context["IHubContext"]
    Context --> Map
    Map --> Browser
    Producer --> DB["Durable application data"]
    Browser --> REST["REST retrieval and reconciliation"]
    REST --> DB
```

```mermaid
flowchart LR
    Start["Start connection"] --> Neg["Negotiate supported transports"]
    Neg --> Ws["Try WebSocket if supported"]
    Ws -->|Unavailable| Fallback["Try compatible SSE or long polling"]
    Ws -->|Established| Active["Active Hub connection"]
    Fallback -->|Established| Active
    Active -->|Connection lost| Reconnect["Automatic reconnect attempts"]
    Reconnect -->|Success| Active
    Reconnect -->|Exhausted| Close["Closed"]
```

## 5. Generic connection architecture

1. Authenticate the connection request so the server can associate a principal and user identifier.
2. Resolve the connection ID and any authorized group memberships in the connection hook.
3. Application code publishes a named event through the Hub or an injected `IHubContext`.
4. The server resolves the intended connections and writes the event over their selected transports.
5. The client handles the event, often refreshing application state from REST.
6. On disconnect the connection’s routing state is cleaned up. On an ordinary reconnect the new connection should establish identity and memberships again.

```mermaid
sequenceDiagram
    participant C as Browser
    participant H as SignalR Hub
    participant S as Application service
    C->>H: Negotiate and connect with credentials
    H->>H: Identify user and assign allowed membership
    S->>H: Send named event to selected audience
    H-->>C: Deliver event on active connection
    C->>S: Read current application state
    S-->>C: Return authoritative data
```

## 6. SignalR in ASP.NET Core

Use the ASP.NET Core shared framework in a Web SDK project and install the appropriate client for the platform. This generic excerpt assumes an authentication scheme and `OperationsOnly` authorization policy are registered.

```csharp
builder.Services.AddSignalR();
var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapHub<ExampleHub>("/hubs/example");
app.Run();

[Authorize]
public sealed class ExampleHub : Hub
{
    [Authorize(Policy = "OperationsOnly")]
    public Task PingBackAsync() =>
        Clients.Caller.SendAsync("ServiceAvailable");
}

public sealed class ExamplePublisher(IHubContext<ExampleHub> hub)
{
    public Task NotifyOwnerAsync(string userId, int requestId, CancellationToken ct) =>
        hub.Clients.User(userId).SendAsync("RequestChanged", requestId, ct);
}
```

`MapHub` exposes the route. The hub-level attribute authorizes the connection, and the method attribute restricts the example invocation. `Clients.Caller` addresses that caller. The publisher can be injected into non-hub code and uses `Clients.User` to target the authenticated user ID rather than a single connection ID. For a group, `Clients.Group` addresses connections previously associated with that group. In a hub override `OnConnectedAsync` to join an authorized group and `OnDisconnectedAsync` to record teardown. A Hub instance is transient and should not hold durable application state. [ASP.NET Core SignalR hubs](https://learn.microsoft.com/aspnet/core/signalr/hubs?view=aspnetcore-10.0)

## 7. JavaScript and React integration

`@microsoft/signalr` is the JavaScript client. `HubConnectionBuilder` composes an endpoint, transport options, logging and reconnect options before building an instance. Register handlers before `start()` to minimize missed early messages. `invoke()` awaits a hub method’s result/error. `send()` awaits sending the invocation, without waiting for a returned method result. LifeLink listens for server events. Its notification hub has no application RPC methods.

```jsx
useEffect(() => {
    if (!isAuthenticated) return;

    const hub = new HubConnectionBuilder()
        .withUrl('/hubs/example', { withCredentials: true })
        .withAutomaticReconnect()
        .build();

    const handleChange = () => {
        refresh().catch(console.error);
    };

    hub.on('RequestChanged', handleChange);
    hub.onreconnected(handleChange);
    hub.start().catch(console.error);

    return () => {
        hub.off('RequestChanged', handleChange);
        hub.stop().catch(console.error);
    };
}, [isAuthenticated, refresh]);
```

This teaching example binds one connection to a stable React lifecycle, unregisters the exact callback reference, stops on cleanup and refreshes after reconnect. Production code must also reason about mount/unmount races and initial-start retry. Default automatic reconnect covers connection loss after startup. An explicit initial retry loop is a separate concern. A reusable application provider can own one connection per browser tab so several components don’t create their own sockets. Multiple tabs still mean multiple connections.

With cookies, the browser sends eligible cookies according to origin, site, secure transport and browser policy. For clients that explicitly hold a bearer token, `accessTokenFactory` is called to obtain it. For browser WebSocket and SSE authentication, framework configurations may carry a token in the query because those APIs restrict custom headers. Server extraction and careful logging controls are then required. LifeLink uses credentials with its cookie. [JWT guide](06-JWT-AUTHENTICATION-LEARNING-GUIDE.md), [SignalR authentication](https://learn.microsoft.com/aspnet/core/signalr/authn-and-authz?view=aspnetcore-10.0)

## 8. Actual SignalR implementation in LifeLink

| Layer | Verified behavior |
| --- | --- |
| Packages and route | Server SignalR comes from the ASP.NET Core Web SDK shared framework under .NET 10. `@microsoft/signalr` is declared as `^11.0.0` and locks to 11.0.0. `Program.cs` calls `AddSignalR()` and maps `NotificationHub` to `/hubs/notifications`. [API project](../../LifeLink.Api/LifeLink.Api.csproj), [client manifest](../../LifeLink.Client/package.json), [lockfile](../../LifeLink.Client/package-lock.json#L603), [hub mapping](../../LifeLink.Api/Program.cs#L464) |
| Authentication | `NotificationHub` has `[Authorize]`. JWT bearer `OnMessageReceived` reads the `LifeLinkAuth` cookie. The client sets `withCredentials: true`, with neither token factory nor URL query-token logic in the inspected implementation. [API authentication](../../LifeLink.Api/Program.cs#L291), [client connection](../../LifeLink.Client/src/core/signalr/notificationService.js) |
| Identity and membership | No custom `IUserIdProvider` is registered. SignalR’s default user identifier is the principal’s `ClaimTypes.NameIdentifier`. JWT inbound claim mapping supplies that from `sub` in this setup. `NotificationHub.OnConnectedAsync` adds each identified connection to `user_{userId}`. A user without an identifier would skip group addition. `OnDisconnectedAsync` logs and delegates to the base. Group membership tied to that connection is cleaned up by SignalR. [NotificationHub.cs](../../LifeLink.Api/Hubs/NotificationHub.cs) |
| Publish | The API implementation `SignalRNotificationService.NotifyUserAsync` is the DI binding for `INotificationService`. It resolves `IHubContext<NotificationHub>` and `INotificationRepository`. The similarly named Application-layer class is not the startup binding. [DI binding](../../LifeLink.Api/Program.cs#L367), [API service](../../LifeLink.Api/Services/SignalRNotificationService.cs#L24) |
| Browser lifecycle | `AuthProvider` calls `notificationService.connect` after login or successful session discovery. It requests `disconnect` on logout/unauthenticated state and effect cleanup. The module maintains a connection and a start promise per tab. `NotificationProvider` uses `on` and `off` so callbacks registered before connection startup are attached when it starts. [AuthContext](../../LifeLink.Client/src/features/authentication/context/AuthContext.jsx), [NotificationContext](../../LifeLink.Client/src/features/notifications/context/NotificationContext.jsx) |
| Reconnect | `withAutomaticReconnect()` is enabled. The lifecycle callbacks log reconnecting, reconnected and closed. They do not refresh the inbox on reconnect. Initial start failures reset module references and are logged. A continuing unauthenticated or failed connection is not silently replaced by a polling loop. [notificationService.js](../../LifeLink.Client/src/core/signalr/notificationService.js) |
| Hosting | The baseline connects to the HTTPS localhost API. The deployment ref `deployment/azure-vercel` uses a production-relative hub path routed through Vercel rewrites. This describes configuration, not transport evidence from a running deployment. [Deployment evidence](../archive/DEVOPS_AND_DEPLOYMENT.md) |

The live event names are application contracts. Below are the strings emitted by the named producers and subscribed to by `NotificationProvider`.

| Producer | Events |
| --- | --- |
| `RequestResponseService` | `NewBloodRequestResponse`, `ResponseAccepted`, `ResponseRejected`, `ResponseWithdrawn` |
| `DonorInvitationService` | `DonorInvitationReceived`, `DonorInvitationResponded`, `DonorInvitationCancelled` |
| `DonationService` | `DonationAwaitingRequesterConfirmation`, `DonationConfirmed`, `DonationDisputed` |
| `BloodRequestService` cancellation | `BloodRequestCancelled`. The API service falls back to its generic stored title for this event. The browser’s fallback title map recognizes it |
| `BloodRequestDonorNotificationJob` | `NearbyBloodRequest` |
| `BloodRequestExpirationJob` | `BloodRequestExpiringSoon`, `BloodRequestExpired` |

[Response producer](../../LifeLink.Application/Services/RequestResponseService.cs), [invitation producer](../../LifeLink.Application/Services/DonorInvitationService.cs), [donation producer](../../LifeLink.Application/Services/DonationService.cs), [request cancellation](../../LifeLink.Application/Services/BloodRequestService.cs#L423), [client event subscriptions](../../LifeLink.Client/src/features/notifications/context/NotificationContext.jsx#L215)

## 9. What happens when a donor receives a targeted invitation?

1. A requester selects a candidate and the client posts to `/api/blood-requests/{id}/invitations/{donorProfileId}`. `DonorInvitationsController.CreateInvitation` requires `RequesterOnly` and gets the requester ID from claims.
2. `DonorInvitationService.CreateInvitationAsync` loads the request for update in a transaction, checks owner, request status/deadline and coordinates, locates an eligible donor, and prevents duplicate invitations. The transaction writes the pending invitation and captures the donor’s **account user ID**, distinct from the donor profile ID in the URL.
3. After commit, the service awaits `NotifyUserAsync(donorUserId, "DonorInvitationReceived", payload, ct)`. The payload identifies the invitation and request and supplies a message.
4. `SignalRNotificationService` derives a stored type, title, message and available typed IDs from the payload. `NotificationRepository.AddAsync` writes a SQL Server notification with `IsRead = false` and a UTC creation time before the service sends the live event.
5. The service publishes the original payload under `DonorInvitationReceived` to the group named `user_{donorUserId}`. Connections for that authenticated donor joined the group on connection. Unrelated authenticated clients do not receive the group broadcast merely because they have the Donor role.
6. `NotificationProvider.handleIncomingNotification` ordinarily refreshes through `notificationApiService.getMyNotifications`. `NotificationsController.GetMyNotifications` derives the account ID from claims and reads that user’s page through `NotificationQueryService.GetMyNotificationsAsync` and `NotificationRepository.GetByUserIdAsync`. The normal request uses page 1 and size 20. The browser counts unread items in the loaded page. This is not an independent unread total across all pages.
7. React replaces its inbox state, and the notification bell updates. `invitationVersion` increments, which enables views such as `DonorInvitations` to reload their lists. If the refresh fails after receipt, React adds a temporary unread entry built from the payload. Marking that temporary entry read changes only local state. Real inbox entries use `PATCH /api/notifications/{id}/read` with the owner scoped at the repository. `PATCH /api/notifications/read-all` updates the authenticated user’s unread rows.
8. If the donor is offline, the group can be empty and the persisted row remains retrievable on a later inbox load. Returning from a network interruption without a fresh auth transition does not itself trigger a catch-up fetch in the reconnection handler. A page/session reload or a later live event can fetch the persisted page, subject to its page limit.
9. If the SQL inbox insert fails, `NotifyUserAsync` does not reach the live send. If live push fails after insertion, the inbox persists. `NotifyUserAsync` itself does not catch the failure. In the targeted invitation flow it can propagate after the invitation has already committed. Other callers, such as the background jobs, catch particular delivery failures and log them.

[Invitation endpoint](../../LifeLink.Api/Controllers/DonorInvitationsController.cs#L32), [commit-to-send boundary](../../LifeLink.Application/Services/DonorInvitationService.cs#L124), [notification repository](../../LifeLink.Infrastructure/Repositories/NotificationRepository.cs), [notification endpoints](../../LifeLink.Api/Controllers/NotificationsController.cs), [notification bell](../../LifeLink.Client/src/features/notifications/components/NotificationBell.jsx)

Actual send excerpt from `SignalRNotificationService.NotifyUserAsync`.

```csharp
await _notificationRepository.AddAsync(
    notification,
    cancellationToken);

await _hubContext.Clients
    .Group($"user_{userId}")
    .SendAsync(
        eventName,
        payload,
        cancellationToken);
```

The first await returns after the repository’s database operation. The second sends to whatever group connections currently exist. It is not a device-level acknowledgment. The database row is the offline inbox. SignalR is the live transport.

```mermaid
sequenceDiagram
    actor R as Requester
    participant I as Invitation service
    participant S as SQL Server
    participant N as SignalRNotificationService
    participant H as NotificationHub group
    participant D as Donor React client
    R->>I: Create targeted invitation through API
    I->>S: Validate and commit pending invitation
    I->>N: Notify donor account ID after commit
    N->>S: Insert unread inbox row
    alt Donor has a group connection
        N->>H: Publish DonorInvitationReceived
        H-->>D: Deliver live payload
        D->>S: Read own inbox through notifications API
        S-->>D: Return projected page through API
        D->>D: Update bell and invitation version
    else Donor offline
        Note over N,S: Inbox row remains for later retrieval
    end
```

## 10. How Hangfire uses the same delivery service

A background job does not need a browser request or a hub instance to publish. Hangfire’s DI scope resolves `INotificationService`, and the API implementation uses `IHubContext` to send to live connections. The nearby-donor job finds eligible recipients and independently attempts email and `NearbyBloodRequest` notification. The expiration job sends reminder/expired events after a winning status write. Invitation events come from the request workflow, with the same storage-and-push boundary. No job retries an already-persisted event solely because the browser was offline. Distributed worker placement would need a routing design if the process issuing the event differs from the process holding the client connection. [Hangfire guide](04-HANGFIRE-BACKGROUND-JOBS-LEARNING-GUIDE.md)

## 11. Advantages, drawbacks and alternatives

| Approach | Why choose it | Cost |
| --- | --- | --- |
| Short polling | Simple HTTP and easy recovery by fetching current state | Idle database traffic and refresh latency |
| Long polling | Push-like behavior using standard HTTP requests | Repeated requests and request timeout coordination |
| Native WebSockets | Full control of the wire protocol | Implement reconnect, routing, authentication and application framing |
| SSE | Efficient one-way event stream with ordinary HTTP APIs for separate commands | Direction and payload constraints, plus proxy buffering considerations |
| SignalR | Hub protocol, DI, addressing, reconnection support and compatible transports | Persistent connection resources, proxy/deployment rules and reconciliation logic |
| Managed real-time service | Shifts connection fan-out and scaling work off the app | External dependencies, capacity planning, cost and configuration |

Live delivery is useful when users benefit from timely hints. A durable read API is still needed for audit/history and offline catch-up. Live events that trigger a full page refresh trade simpler reconciliation for additional GET traffic during bursts.

## 12. Scaling and production considerations

- **Multiple app instances.** Default in-process connection routing is local to the app server. A push on node A may need to reach a donor whose connection is on node B. Stickiness helps route negotiation and subsequent connection requests to the same node. It does not forward events across nodes.
- **Redis backplane and Azure SignalR Service.** A backplane can distribute events to the processes holding the relevant clients. Azure SignalR Service manages the client connections and routes messages. Choose according to hosting, latency and operational needs. Neither integration was found in the inspected LifeLink registrations. [SignalR scale guidance](https://learn.microsoft.com/aspnet/core/signalr/scale?view=aspnetcore-10.0)
- **Connection resources and proxying.** Budget memory, sockets and connection limits for tabs and users. Configure appropriate upgrade/idle timeout support and inspect actual negotiated transports. App Service affinity, proxy behavior and instance-scale delivery have not been verified.
- **Delivery and identity.** The stored inbox addresses durable retrieval, with no implemented client acknowledgment, replay cursor or stateful reconnect configuration. SignalR connection authentication does not replace API ownership checks. Lifecycle logs and server telemetry should avoid recording tokens or unnecessary payload fields. The inspected browser handler logs notification payloads. Production message receipt/lag and reconnect behavior are unmeasured.
- **Potential improvement.** Reconcile the inbox on successful reconnect, return a persisted notification identifier or version where needed, and test reconnect and delivery with two nodes in a disposable setup. Measure duplicate, missing and delayed deliveries separately from successful server sends. [Testing guide](03-XUNIT-MOQ-TESTING-LEARNING-GUIDE.md)

## 13. Interview preparation

### Beginner

1. **What is client-server communication?** A client requests or receives information from a server that manages data and behavior. In LifeLink React calls the API to read stored notifications.
2. **What is HTTP request-response?** The client sends a request and receives a corresponding response. This works well for known actions like opening the inbox.
3. **What is polling?** The client asks repeatedly whether state has changed. Frequent polls reduce lag but add load when nothing changes.
4. **How does long polling differ from short polling?** A long poll waits on the server for data or a timeout before returning. Short polls usually return immediately and wait on the client before trying again.
5. **What is a persistent connection?** It is a logical session kept open beyond one application message. It lets the server deliver live updates to an already connected browser.
6. **What is full duplex?** Both endpoints can send independently on the established channel. Neither direction must wait for the other’s next application message to be initiated.
7. **What is WebSocket?** It is a network protocol for bidirectional messages on a persistent connection. SignalR can use it as one of its transports.
8. **What is Server-Sent Events?** An HTTP streaming mechanism for events traveling from server to client. Ordinary HTTP requests can provide a separate path for client commands.
9. **What is SignalR?** It is ASP.NET Core’s abstraction for real-time messaging and connection routing. It supplies a hub protocol and supports several transports.
10. **What is a Hub?** A server endpoint that handles connection lifecycle and optional client-invocable methods. It can address one or more clients with named messages.
11. **What is a client event?** A server-to-client message with a name, such as RequestChanged. The client must register the corresponding name to run its handler.
12. **What is a connection ID?** It identifies a particular live connection. A single user can have more than one connection across tabs and devices.
13. **What is a group?** It is a named set of live connections. A server can use it to route events to a room or a user’s current connections.
14. **What does Clients.All mean?** Send to all connected clients in the hub scope. Private donor notifications need a narrower audience.
15. **What does Clients.Caller mean?** It addresses the one connection that invoked the current hub method. It is useful for replying to a specific caller from inside a hub.
16. **What does Clients.User mean?** It targets connections mapped to a particular authenticated user identifier. One user can receive the event on several active connections.
17. **What does Clients.Group mean?** It sends to the connections registered under a group name. The app determines which connections get membership.
18. **What is transport negotiation?** It establishes information about the available connection mechanisms. The client and server can then establish a compatible transport.
19. **Why use SignalR for notifications?** It lets the app react shortly after another user’s action without repeated GET requests in idle periods. The API still provides the current stored inbox.
20. **Does SignalR itself provide an offline inbox?** An ordinary live send reaches current connections. If offline retrieval is a requirement, keep a durable application record and an authorized read route.

### Intermediate

1. **What is IHubContext?** It exposes publishing and group operations to a service outside a Hub instance. A background job can use it without any original browser request.
2. **How does a service send to one account with several tabs?** Address all connections mapped to that user or place them in an authorized per-user group. An individual connection ID would reach just one socket.
3. **How does a browser register a handler?** HubConnection.on associates a server event name with a callback. Register before startup where possible, and use off with the same reference when disposing.
4. **How do invoke and send differ?** Invoke waits for the hub method result or error. Send completes once the invocation has been sent and does not await the method result.
5. **What does start do?** It starts the connection lifecycle, including transport setup and the SignalR handshake. It may fail before any online state is established.
6. **What does withAutomaticReconnect do?** It tries to reestablish a previously started connection after loss. The initial start operation needs its own error and retry handling.
7. **When does OnConnectedAsync run?** The server invokes it when a connection is established. An application can add authorized groups and record connection metadata.
8. **Why unregister React handlers?** A component can rerender or remount while a module-level connection survives. Cleaning up prevents stale state updates and duplicate refresh callbacks.
9. **How should React manage multiple SignalR consumers?** Keep lifecycle ownership in a stable provider and let components subscribe to shared state. Multiple tabs still have separate JavaScript runtimes and connections.
10. **How are browser hub connections authenticated?** Establish an eligible cookie or provide a supported bearer token source when connecting. The server validates the principal before permitting access.
11. **What does accessTokenFactory do?** It returns a credential for a SignalR client operation when bearer-token auth is used explicitly. A cookie-authenticated client can rely on the browser’s credential handling instead.
12. **Why can a user reconnect with a different connection ID?** An ordinary reconnect establishes a new server connection. Rejoin relevant groups and restore UI state using the stable user ID rather than relying on the old connection ID.
13. **What are keep-alives and timeouts?** Keep-alives provide traffic on otherwise idle connections. A timeout marks the peer disconnected after a configured period without expected traffic.
14. **When do you use native WebSockets?** Use them if you need direct protocol control and can implement the missing application behavior. SignalR is useful when hub routing and transport support fit the problem.
15. **What is the difference between persisted records and a live event?** Stored records survive disconnects and can be queried again. Events are mainly immediate signals across currently working connections.
16. **How should an app respond to a failed inbox refresh?** It can show temporary data from an already received event and reconcile when the source becomes reachable. That fallback should not be mistaken for durable read state.
17. **How does a separate inbox GET support consistency?** It pulls the newest stored state under the user’s authorization instead of relying on a possibly incomplete stream. The UI should still handle overlap, paging and out-of-order responses.
18. **What happens when no clients are in a group?** There is nobody to receive the live message. A successful publish call is not evidence of client receipt.
19. **Why choose groups instead of Clients.User?** Groups support arbitrary authorized membership. Per-user groups are a routing choice, though the app must maintain membership and keep IDs consistent.
20. **Is a successful SendAsync an acknowledgment?** It reports completion at the server send boundary. Browser processing, display and user reading each need their own evidence.

### Advanced

1. **How would you scale SignalR horizontally?** Separate connection placement from application operations, and choose routing that reaches connections across nodes. Load test socket count and reconnect behavior using the actual proxy and service topology.
2. **Why is affinity different from a backplane?** Affinity keeps a client’s connection-related requests on a node where needed. A backplane forwards broadcast messages between nodes, solving a different part of scaling.
3. **How does Redis help?** It distributes publishes to SignalR server processes that own client connections. It does not provide the LifeLink inbox or guaranteed client delivery.
4. **When would you use Azure SignalR Service?** It helps offload client connection management and route traffic across app instances. Consider cost, network latency, service limits and authentication when selecting it.
5. **How can auth and live connectivity diverge?** The server establishes a principal for the connection and an HTTP token may expire later. Verify connection-expiration settings and handle HTTP and reconnect authentication explicitly.
6. **What makes group membership safe?** Compute or authorize membership using verified identity and current permissions on the server. Avoid public methods that let callers choose private group names without policy.
7. **How would you implement offline event recovery?** Persist event or state changes and read on session start and reconnect, ideally with a cursor or stable version when ordering matters. A plain reconnect should not be the only strategy.
8. **What is at-most-once versus at-least-once delivery?** At-most-once can lose an event without redelivery. At-least-once can repeat it and requires consumer deduplication for one visible effect.
9. **How would you make a client inbox deduplicate?** Include the persisted ID in the event or fetch records by consistent IDs. Merge by that key rather than treating every live payload as a new durable item.
10. **How would you handle a burst of inbox events?** Coalesce refreshes, place a bound on concurrent GETs and reconcile using authoritative server ordering. Measure the burst’s actual impact before picking a throttle.
11. **What causes message reordering?** Concurrent producers, multiple connections, refresh races, retries or reconnect boundaries can change observed order. Put ordering semantics in the stored data when the product depends on them.
12. **How do you prevent a stale HTTP inbox snapshot from winning?** Track request generation, cancel earlier fetches or merge by a server version. A late earlier response should not overwrite a more recent view.
13. **What signals would you monitor?** Negotiation failures, active connections, reconnect rates, event-to-client delay, refresh errors and unread query lag. Treat server send and user-visible delivery as separate observations.
14. **Which aspects need integration tests?** Verify authentication on connection, private group routing, reconnect recovery and persisted retrieval. Run those tests against disposable host and database state rather than live user connections.
15. **How should you test two active tabs?** Connect both under one trusted identity with distinct connection IDs and assert the same group event reaches both. Also assert a third account does not receive it.
16. **What happens when a live send fails after database commit?** Durable state remains accessible unless explicitly rolled back by a shared transaction. Design a retry/recovery mechanism if a missed transient signal matters.
17. **Why is fan-out locality important when workers are separate?** A publisher process may have no local connection for the recipient. Distributed routing or a managed SignalR service is needed for cross-node delivery.
18. **How do you protect credentials in live integrations?** Use HTTPS, scope cookies or bearer tokens deliberately, and keep credentials out of URLs and logs when possible. Authenticated routing still requires least-privilege group assignment.
19. **When should a client use long polling as primary transport?** It can be suitable when infrastructure cannot support streaming or WebSockets reliably. Test server request overhead and affinity behavior under load.
20. **What does a persistence-first design trade off?** It favors offline access and authoritative state even when the live send fails. The insert adds a dependency to the path, and no atomic push-to-client guarantee follows.

### LifeLink scenarios

1. **Where is the notification hub mapped?** Program.cs maps NotificationHub to /hubs/notifications. The hub’s Authorize attribute requires an authenticated connection.
2. **How is a connection placed in a group?** NotificationHub.OnConnectedAsync takes Context.UserIdentifier and adds the connection to user_{userId}. The identity is derived from the authenticated principal.
3. **Does it publish with Clients.User?** The implemented service publishes with Clients.Group using the per-user group name. Clients.User is an alternative supplied by the framework.
4. **How is the JWT sent to the hub?** The React client enables credentials and the browser sends the eligible LifeLinkAuth cookie. Startup reads the cookie for JWT bearer authentication.
5. **Which component starts the connection?** AuthProvider responds to authenticated state by calling notificationService.connect. NotificationProvider manages event callbacks and inbox state.
6. **What happens when a donor receives a targeted invitation?** The requester’s transaction commits, then the service writes an inbox record and pushes DonorInvitationReceived to the donor’s group. React refreshes inbox and invitation state.
7. **Does targeted invitation delivery run in a Hangfire job?** The invitation service awaits notification after commit within its request workflow. Hangfire handles nearby outreach and expiry signals through the same abstraction.
8. **How does unread count change?** The provider counts unread entries in its loaded notification list. The default GET reads a page of 20. The displayed count is not a total across the entire inbox.
9. **What if refresh fails after a live event?** NotificationProvider adds a temporary unread entry from its payload. Marking the temporary entry read is client-local until persisted records are reloaded.
10. **Can an offline donor see the notification later?** An inbox row can be fetched on the next authenticated inbox load if it was persisted. The ordinary reconnect callback logs the new connection and does not perform a dedicated catch-up read.
11. **What if push fails after the inbox row is saved?** The row remains in SQL Server. The caller observes or catches the send failure according to its workflow.
12. **What if a donor tries to mark another donor’s notification read?** The endpoint passes authenticated identity into the repository predicate, and a missing or non-owned item yields 404. A live group alone gives no permission to edit inbox rows.
13. **How are dashboard refreshes triggered?** NotificationProvider increments invitation, response, donation and request version values for configured event names. Subscribers use these versions to reload relevant data.
14. **Does LifeLink configure Redis or Azure SignalR Service?** No registration for either was found in the inspected application. Production affinity and cross-instance delivery were not verified.
15. **What if the first SignalR start fails?** The service logs and clears connection references on startup failure while auth remains separate. Automatic reconnect is for an already started connection, and no dedicated initial retry loop is implemented.

### Two-minute interview explanation

LifeLink uses SignalR for prompt delivery and SQL Server for inbox history. The Hub requires authentication, gets the user identifier from the validated JWT cookie and assigns the connection to a per-user group. A service or Hangfire job calls one notification abstraction, which saves the unread row and uses IHubContext to send a named event to that group. The React provider uses the event to refresh the inbox and relevant workflows, and the bell counts unread entries in the loaded page.

For an invitation, the requester transaction commits first. The notification uses the donor’s account ID, because SignalR’s user identity and inbox ownership are account-scoped. If the donor is offline the row remains retrievable. A send failure after insert leaves that row intact. Automatic reconnect is enabled, but the callback only logs and no replay cursor or cross-node backplane is wired in this baseline.

### Notification flow to recall

Authenticated action → committed workflow state → insert unread SQL inbox row → push named event through the per-user group → refresh the authenticated API page → update the bell and relevant workflow. The notification can be missed live and still be retrieved later. Current runtime transport and multi-instance delivery are separate verification tasks.

## Glossary

- **Hub** — SignalR endpoint that manages connections and invocations.
- **Transport** — Underlying channel carrying SignalR protocol messages.
- **Negotiation** — Agreement on connection setup and compatible transport options.
- **Connection ID** — Identifier of one live connection.
- **User identifier** — Stable principal-derived key used to address a user’s connections.
- **Backplane** — Routing layer that distributes messages between app instances.
- **Reconciliation** — Reloading authoritative state after missing or receiving transient signals.

## Revision checklist

- [ ] Explain polling, WebSockets, SSE and SignalR’s abstraction.
- [ ] Draw how the cookie becomes group membership.
- [ ] Trace persist-first delivery and distinguish account ID from donor profile ID.
- [ ] Explain read ownership and the loaded-page unread count.
- [ ] Explain startup failure, reconnect behavior and offline retrieval.
- [ ] Identify which production settings and delivery guarantees still need evidence.
