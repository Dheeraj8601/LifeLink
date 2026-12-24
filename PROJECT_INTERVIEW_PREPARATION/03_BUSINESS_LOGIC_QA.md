# BUSINESS LOGIC

<a id="q03-1"></a>

## Q03-1

### Question

Why are responses and donations separate entities?

### Difficulty

Advanced

### Concept

State machines represent different events and validity rules.

### Detailed Answer

A response records intent and its disposition. A donation records accepted participation moving through confirmation or dispute. Confirmed donation count drives request fulfillment and a successful requester confirmation can update donor cooldown in the same unit of work.

### Project Implementation

RequestResponseService updates acceptance. DonationService checks participation and applies completion rules. BloodRequest tracks progress.

### Source Code Reference

[LifeLink.Application/Services/RequestResponseService.cs](../LifeLink.Application/Services/RequestResponseService.cs) · [LifeLink.Application/Services/DonationService.cs](../LifeLink.Application/Services/DonationService.cs#L163) · [LifeLink.Domain/Entities/BloodRequest.cs](../LifeLink.Domain/Entities/BloodRequest.cs) · [LifeLink.Domain/Entities/Donation.cs](../LifeLink.Domain/Entities/Donation.cs)

### Why This Approach?

Different lifecycles and audit meaning justify separate models.

### Alternatives

One aggregate table would simplify joins but make independent rules and state validity harder to express.

### Real-World Scenario

An owner accepts a donor and the request still needs units until the donation is confirmed.

### Follow-up Questions

Can an accepted invitation qualify?

The donation repository checks accepted participation across the relevant paths.

### Interview-Ready Answer

I separate expected participation from actual completion and count confirmed donations toward fulfillment.

---

<a id="q03-2"></a>

## Q03-2

### Question

How do request expiration and reopening interact?

### Difficulty

Advanced

### Concept

Time-based validity and workflow restoration require the same domain invariants.

### Detailed Answer

A request becomes ineligible after expiry. Reopening checks ownership, existing state and confirmed donation progress before refreshing its lifecycle. Recurring jobs process expiration, and guards on actions cover the gap before a job runs.

### Project Implementation

BloodRequestService.ReopenBloodRequestAsync coordinates persistence and scheduling. BloodRequestExpirationJob processes time windows.

### Source Code Reference

[LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs#L453) · [LifeLink.Domain/Entities/BloodRequest.cs](../LifeLink.Domain/Entities/BloodRequest.cs) · [LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs](../LifeLink.Api/BackgroundJobs/BloodRequestExpirationJob.cs)

### Why This Approach?

Business validity should survive scheduling lag and worker outages.

### Alternatives

A computed-only expiry can simplify writes but needs a dedicated strategy for reminders and state transitions.

### Real-World Scenario

A partially filled request expires overnight. Reopening preserves confirmed progress.

### Follow-up Questions

Can any caller reopen it?

The endpoint uses requester authorization and the service checks ownership.

### Interview-Ready Answer

Reopen changes the request window while retaining confirmed progress and applying ownership and state checks.
