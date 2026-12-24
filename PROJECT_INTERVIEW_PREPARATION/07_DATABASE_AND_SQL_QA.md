# DATABASE AND SQL

<a id="q07-1"></a>

## Q07-1

### Question

How is the database organized around donors and requests?

### Difficulty

Intermediate

### Concept

Normalized relationships capture ownership and participation independently.

### Detailed Answer

Users anchor identity and optional donor profiles. Requests belong to a requester and city. Responses, invitations and donations connect a request to a donor profile. Notifications link a recipient and optionally a request.

### Project Implementation

LifeLinkDbContext maps nine application entity types and explicit relations including unique request/donor pairs.

### Source Code Reference

[LifeLink.Infrastructure/Data/LifeLinkDbContext.cs](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs) · [LifeLink.Infrastructure/Data/LifeLinkDbContext.cs](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs#L139)

### Why This Approach?

Separate tables make differing lifecycle rules queryable and enforceable.

### Alternatives

A single event table supports history but needs projections and more reconstruction logic.

### Real-World Scenario

The same donor can appear once per request in each distinct participation record type.

### Follow-up Questions

What about Hangfire?

Its schema is a separate infrastructure concern stored through the same configured SQL connection.

### Interview-Ready Answer

The model connects identity, requests and participation with explicit foreign keys and uniqueness rules.

---

<a id="q07-2"></a>

## Q07-2

### Question

What does the nearby donor query push down to SQL Server?

### Difficulty

Advanced

### Concept

Query translation keeps filtering, sorting and paging close to indexed data.

### Detailed Answer

The query applies eligible blood groups, availability, verification, cooldown and geography distance. It orders by distance with a deterministic secondary key and returns a bounded projection. SQL geography measures distances in metres, while the API exposes kilometres.

### Project Implementation

DonorService validates radius and paging. DonorRepository.GetNearbyDonorsAsync queries NetTopologySuite geography points.

### Source Code Reference

[LifeLink.Application/Services/DonorService.cs](../LifeLink.Application/Services/DonorService.cs#L215) · [LifeLink.Infrastructure/Repositories/DonorRepository.cs](../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L308) · [LifeLink.Infrastructure/Data/LifeLinkDbContext.cs](../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs)

### Why This Approach?

The API avoids loading and sorting a full candidate population in memory.

### Alternatives

A separate spatial search store can serve larger read traffic with synchronization trade-offs.

### Real-World Scenario

A city has thousands of donors and the requester only sees the nearest ten.

### Follow-up Questions

Does declaring a location index prove its use?

Check SQL catalog and actual execution plan.

### Interview-Ready Answer

I’d describe SQL-side matching and paging, then use representative plans to verify the physical access path.
