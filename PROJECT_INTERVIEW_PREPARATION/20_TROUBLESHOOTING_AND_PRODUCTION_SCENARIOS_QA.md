# TROUBLESHOOTING AND PRODUCTION SCENARIOS

<a id="q20-1"></a>

## Q20-1

### Question

How would you investigate login success followed by a dashboard 401?

### Difficulty

Advanced

### Concept

A successful sign-in response and an authenticated subsequent request are different observations.

### Detailed Answer

Inspect cookie attributes and whether the browser actually sent the cookie on the next call. Compare request origin, build-time URL, proxy rewrites and API token validation. Use test accounts and omit cookie values from diagnostics.

### Project Implementation

Develop uses localhost and SameSite=Lax. The deployment branch changed to relative paths through Vercel and has a different cookie configuration.

### Source Code Reference

[LifeLink.Api/Controllers/AuthController.cs](../LifeLink.Api/Controllers/AuthController.cs#L93) · [LifeLink.Client/src/core/api/apiClient.js](../LifeLink.Client/src/core/api/apiClient.js) · [LifeLink.Client/src/core/signalr/notificationService.js](../LifeLink.Client/src/core/signalr/notificationService.js) · [archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md)

### Why This Approach?

The network trace can localize the failure to browser delivery, proxying or server validation.

### Alternatives

Direct cross-site API calls can be simpler to configure but depend on browser cookie policy. A single origin avoids that browser relationship.

### Real-World Scenario

Development login works while an alternate browser fails on the hosted SPA.

### Follow-up Questions

How would you separate expired token from absent cookie?

Examine whether the cookie was sent and check server authentication diagnostics without logging credentials.

### Interview-Ready Answer

I’d trace cookie delivery and origin through the browser and proxy, then check token validation on the API.

---

<a id="q20-2"></a>

## Q20-2

### Question

How would you debug an incorrect request fulfillment count?

### Difficulty

Advanced

### Concept

Materialized state and its contributing records should obey inspectable invariants.

### Detailed Answer

Compare confirmed donations with the requested unit count and reported domain status using authorized read-only queries. Trace pending/disputed records and the transaction that recalculates the status. Reproduce with synthetic records if real production data is sensitive.

### Project Implementation

DonationService updates confirmation, counts confirmed donations and persists the request and cooldown changes. BloodRequestService maps progress.

### Source Code Reference

[LifeLink.Application/Services/DonationService.cs](../LifeLink.Application/Services/DonationService.cs#L163) · [LifeLink.Infrastructure/Repositories/DonationRepository.cs](../LifeLink.Infrastructure/Repositories/DonationRepository.cs) · [LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L536) · [LifeLink.Domain/Entities/BloodRequest.cs](../LifeLink.Domain/Entities/BloodRequest.cs)

### Why This Approach?

Tracing the authoritative count before editing data preserves the observable failure and helps identify where state diverged.

### Alternatives

A consistency repair job can fix drift after diagnosis, but needs idempotency and an audit trail.

### Real-World Scenario

UI shows partial progress while several donor confirmations are awaiting owner action.

### Follow-up Questions

Which records qualify toward fulfillment?

Requester-confirmed donations contribute. Acceptance alone represents commitment.

### Interview-Ready Answer

I compare the displayed progress with confirmed donation records and the transaction that updates request state.
