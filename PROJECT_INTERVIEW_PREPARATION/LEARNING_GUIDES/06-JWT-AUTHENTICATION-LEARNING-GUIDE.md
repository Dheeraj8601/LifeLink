# Understanding Authentication and Authorization in ASP.NET Core — JWT and LifeLink Implementation

**Reading path.** Separate identity, token validation, and permission decisions before following LifeLink’s cookie-backed login. Source links use the application baseline inherited from `develop` at `09c5fd5`. Deployment-branch differences are explicitly marked. All credential and signing examples use placeholders or protected configuration.

## 1. Identity and security fundamentals

Authentication establishes who is making a request. Authorization decides whether that identity may perform the requested action. A donor can pass authentication and still lack access to the admin review queue. A requester can have the right role and still lack permission over someone else’s request.

| Term | Meaning | LifeLink example |
| --- | --- | --- |
| Identity | A named account or authenticated identity context | An account’s database user ID |
| Principal | Object representing the current caller and one or more identities | ASP.NET Core’s `HttpContext.User` |
| Claim | Assertion about the subject made by an issuer | Account ID or role |
| Role | Named grouping of permissions or responsibilities | Donor, Requester, Admin |
| Permission | Authority to perform an action under a policy | Admin can review donors |
| Resource ownership | Application rule applying to a particular record | A requester can reopen their own request |
| Session identifier | Value whose context may be looked up in a server-side session store | An opaque web-session cookie in another application |
| Access token | Credential a protected service validates before it grants access | LifeLink’s signed JWT |

“Stateless” means the API can validate a token presented on a request without retrieving a per-session record for that validation. The API still reads business data, and it can choose to consult a revocation or account-status store. Session cookies and token-based identity are not mutually exclusive. A cookie can carry an opaque ID, an authenticated ticket, or a JWT. Common risks include credential disclosure, stale roles, weak access controls, cross-site scripting (XSS) and cross-site request forgery (CSRF). Each arises at a different boundary and needs its own safeguards.

## 2. What JWT is and why it exists

JWT stands for **JSON Web Token**. It is a compact way to represent claims for transfer across systems. The common signed compact form is a JWS with three Base64Url-encoded pieces.

```text
<encoded-header>.<encoded-payload>.<encoded-signature>
```

The **header** indicates algorithm and metadata. The **payload** holds the claims. The **signature** or authentication tag in this context protects integrity and issuer authenticity when verified with the proper trusted key. **Base64Url** is an encoding adapted for URL-safe representation. Anyone holding a signed, unencrypted token can decode its header and payload. Avoid placing secrets or unnecessary personal details in claims. Encryption, such as an appropriately configured JWE, provides confidentiality separately. HTTPS protects transmission, and neither encoding nor encryption by itself makes an access decision. [JWT specification](https://www.rfc-editor.org/rfc/rfc7519.html), [JWT best current practices](https://www.rfc-editor.org/rfc/rfc8725.html)

## 3. How token authentication works

1. The user submits credentials over HTTPS. The server matches the account and verifies the password using a password-hashing library.
2. The issuer creates appropriate claims and a bounded lifetime. It signs the token with its configured signing credential.
3. For a header-based client, the server returns a token to an authorized client which presents it as `Authorization: Bearer <access-token>`. In a cookie-backed browser implementation the response can set an HttpOnly cookie and the browser attaches it when eligible.
4. The API authentication handler obtains the token and verifies signature, configured issuer and audience, and validity period. It constructs a claims principal for a valid request.
5. Authorization middleware evaluates the endpoint’s policy. The business workflow checks record-level access and state before returning data or writing changes.
6. A missing or invalid credential generally triggers a 401 challenge on a protected endpoint. A valid identity that fails a permission rule generally gets 403 or an application-selected resource result such as 404.

```mermaid
sequenceDiagram
    actor U as User
    participant B as Client
    participant I as Token issuer
    participant A as Protected API
    U->>B: Enter credentials
    B->>I: Send credentials over HTTPS
    I->>I: Verify account and password
    I-->>B: Issue a signed access token
    B->>A: Present access token with request
    A->>A: Validate token and construct principal
    A->>A: Check policy and resource access
    A-->>B: Return authorized result or status
```

Token creation is the issuer’s assertion. Validation decides whether the assertion comes from a trusted issuer and can be used for this request. Authorization uses that identity and the endpoint’s rules to decide access. These decisions can fail independently.

## 4. Claims, keys and validity

| Claim or control | Meaning |
| --- | --- |
| `sub` | Subject identifier, scoped to the issuer |
| `iss` | Issuer that made the claims |
| `aud` | Audience or intended recipient |
| `exp` | Time after which the token is expired |
| `nbf` | Earliest time it may be accepted |
| `iat` | Time it was issued |
| `jti` | Token identifier useful for correlation or a revocation design |
| Role claim | Role assigned at issuance according to the issuer’s authorization data |
| Custom claim | Application-scoped assertion, useful when policy understands its provenance |
| Clock skew | Validation tolerance for small timestamp differences among machines |

With HMAC, issuer and verifier share a secret key. A verifier that has the key must be trusted with signing authority as well. RSA signing uses a private signing key and a public verification key. Publishing the verification key does not grant issuing capability. Use an established library, restrict algorithms for the trust model, configure trusted keys and validate intended issuer/audience. A signature demonstrates integrity and provenance. Encryption provides a different property, confidentiality.

A token can be authentic and still be expired, intended for a different service or premature under `nbf`. Clock tolerance accommodates real operational clock drift while extending the accepted interval. Synchronize hosts and choose a deliberate policy. A `jti` does not independently record sessions or revoke them.

## 5. Access tokens, refresh tokens and revocation

An **access token** is presented to the protected API. An optional **refresh token** is presented to an authorization service to obtain new access, allowing the access token to remain short-lived. A rotation scheme stores a protected reference to the refresh token, invalidates the previous credential on use and issues a replacement. On reuse, a system can revoke a session or token family according to its policy. Concurrent refresh calls need consistent server-side handling.

Protect refresh credentials with appropriate secure storage, narrow scope and server-side lifecycle checks. Avoid keeping long-lived bearer credentials in JavaScript-accessible storage when a more appropriate browser architecture is available. Revocation means rejecting a particular credential before its nominal expiration, such as via an expiring token denylist, security stamp, session record, or introspection. Each adds state or dependency cost. Key rotation limits reliance on an older key and needs a planned overlap or an explicit decision to invalidate old credentials.

LifeLink uses a short-lived JWT, login/session discovery and cookie deletion on logout. Source search found no refresh route, refresh rotation, access-token denylist, active-token check or server-side revocation registry. The **password-reset token** is a separate recovery credential. It is not a JWT refresh token.

## 6. JWT bearer configuration in ASP.NET Core

Use `Microsoft.AspNetCore.Authentication.JwtBearer` to register the API authentication scheme. This generic .NET example uses a symmetric issuer/verifier arrangement and loads Base64-encoded key material from protected configuration. In an OIDC-backed app the JWT handler can instead use the configured authority and trusted metadata/public keys.

```csharp
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var issuer = builder.Configuration["Auth:Issuer"]
    ?? throw new InvalidOperationException("Issuer configuration is required.");
var audience = builder.Configuration["Auth:Audience"]
    ?? throw new InvalidOperationException("Audience configuration is required.");
var encodedKey = builder.Configuration["Auth:SigningKeyBase64"]
    ?? throw new InvalidOperationException("Signing configuration is required.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Convert.FromBase64String(encodedKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization(options =>
    options.AddPolicy("CanReview", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Admin")));

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/status", () => Results.Ok()).AllowAnonymous();
app.MapGet("/review", () => Results.Ok()).RequireAuthorization("CanReview");
app.Run();
```

`AddAuthentication` selects a default scheme. `AddJwtBearer` installs the token handler. `TokenValidationParameters` describes trust, audience and time rules. The middleware assigns the authenticated principal before authorization. In MVC `[Authorize]` requires the configured policy, `[Authorize(Roles = "Admin")]` checks a role, and `[AllowAnonymous]` permits calls without the authorization requirement. A policy can also require a specific validated claim, for example `RequireClaim("permission", "review")`. The algorithm restriction and clock tolerance in the example are teaching choices, not LifeLink configuration. [ASP.NET Core JWT bearer configuration](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0)

## 7. Reading claims and authorizing a resource

```mermaid
flowchart LR
    Incoming["HTTP request with candidate credential"] --> Handler["JWT bearer authentication"]
    Handler -->|Valid| Principal["ClaimsPrincipal in HttpContext"]
    Handler -->|Missing or invalid on protected route| Challenge["401 challenge"]
    Principal --> Policy["Endpoint role or policy"]
    Policy -->|Allowed| Owner["Resource policy in application service"]
    Policy -->|Denied| Forbidden["403 forbidden"]
    Owner -->|Allowed| Result["Return data or commit change"]
    Owner -->|Denied| Scoped["Scoped 403 or 404 by route contract"]
```

An issuer uses the approved account ID and role to build claims. Middleware validates the received token and creates the `ClaimsPrincipal`. `HttpContext.User` provides it to application code. `User.Identity?.IsAuthenticated` reports whether the identity is authenticated. `FindFirst` or `FindFirstValue` looks up a claim, and `IsInRole` checks the configured role-claim type. Inbound claim mapping may map standard names such as `sub` to .NET claim types. Be deliberate so that role policies, owner ID extraction and real-time routing agree.

```csharp
var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier)
    ?? User.FindFirstValue("sub");

if (!int.TryParse(accountId, out var userId))
    return Unauthorized();

var request = await repository.GetByIdAsync(id, cancellationToken);
if (request is null || request.RequesterId != userId)
    return NotFound();

return Ok(request);
```

The generic controller excerpt reads the trusted identity, loads the resource and compares ownership. It hides existence of another owner’s row under this read contract. Real write workflows should enforce ownership when loading or modifying the relevant state. A role is coarse-grained, claims communicate assertions, and resource rules identify what the particular caller may do to the object.

## 8. Actual JWT implementation in LifeLink

| Concern | Source evidence |
| --- | --- |
| Packages | `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.4 in the .NET 10 API. `JwtTokenService` uses `System.IdentityModel.Tokens.Jwt` and `Microsoft.IdentityModel.Tokens` APIs. Infrastructure references `Microsoft.Extensions.Identity.Core` 10.0.4 for password hashing. Using the hasher does not establish a full ASP.NET Core Identity cookie/session stack. [API project](../../LifeLink.Api/LifeLink.Api.csproj), [infrastructure project](../../LifeLink.Infrastructure/LifeLink.Infrastructure.csproj) |
| Configuration | `Program.cs` binds `JwtSettings` from ASP.NET Core configuration, checks for nonblank secret, issuer and audience and positive expiration, and constructs a symmetric key. Source settings use issuer `LifeLink`, audience `LifeLink` and 15 minutes. Configuration can supply a secret through development user secrets or a protected environment setting such as `JwtSettings__SecretKey`. Effective production values were not read or verified. [Startup](../../LifeLink.Api/Program.cs#L236), [settings type](../../LifeLink.Infrastructure/Security/JwtSettings.cs) |
| Credential check | `AuthService.LoginAsync` normalizes email and queries `AuthRepository.GetUserByEmailAsync`. Missing or inactive accounts and invalid passwords return null. `AspNetPasswordHasher.VerifyPassword` delegates to `PasswordHasher<object>.VerifyHashedPassword`. The wrapper accepts any result other than Failed and has no rehash write in this login path. [Application service](../../LifeLink.Application/Services/AuthService.cs#L34), [repository](../../LifeLink.Infrastructure/Repositories/AuthRepository.cs), [hasher](../../LifeLink.Infrastructure/Security/AspNetPasswordHasher.cs) |
| Issue | `AuthController.Login` calls `ITokenService.GenerateAccessToken`. `JwtTokenService` adds subject, email, role and unique `jti` claims, then sets issuer, audience and expiry. It signs with HMAC SHA-256 (HS256) using the configured symmetric key. Explicit `iat` and `nbf` are not set in this constructor path. [Token service](../../LifeLink.Infrastructure/Security/JwtTokenService.cs#L19), [login action](../../LifeLink.Api/Controllers/AuthController.cs#L37) |
| Cookie | The login action sets `LifeLinkAuth` with Secure, HttpOnly, SameSite=Lax and path `/` in the application baseline, and sets cookie expiry from the configured lifetime. It returns a user summary alongside its success message. The token value is carried in the response cookie rather than returned to JavaScript in JSON. [Cookie options](../../LifeLink.Api/Controllers/AuthController.cs#L129) |
| Validate | The default JWT bearer scheme validates issuer, audience, key and lifetime. `ClockSkew = TimeSpan.Zero` and `RoleClaimType = ClaimTypes.Role`. The `OnMessageReceived` event sets token from the auth cookie. When the event does not provide a token, standard bearer-handler header processing can still apply. No custom query-token source is registered. [Bearer config](../../LifeLink.Api/Program.cs#L291) |
| Middleware | Baseline runs HTTPS redirection, routing, credentialed CORS, rate limiting, authentication and authorization, then the dashboard middleware and mapped endpoints as configured. UI route protection is navigation logic. The API policies and services enforce access. [Pipeline](../../LifeLink.Api/Program.cs#L424) |
| Role and record scope | `DonorOnly`, `RequesterOnly` and `AdminOnly` require the named role. Some Admin controllers use `[Authorize(Roles = "Admin")]` directly. Controllers use `sub` or `NameIdentifier` as implemented. Request, invitation, donation and inbox workflows add record rules in services and queries. [Policies](../../LifeLink.Api/Program.cs#L327), [nearby ownership lookup](../../LifeLink.Api/Controllers/BloodRequestsController.cs#L319), [invitation owner check](../../LifeLink.Application/Services/DonorInvitationService.cs#L70) |
| Logout/expiry | `AuthController.Logout` deletes the browser cookie using matching cookie options. `AuthProvider.logout` clears local state in a finally block. Signed copies remain subject to their original token validity. Neither `jti` nor logout is wired to a revocation store. Password reset updates the stored password and consumes the separate recovery credential. It does not revoke existing JWTs. [Logout](../../LifeLink.Api/Controllers/AuthController.cs#L93), [AuthContext](../../LifeLink.Client/src/features/authentication/context/AuthContext.jsx), [password reset update](../../LifeLink.Infrastructure/Repositories/AuthRepository.cs#L69) |

Actual claim list from `JwtTokenService.GenerateAccessToken`. These values are filled from the authenticated account, not submitted as trusted claims by the browser.

```csharp
var claims = new List<Claim>
{
    new(JwtRegisteredClaimNames.Sub, userId.ToString()),
    new(JwtRegisteredClaimNames.Email, email),
    new(ClaimTypes.Role, role),
    new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
};
```

The issuer uses the token’s subject for stable account identity, the role for policy evaluation, and the ID to distinguish issued tokens. The token service adds issuer, audience and expiry when constructing the signed token. The current application has no token-ID lookup or denylist. [JwtTokenService.cs](../../LifeLink.Infrastructure/Security/JwtTokenService.cs#L19)

### Route and permission map

| Scope | Representative routes and guards |
| --- | --- |
| Explicit anonymous | `POST /api/auth/login`, requester registration, forgot/reset password, and `POST /api/chatbot/message` use `[AllowAnonymous]`. The login, requester registration and recovery routes have named rate limits in addition to the global setup |
| No authorization attribute in the baseline | `POST /api/auth/logout`, `GET /api/cities`, and donor registration and lookup (`POST /api/donors` and `GET /api/donors/{id}`). These are public in the inspected baseline without a fallback authorization policy |
| Any authenticated account | `GET /api/auth/me`, inbox routes and notification hub. The request-detail route starts with authentication and the service decides which request is visible to the caller |
| Requester | Request creation, nearby discovery, invitation creation/cancellation, requester confirmation and draft extraction |
| Donor | Open requests, own responses, own availability, responding to invitations, donor confirmation and AI assistant |
| Admin | Verification, rejection, reviewed donor list, dashboard statistics, city creation and `/hangfire` dashboard access through a dashboard-specific authorization filter |

[Controllers](../../LifeLink.Api/Controllers/), [dashboard role check](../../LifeLink.Api/Authorization/HangfireDashboardAuthorizationFilter.cs), [reviewed-donors tests](../../LifeLink.Tests/Api/ReviewedDonorsTests.cs#L124)

## 9. What happens when a user logs in?

1. `LoginPage` renders `LoginForm`. Its `handleSubmit` calls `useAuth().login` with credentials. `AuthProvider.login` delegates to `authService.login`, posting to `/api/Auth/login` through the credentialed Axios client. React uses the returned role to choose a dashboard route.
2. `AuthController.Login` accepts the DTO on an anonymous-access endpoint with `LoginPolicy`, builds `LoginCommand` and awaits `IAuthService.LoginAsync`. `AuthService` trims/lowercases the email, looks up the user in SQL Server through `AuthRepository`, checks activity and verifies the stored hash.
3. On success `JwtTokenService.GenerateAccessToken` issues the claims-bearing signed JWT. The action writes the configured cookie and returns profile data. Browser and React state are separate: the browser retains the cookie, while `AuthProvider` stores user metadata and `isAuthenticated` in memory.
4. On refresh `AuthProvider` calls `authService.getCurrentUser`, which reads `/api/Auth/me`. The endpoint obtains ID, email and role from the principal. It does not reload the user profile from SQL Server on that read.
5. The browser attaches its eligible cookie to protected HTTP calls. `AddJwtBearer` extracts and validates it. On success authentication sets the principal, then authorization evaluates endpoint requirements. `ProtectedRoute` uses React state to route or show a loading spinner. Application authorization remains server-enforced.
6. A role-authorized requester searching nearby donors is still scoped to their request. `BloodRequestsController.GetNearbyDonors` reads claims and calls `BloodRequestService.GetBloodRequestByIdAsync` with requester identity and role. A missing or inaccessible row yields 404. A write action such as `CreateInvitation` catches the ownership exception and returns `Forbid()`.

[Login form](../../LifeLink.Client/src/features/authentication/components/LoginForm.jsx#L21), [client auth service](../../LifeLink.Client/src/features/authentication/services/authService.js), [route guard](../../LifeLink.Client/src/routes/ProtectedRoute.jsx), [user lookup](../../LifeLink.Application/Services/BloodRequestService.cs#L174), [invitation HTTP mapping](../../LifeLink.Api/Controllers/DonorInvitationsController.cs#L32)

```mermaid
sequenceDiagram
    actor U as User
    participant R as LoginForm and AuthProvider
    participant B as Browser and Axios
    participant C as AuthController
    participant S as AuthService
    participant D as SQL Server
    participant T as JwtTokenService
    participant P as API middleware and protected action
    U->>R: Submit login
    R->>B: Send credentials through auth service
    B->>C: POST auth login
    C->>S: Validate LoginCommand
    S->>D: Read account via AuthRepository
    D-->>S: User and stored password hash
    S->>S: Verify activity and password hash
    S-->>C: Return authenticated account data
    C->>T: Generate access token
    T-->>C: Signed JWT
    C-->>B: Set HttpOnly cookie and return user summary
    B-->>R: Supply profile data to React state
    B->>P: Protected API request with eligible cookie
    P->>P: Validate token and apply policy and record checks
    P-->>B: Authorized response or challenge
```

| Situation | Result in the inspected paths |
| --- | --- |
| Invalid login, missing account or inactive user | Login action sends 401 with its common invalid-email/password message. MVC input problems and rate limiting can yield other statuses before the action |
| No token on a protected endpoint | JWT bearer challenges with 401. An anonymous endpoint may accept the same request |
| Malformed token, expired token, invalid signature, wrong issuer or wrong audience | Token validation fails and a protected endpoint challenges. Do not assume every 401 carries a custom response body |
| Signed-in user fails API policy | Usually 403. It does not express session expiry, so the Axios handler does not clear auth solely for 403 |
| Valid role, another owner’s resource | Read example returns 404 for an inaccessible request. Write example returns 403 for forbidden invitation creation |
| 401 in React | `apiClient` emits `auth:unauthorized` except for login. `AuthProvider` clears its in-memory auth state and its effects disconnect notifications. The interceptor also normalizes the API error for the caller |
| Cookie deleted or expired | Subsequent browser requests lack a usable credential. Session discovery/next protected call can fail. There is no automatic refresh-token exchange |

[API interceptor](../../LifeLink.Client/src/core/api/apiClient.js), [auth effects](../../LifeLink.Client/src/features/authentication/context/AuthContext.jsx)

## 10. JWT and SignalR

SignalR needs the account identity to authorize connection and route private events. The client builds the connection with `withCredentials: true`. The browser attaches eligible `LifeLinkAuth` cookies. The server’s bearer handler obtains the token through the same event used for REST.

Actual excerpt from `Program.cs`.

```csharp
options.Events = new JwtBearerEvents
{
    OnMessageReceived = context =>
    {
        context.Token =
            context.Request.Cookies["LifeLinkAuth"];

        return Task.CompletedTask;
    }
};
```

The callback sets the candidate token. It does not parse claims or trust the token itself. Normal validation follows. `NotificationHub` requires authentication and its group name comes from `Context.UserIdentifier`. In the default SignalR implementation the identifier uses `ClaimTypes.NameIdentifier`, populated from the mapped JWT subject with these settings. Reconnect creates a new opportunity to authenticate. LifeLink does not configure `CloseOnAuthenticationExpiration` for already-established connections. Do not infer immediate WebSocket closure at `exp` from HTTP token validation alone. [Hub](../../LifeLink.Api/Hubs/NotificationHub.cs), [SignalR guide](05-SIGNALR-REALTIME-COMMUNICATION-LEARNING-GUIDE.md), [SignalR authentication and expiry](https://learn.microsoft.com/aspnet/core/signalr/authn-and-authz?view=aspnetcore-10.0)

An alternative bearer-client design returns the credential from `accessTokenFactory`. Some browser transports carry it in a query string due to header restrictions. Then the server should restrict extraction to the intended hub and redact credential-bearing URLs. LifeLink’s inspected code neither configures that factory nor extracts from query strings.

## 11. Security practices and verified boundaries

| Practice | LifeLink boundary |
| --- | --- |
| HTTPS and Secure cookies | Baseline redirects HTTP and sets Secure. External TLS termination, browser policies and hosted cookie behavior remain deployment concerns |
| Key protection | Configuration binding and development secret-provider support are present. Store key material in an authorized secret manager or protected configuration. Active key strength, rotation and production secret storage were not inspected |
| Cookie vs JavaScript storage | HttpOnly prevents ordinary JavaScript from reading the cookie. XSS can still make requests as the user through the page, so output safety and script controls remain necessary |
| CSRF | Browser cookies may be attached automatically. SameSite=Lax on the baseline limits common cross-site send patterns. The deployment ref uses SameSite=None with Secure, same-origin proxy rewrites and explicit Origin/Referer checks for state-changing methods. The origin middleware can return 403 before an action runs. CORS and origin checking solve different parts of the browser boundary |
| Token lifetime and replay | Source config uses 15 minutes. Zero skew relies on correct clocks. A bearer credential could be replayed until expiry if disclosed. Logout removes the local cookie. This code has no token rotation or revocation registry |
| Claims and resource rules | Issuer, audience, role and lifetime are checked and request/inbox operations scope by ownership. JWT payload claims are readable. Keep them short and minimize personal data. Existing claims may become stale if database roles or activity change |
| Defense in depth | Global and endpoint-specific rate limiting cover relevant authentication paths. A synthetically authenticated test proves its controller policy behavior, not complete production cookie/token interoperability |

[Application security audit](../archive/SECURITY_AND_PERFORMANCE.md), [deployment configuration evidence](../archive/DEVOPS_AND_DEPLOYMENT.md), [JWT security guidance](https://www.rfc-editor.org/rfc/rfc8725.html), [ASP.NET Core antiforgery guidance](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0)

Branch details are reproducible through `git show deployment/azure-vercel:LifeLink.Api/Program.cs`, the deployment ref’s `AuthController.cs` and `LifeLink.Client/vercel.json`. The Origin/Referer check covers POST/PUT/PATCH/DELETE. When neither header is valid it rejects a production request or a request with the auth cookie. Existing client and proxy behavior needs verification before concluding that every admissible client works in production.

## 12. Advantages, drawbacks and alternatives

| Choice | What it provides | Trade-off |
| --- | --- | --- |
| Signed JWT | Structured self-contained identity claims and local API validation | Larger credential, role staleness, key management and expiry/revocation design |
| Cookie as transport | Browser-managed credential attachment, with Secure, HttpOnly and SameSite attributes | Browser scope and CSRF considerations. It can transport either a JWT or a different credential |
| ASP.NET Core Identity cookie | Framework integration for account flows and protected auth tickets, with options for security-stamp checks | More account framework configuration and shared Data Protection concerns when scaled |
| Opaque access token or session ID | Server/introspection endpoint controls current credential status | Lookup dependency, caching and availability trade-offs |
| OAuth 2.0 | Delegated authorization framework for obtaining access tokens | Requires an authorization server and a suitable flow. Access tokens may be opaque or JWTs |
| OpenID Connect | Identity layer atop OAuth 2.0 with authentication and identity claims | Adds provider trust, discovery, session and protocol integration decisions |

JWT is a token format. OAuth 2.0 defines authorization roles, flows and access. OIDC adds a standardized authentication layer. LifeLink implements first-party credential login and JWT authentication in its own API. Provider-mediated OAuth/OIDC, refresh and introspection flows were not identified in the implementation.

## 13. Interview preparation

### Beginner

1. **What is authentication?** It establishes the caller’s identity using a credential the system can validate. A password login and a later signed-token check establish identity at different points.
2. **What is authorization?** It decides what an identified caller may do. An authenticated Donor can still be denied by an Admin-only route.
3. **What is an identity?** It is the account or actor represented to the system. A stable user ID is generally more suitable for ownership checks than a display name.
4. **What is a ClaimsPrincipal?** It is .NET’s representation of the current caller, wrapping identities and their claims. ASP.NET Core makes it available as HttpContext.User.
5. **What is a claim?** It is a named assertion associated with an identity, such as subject or role. Trust depends on a validated issuer and appropriate use of the claim.
6. **What is a role?** It is a named category such as Requester. A role claim is one way to convey that membership to an authorization policy.
7. **What is a permission?** It is authority to perform an action under a defined policy. Being a requester and owning the specific request are distinct checks.
8. **What is a JWT?** It is a compact JSON Web Token used to carry claims. It can be signed and, in a separate form, encrypted.
9. **What are the three parts of a signed compact JWT?** The encoded header, encoded claims payload and encoded signature appear separated by dots. Verification binds the header and payload to a trusted signing credential.
10. **What is Base64Url?** It encodes bytes using a URL-friendly alphabet. It makes data convenient to transport but does not conceal it.
11. **Is a signed JWT encrypted?** Its claims are usually readable. Signing protects integrity and origin, while encryption is a separate confidentiality mechanism.
12. **What is token integrity?** It means the service can verify that the relevant data is the data the issuer authenticated. The receiving system must still check that the token is intended for it.
13. **What is an access token?** It is the credential used to call a protected API. The API uses validation and policies to decide whether to accept the operation.
14. **What is a refresh token?** It is a credential used to obtain new access tokens from an authorization service. It has its own storage and revocation requirements.
15. **What is token expiration?** It ends the token’s acceptance window. An expired credential generally produces a 401 on authenticated API routes.
16. **What is a bearer credential?** Possession can authorize its presentation, subject to validation. Protect it in transit and storage because the receiver ordinarily does not need a separate proof of possession.
17. **What is stateless validation?** The API can validate a self-contained token without looking up a session record every time. Business access checks can still involve database state.
18. **What does a cookie do?** It carries data the browser stores and sends under specified rules. It can hold a session identifier or a token depending on the application.
19. **What is HttpOnly?** It prevents normal JavaScript reads of the cookie. The browser can still attach it to eligible requests, including requests initiated by page script.
20. **Why does a protected endpoint require HTTPS?** TLS protects credentials and request content from disclosure in transit. Token signing by itself does not hide the credential from a network observer.

### Intermediate

1. **How does ASP.NET Core validate a JWT?** The bearer handler extracts a candidate token and validates its trusted key, issuer, audience and lifetime using configured rules. It makes the resulting principal available to authorization.
2. **Why validate the issuer?** The API must accept assertions only from its configured trust source. An issuer string is useful only in combination with trusted verification and policy.
3. **Why validate the audience?** An authentic token created for a different service may carry inappropriate permissions or scope. Audience validation limits acceptance to the intended receiver.
4. **What are sub and jti?** Subject identifies the account within an issuer. Token ID identifies an issued token and is useful for correlation or revocation if stored and checked.
5. **What do exp, nbf and iat represent?** Expiration ends the validity window, not-before sets the earliest acceptance time, and issued-at records issuance time. Validation behavior depends on configured policy and supplied claims.
6. **Why configure clock skew?** It tolerates modest clock differences among hosts. It also changes the effective acceptance window, so align the setting with clock health and security requirements.
7. **What is the difference between HMAC and RSA signatures?** HMAC uses the same secret on both sides. RSA signing uses a private key for issuance and a public verification key that does not grant issuance authority.
8. **Where should signing keys be stored?** In protected runtime configuration or a secret system with authorized access and rotation procedures. Keep key values out of source, frontend code and logs.
9. **How do AddAuthentication and AddAuthorization differ?** The former selects and configures how credentials create identity. The latter registers requirements that decide what that identity is allowed to do.
10. **What do Authorize and AllowAnonymous do?** Authorize applies a configured requirement to the endpoint. AllowAnonymous permits access without that requirement and does not make server state changes automatically safe.
11. **Why do role checks need ownership checks too?** A role applies broadly to an account category. Ownership determines whether that particular user can read or modify the selected record.
12. **When should 401 and 403 differ?** A protected route typically challenges unauthenticated or invalid credentials with 401. It returns 403 when the authenticated principal fails policy. Scoped reads may deliberately use 404 for inaccessible records.
13. **What is inbound claim mapping?** It translates token claim names into .NET claim types where configured. The token writer, policy configuration and hub user-ID logic must agree on the resulting names.
14. **What does Secure add to a cookie?** It restricts transmission to secure contexts according to browser rules. Use HTTPS and verify behavior through your actual reverse proxy.
15. **What does SameSite help with?** It governs sending cookies in cross-site contexts. This can reduce exposure to CSRF, but a complete design depends on site boundaries and endpoints.
16. **How are XSS and CSRF different?** XSS runs unauthorized page script in an application origin. CSRF causes the browser to submit a cross-site request using automatically attached credentials. Mitigations differ.
17. **How do secure cookies change frontend auth code?** The browser manages token attachment, so JavaScript can keep only user metadata. The app uses a session discovery endpoint on reload to confirm the current identity.
18. **How do you authenticate a SignalR connection?** Authenticate its setup request with credentials supported by that transport. The authenticated principal can then supply the user identifier for message routing.
19. **What does accessTokenFactory do?** It retrieves a bearer token for a configured SignalR client request. Cookie-backed LifeLink does not need it to give JavaScript direct token access.
20. **How is logout different from revocation?** Logout can remove a credential from one browser. Revocation tells the server to reject that credential independent of which client presents it.

### Advanced

1. **How does refresh-token rotation work?** The authorization service consumes the current refresh credential and replaces it with a newly issued one. Record reuse or unexpected concurrency and apply an explicit session-family policy.
2. **How would you handle concurrent refresh requests?** Use a conditional update or transaction so only one credential replacement commits. Decide how duplicate legitimate submissions are distinguished from reuse and test each outcome.
3. **How can JWT revocation be implemented?** Add an active session or denylist check, or use short lifetimes and introspection where suitable. Immediate invalidation introduces state and availability considerations.
4. **Why is jti insufficient for revocation?** It names a token, but validation does not know whether it was revoked without a policy or storage lookup. Use it as a key in a deliberate lifecycle design.
5. **How would you handle role changes during a token lifetime?** Choose the tolerated staleness and make critical actions check current authority. For immediate enforcement, integrate token/session invalidation or a permission state/version check.
6. **How would you rotate a signing key?** Prepare verifiers to trust a bounded overlap of authorized keys, roll issuance to the new key and retire the old one after an appropriate validity window. Separate emergency invalidation from ordinary rotation.
7. **Why restrict expected algorithms?** The validator needs an explicit trust model independent of untrusted token headers. Use established libraries and configure the expected key type and allowed algorithms for the protocol.
8. **How should a service check a token for two APIs?** Use an explicit audience and issuer contract for each API, with validators that reject tokens outside their intended scope. Do not trust a token just because the signature validates.
9. **When are opaque tokens preferable?** They can be appropriate when a service needs current token status centrally rather than embedded role data. The trade-off is lookup latency, caching policy and availability.
10. **How do OAuth 2.0 and JWT differ?** OAuth 2.0 describes obtaining and using delegated access. JWT is one possible token representation and does not establish an authorization protocol by itself.
11. **Why does OIDC distinguish ID tokens from access tokens?** ID tokens communicate authentication to a client, while access tokens authorize protected-resource calls. Validators use different intended audiences and purposes.
12. **What should a security test matrix cover?** Use synthetic identity, allowed and disallowed roles, record ownership, token lifetimes and malformed or invalid credentials in an isolated environment. Verify status codes and that denied operations have no side effects.
13. **Why can an existing WebSocket outlive access-token expiry?** Authentication usually establishes a principal when the connection opens. Closing on expiration, refreshing credentials or reconnecting are separate behaviors that should be verified.
14. **How should credential-bearing URLs be handled?** Avoid them where the client model permits and limit extraction to the intended route when a transport needs them. Protect logs and proxies from retaining secrets.
15. **What does a same-origin proxy change?** Browser requests appear local to the frontend origin while the proxy forwards them to the actual API. Verify cookies, forwarded headers, TLS and the hub transport end to end.
16. **Why is CORS not a complete CSRF control?** CORS governs which browser origins can read or use cross-origin fetch responses under its rules. State-changing cookie-authenticated requests still need appropriate cookie and request-origin or antiforgery controls.
17. **How do you scope alert delivery and API access together?** Use a stable validated account ID for group membership and enforce the same scoping at database reads and writes. Group membership is a delivery optimization, not an API permission.
18. **What is the relationship between hash verification and JWT signing?** Credential verification checks the stored password representation at login. Signing then authenticates the issuer’s claims for future requests using a separate key and purpose.
19. **How do you diagnose a 401 after a login response?** In a controlled environment verify whether the browser accepted and attaches the cookie, then inspect sanitized validation diagnostics for issuer, audience and expiry. A login success response does not prove the next request has a usable credential.
20. **How would you test a production-like browser session?** Use synthetic accounts and the intended HTTPS origins and proxy. Verify login, refresh, expiry, logout and real-time reconnect, without logging token values.

### LifeLink scenarios

1. **Where are JWT settings read?** Program.cs binds the JwtSettings configuration section. JwtTokenService reads the same typed settings and startup builds the verifier configuration.
2. **How long does the checked-in access token last?** The baseline specifies 15 minutes and the auth cookie is issued with a matching configured lifetime. Effective deployment values can differ.
3. **Which signing algorithm does LifeLink issue with?** JwtTokenService uses HMAC SHA-256 through the standard library with a configured symmetric key. The verifier is configured with that same trust material.
4. **What claims does the issued token carry?** The service adds sub, email, role and jti, and sets issuer, audience and expiry. It does not explicitly set iat or nbf in that method.
5. **Where are credentials verified?** AuthService.LoginAsync gets the active user through AuthRepository and calls AspNetPasswordHasher to verify the stored hash. Invalid credentials return a common 401 response at the controller.
6. **Does React store the token in localStorage?** No token storage in localStorage is used by this flow. The login action sends an HttpOnly cookie and React stores the returned user summary and authentication state in context.
7. **How does session discovery work after browser refresh?** AuthProvider calls authService.getCurrentUser, which requests /api/Auth/me with browser credentials. The endpoint returns claims-derived identity data after authentication.
8. **How does the API read the cookie?** JwtBearerEvents.OnMessageReceived sets the candidate token from LifeLinkAuth. JWT validation is still performed after that extraction.
9. **How are user IDs read in controllers?** Protected actions use claims such as sub and NameIdentifier, depending on the controller. They pass the authenticated account ID into service and repository scope checks.
10. **What does a 401 from an ordinary API call do in React?** The Axios interceptor dispatches auth:unauthorized and normalizes the error. AuthProvider clears authentication state and its lifecycle effects disconnect the notification client.
11. **Why is login’s 401 handled differently?** Failed credentials should be displayed on the login form. The interceptor excludes login from the session-loss event while still returning the error to the caller.
12. **What happens when a requester reads someone else’s nearby candidates?** The nearby action scopes the request lookup to the authenticated requester. An inaccessible request produces the same 404 as a missing request.
13. **Can logout revoke an already issued token?** Cookie deletion removes it from that browser’s normal request handling. No server-side revocation check is implemented for other valid copies.
14. **Does the password-reset token renew the session?** No. It is a different recovery credential that authorizes a conditional password update and is consumed on use. LifeLink has no access-token renewal through a refresh endpoint.
15. **How does authentication reach the notification group?** The browser sends the JWT cookie when connecting, middleware creates the principal, and NotificationHub uses the default user identifier to join user_{userId}. The publisher uses the same account ID when targeting the group.

### Two-minute interview explanation

LifeLink validates a normalized email and password through its authentication service and reads the active account from SQL Server. The password check uses the ASP.NET Core password hasher. The controller then uses a token service to create an HS256 JWT with account, email, role, token ID, issuer, audience and expiry. It returns the JWT in a Secure HttpOnly cookie and sends only the user summary to React.

On later API calls, JWT bearer middleware gets the token from the cookie, validates it and builds the principal. Role policies gate actions and application code adds ownership checks. React uses the protected me endpoint after refresh and clears state on non-login 401s. SignalR authenticates using the same cookie, then joins a per-account group. Logout deletes the cookie. I would describe refresh, revocation, immediate socket expiry and production browser behavior as separate concerns that are not established by the source.

### Login-to-API flow to recall

Login form → credentialed Axios → AuthController → normalized database lookup → hash verification → token issue → Secure HttpOnly cookie → protected request → JWT bearer validation → role policy → owner-scoped service → response.

Key limits are claim staleness during the access-token lifetime, no refresh or revocation registry, and branch-dependent browser cookie/origin rules. The prior reviewed-donor test uses synthetic authentication. It cannot establish production JWT behavior.

## Glossary

- **JWT** — JSON Web Token.
- **ClaimsPrincipal** — .NET object holding identities and their claims.
- **Issuer/audience** — Source of token assertions and intended recipient.
- **Bearer credential** — Credential used by whoever presents it, subject to validation.
- **Clock skew** — Time tolerance used in validity checks.
- **HttpOnly/Secure/SameSite** — Cookie controls for JavaScript reading, secure transmission and cross-site behavior.
- **Revocation** — Withdrawing a previously issued credential before its original expiration.

## Revision checklist

- [ ] Explain authentication, role authorization and ownership as separate checks.
- [ ] Identify header, payload, signature and the limits of Base64Url.
- [ ] Trace LifeLink’s credential check, token generation and cookie validation.
- [ ] Explain when the API returns 401, 403 or a scoped 404.
- [ ] Trace SignalR authentication through cookie and principal to group membership.
- [ ] Explain access-token expiry, logout, refresh and revocation without claiming unimplemented features.
