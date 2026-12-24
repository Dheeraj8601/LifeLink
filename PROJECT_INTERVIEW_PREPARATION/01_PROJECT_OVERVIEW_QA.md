# PROJECT OVERVIEW

<a id="q01-1"></a>

## Q01-1

### Question

What is LifeLink and how would you introduce it?

### Difficulty

Beginner

### Concept

A product overview identifies users, the job they need done, and the system boundary.

### Detailed Answer

A requester enters a location, urgency and unit requirement. Verified donors can participate through open responses or targeted invitations. Administrators manage verification and catalog data, and completed donations drive visible progress.

### Project Implementation

React role routes and ASP.NET Core endpoints cover the three user journeys. SQL holds requests, participation and donation records.

### Source Code Reference

[README.md](../README.md) · [LifeLink.Client/src/routes/AppRoutes.jsx](../LifeLink.Client/src/routes/AppRoutes.jsx) · [LifeLink.Api/Controllers/BloodRequestsController.cs](../LifeLink.Api/Controllers/BloodRequestsController.cs) · [LifeLink.Api/Controllers/DonationsController.cs](../LifeLink.Api/Controllers/DonationsController.cs)

### Why This Approach?

Separating users and outcomes gives the listener a frame for the state model.

### Alternatives

A bulletin board would be simpler but would lose verification and confirmed fulfillment.

### Real-World Scenario

A requester can see progress after confirmations arrive.

### Follow-up Questions

Which feature would you elaborate on first?

Explain the separation between accepted intent and completed donations.

### Interview-Ready Answer

LifeLink is a blood-request coordination app. It matches nearby donors and tracks participation through confirmed fulfillment.

---

<a id="q01-2"></a>

## Q01-2

### Question

What evidence supports calling this a full-stack project?

### Difficulty

Beginner

### Concept

A vertical slice connects UI, transport, business logic and persistence.

### Detailed Answer

A requester can use a browser flow to create a request. The client sends a credentialed request, the API authenticates and validates it, and an application service creates and stores the domain state. The UI can later refresh progress from API data and notifications.

### Project Implementation

CreateBloodRequestPage calls the blood-request client. BloodRequestsController delegates to BloodRequestService and BloodRequestRepository.

### Source Code Reference

[LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx](../LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx) · [LifeLink.Client/src/core/api/apiClient.js](../LifeLink.Client/src/core/api/apiClient.js) · [LifeLink.Api/Controllers/BloodRequestsController.cs](../LifeLink.Api/Controllers/BloodRequestsController.cs) · [LifeLink.Application/Services/BloodRequestService.cs](../LifeLink.Application/Services/BloodRequestService.cs) · [LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs](../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs)

### Why This Approach?

A real user path proves integration between independently testable layers.

### Alternatives

Client-only prototyping helps test interaction, while a vertical slice also exercises server contracts.

### Real-World Scenario

Trace a broken request form through the network panel and controller.

### Follow-up Questions

Where do you see product adoption?

Repository scope gives implementation evidence. Adoption requires telemetry.

### Interview-Ready Answer

I can show a working request path from React through authorization and business rules to SQL Server.
