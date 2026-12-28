# Understanding Geospatial Queries in .NET — NetTopologySuite and SQL Server Geography

**Reading path.** Learn what the coordinates mean, follow one distance query across the .NET–SQL boundary, then trace the requester and invitation screens. The LifeLink references are to the application baseline inherited from develop `09c5fd5`. Migration and Azure schema references explicitly identify deployment ref `68fbf55`.

## 1. Geospatial fundamentals

**Geospatial data** describes where something is or what area it occupies. In LifeLink the location of a donor and the location where blood is needed are two data points. A **coordinate** is a number describing position along an axis. A **coordinate system** defines the axes, units, and reference surface so that two numbers have a reproducible meaning.

| Concept | Meaning | Example |
| --- | --- | --- |
| Latitude | Angular position north or south of the equator, from −90° to +90° | 12.91° N is 12.91 |
| Longitude | Angular position east or west of the prime meridian, conventionally −180° to +180° | 74.86° E is 74.86 |
| Geographic coordinate system | Locates positions on an Earth reference surface using angles | WGS 84 longitude and latitude |
| Projected coordinate system | Maps the curved Earth to a plane using linear units, with distortion that varies by projection | A suitable local projection uses meters within its intended region |
| SRID | Numeric identifier for the spatial reference system | 4326 identifies WGS 84 geographic coordinates. Assigning the ID labels values. Reprojection changes values |
| Point | A single location | A hospital entrance |
| LineString | Ordered vertices joined by segments | A road centerline |
| Polygon | An enclosed area with an exterior ring and optional holes | A service district excluding a lake |
| MultiPolygon | A collection of polygon areas | A service region made of separate islands |

**Geometry** has two meanings in this stack. In NTS it is the common base type for spatial shapes. In SQL Server `geometry` is the planar spatial data type. SQL Server `geography` models shapes on a curved Earth reference surface. The same numbers may be represented by either type, but their distance semantics differ.

Suppose a request point is latitude 12.91, longitude 74.86, and a donor point is latitude 13.34, longitude 74.75. Subtracting the numbers gives angular differences. A degree of longitude has its largest ground length near the equator and shrinks toward the poles. A 20 km radius is a distance on Earth. Road travel time is a separate question requiring a road network, traffic information, or both.

The **Haversine formula** estimates great-circle distance on a sphere. Convert degrees to radians, compute `a = sin²(Δlat/2) + cos(lat1) cos(lat2) sin²(Δlon/2)`, then compute `d = 2R atan2(√a, √(1−a))` with a consistently chosen Earth radius `R`. With `R` in kilometers, `d` is in kilometers. LifeLink has this calculation in `DistanceCalculator.CalculateDistanceKm`. Nearby donor discovery uses SQL Server geography distance. [DistanceCalculator.cs](../../LifeLink.Application/Utilities/DistanceCalculator.cs)

## 2. Why a geospatial query is worth having

A requester needs useful candidates, ideally ranked by proximity and filtered for application eligibility. A geographic bounding box can narrow a search, but a rectangle includes points outside a circular radius. The database can combine the exact radius predicate with ordinary data filters, project the fields the UI needs, and return a page.

| Approach | Where work happens | When it fits |
| --- | --- | --- |
| Numeric SQL comparisons | B-tree filtering on numeric coordinates or ordinary attributes | A rough bounding box or simple nonspatial filtering. A bounding box needs careful handling at the antimeridian and near poles |
| Manual Haversine | Application code or an explicitly written SQL expression | A small set of already loaded points or a portable approximate distance utility |
| Native spatial SQL | Spatial type, methods and optional spatial index in the database | Radius and relationship queries over stored rows, especially when the result must also satisfy regular business filters |

A spatial index organizes space into cells to narrow candidate rows. SQL Server can refine the candidate set with the spatial predicate. Actual use depends on index presence, predicate form, estimated cost and data distribution. This pattern also applies to locating stores, assigning a delivery region, and checking whether a point falls inside a geographic boundary. [SQL Server spatial index overview](https://learn.microsoft.com/sql/relational-databases/spatial/spatial-indexes-overview)

## 3. NetTopologySuite and the .NET boundary

NetTopologySuite (NTS) provides .NET spatial types and operations. A `Point` can be a property on an EF entity, and SQL Server’s EF Core NTS integration handles spatial values and translations. Code working with a `Polygon` or `LineString` gets a spatial type and operations instead of an unstructured array. NTS uses `X` for longitude and `Y` for latitude for LifeLink’s input convention.

```csharp
using NetTopologySuite.Geometries;

double latitude = 12.91;
double longitude = 74.86;
var hospital = new Point(longitude, latitude) { SRID = 4326 };
```

`Point` takes X, Y. Compare it with the SQL `geography::Point(latitude, longitude, srid)` factory below. Both examples represent the same location. An NTS `Distance` call on already materialized longitude/latitude points uses planar coordinates and yields degree-based units. Setting SRID 4326 on an NTS object does not turn in-memory distance into meters. The EF-translated distance calculation has SQL Server geography semantics. [EF Core spatial data](https://learn.microsoft.com/ef/core/modeling/spatial)

## 4. SQL Server geography and spatial operations

A `geography` value contains the spatial shape, its coordinates and its SRID. Latitude and longitude can also be stored in separate scalar columns for application use, as LifeLink does. SQL Server provides methods for distances and topological relationships.

```sql
DECLARE @hospital geography = geography::Point(12.91, 74.86, 4326);
DECLARE @donor geography = geography::Point(13.34, 74.75, 4326);

SELECT @hospital.STDistance(@donor) AS DistanceMeters,
       @hospital.STIntersects(@donor) AS SamePoint,
       @hospital.STBuffer(50000).STContains(@donor) AS In50KmArea;
```

Expect a distance around 49 km, an intersection result of 0 for the two distinct points, and containment of 1 for this example. `STDistance` approximates the shortest geodesic distance. For SRID 4326 in SQL Server the unit is meters. A distance or relationship operation across mismatched SRIDs returns `NULL`. A SQL predicate such as `distance <= @radius` then does not select that row. `STIntersects` asks whether shapes share any point. `STContains` asks whether one shape contains another under the method’s topology rules. `STWithin` expresses the reverse relation in APIs that expose it. SQL Server lists `STWithin` for `geometry`, and EF Core’s SQL Server mapping translates NTS `a.Within(b)` on `geography` to `b.STContains(a)`. Check boundary semantics before choosing containment for edge points. [STDistance](https://learn.microsoft.com/en-us/sql/t-sql/spatial-geography/stdistance-geography-data-type?view=sql-server-ver16), [EF Core SQL Server spatial mapping](https://learn.microsoft.com/ef/core/providers/sql-server/spatial)

A spatial index uses tessellation, which represents shapes with cells at different levels of detail. It adds storage and write maintenance. Candidate filtering can still leave costly refinement, and a selective regular index may win. Confirm actual plans rather than inferring use from the existence of an index. A paginated radius search and SQL Server’s optimized `TOP` nearest-neighbor query have different query-shape requirements. [SQL Server nearest-neighbor queries](https://learn.microsoft.com/sql/relational-databases/spatial/query-spatial-data-for-nearest-neighbor)

## 5. How the pieces fit

```mermaid
flowchart LR
    App["C# service supplies coordinates and radius"] --> NTS["NTS Point represents a location"]
    NTS --> EF["EF Core SQL Server spatial provider translates LINQ"]
    EF --> SQL["SQL Server geography evaluates STDistance"]
    SQL --> Page["Projection and page return to .NET"]
```

The following is a teaching example. It assumes `places` is an EF Core `IQueryable` whose `Location` property is mapped to `geography`.

```csharp
var origin = new Point(74.86, 12.91) { SRID = 4326 };
var results = await places
    .Where(place => place.Location != null &&
        place.Location.Distance(origin) <= 20_000)
    .OrderBy(place => place.Location!.Distance(origin))
    .ThenBy(place => place.Id)
    .Take(10)
    .ToListAsync(cancellationToken);
```

The query remains an expression until executed. The SQL Server provider translates the supported spatial call, sends the point as a spatial parameter, and materializes only the page. A simplified SQL shape is below. EF aliases and parameter declaration details can differ.

```sql
SELECT TOP (10) p.Id, p.Location.STDistance(@origin) AS DistanceMeters
FROM dbo.Places AS p
WHERE p.Location IS NOT NULL
  AND p.Location.STDistance(@origin) <= 20000
ORDER BY p.Location.STDistance(@origin), p.Id;
```

Keeping query operators before materialization is what lets SQL apply the radius and limit. The ID tie-breaker gives equal-distance rows a defined order for a fixed dataset.

## 6. LifeLink’s implementation

| Layer | Where to read | What it does |
| --- | --- | --- |
| Dependency and startup | [Infrastructure project](../../LifeLink.Infrastructure/LifeLink.Infrastructure.csproj), [API Program.cs](../../LifeLink.Api/Program.cs#L196) | Uses `Microsoft.EntityFrameworkCore.SqlServer.NetTopologySuite` 10.0.4 and enables `UseNetTopologySuite()` inside `UseSqlServer` |
| Entity mapping | [DonorProfile](../../LifeLink.Infrastructure/Data/Entities/DonorProfile.cs), [persistence BloodRequest](../../LifeLink.Infrastructure/Data/Entities/BloodRequest.cs), [LifeLinkDbContext](../../LifeLink.Infrastructure/Data/LifeLinkDbContext.cs#L222) | Both persistence entities have nullable `decimal` coordinates and nullable `Geometry Location`. The SQL Server provider’s default spatial store type is `geography`. The CLR base type name does not select the SQL planar type |
| Donor capture and storage | [RegisterForm.jsx](../../LifeLink.Client/src/features/authentication/components/RegisterForm.jsx#L68), [DonorController](../../LifeLink.Api/Controllers/DonorController.cs#L49), [DonorService](../../LifeLink.Application/Services/DonorService.cs), [DonorRepository](../../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L339) | Registration sends coordinates for a donor. The controller copies them into `RegisterDonorCommand`. The repository constructs a geography point when persisting the profile. Its `CreateLocation` handles an absent pair, rejects half a pair and guards coordinate ranges |
| Request capture and storage | [CreateBloodRequestPage](../../LifeLink.Client/src/features/bloodRequests/pages/CreateBloodRequestPage.jsx#L123), [BloodRequestService](../../LifeLink.Application/Services/BloodRequestService.cs), [BloodRequestRepository](../../LifeLink.Infrastructure/Repositories/BloodRequestRepository.cs#L23) | The form captures coordinates, and the repository creates `Location` with its own `CreateLocation` when saving a request. The nearby endpoint reconstructs its origin from the saved scalar coordinates |
| Query | [BloodRequestsController.GetNearbyDonors](../../LifeLink.Api/Controllers/BloodRequestsController.cs#L293), [DonorService.GetNearbyDonorsAsync](../../LifeLink.Application/Services/DonorService.cs#L217), [DonorRepository.GetNearbyDonorsAsync](../../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L240) | Controller checks access and shapes the response. Service validates radius, coordinates and pagination. Repository translates compatible group, verification, availability, active-commitment and radius checks into a database query |
| Schema history | [Deployment branch evidence](../archive/DEVOPS_AND_DEPLOYMENT.md) | The application baseline has no tracked EF migrations. Check `deployment/azure-vercel:LifeLink.Infrastructure/Data/Migrations/20261215121019_InitialCreate.cs` for the two nullable `geography` columns. Check `deployment/azure-vercel:miscellaneous/LifeLinkDb_AzureSchema.sql` for explicit `CREATE SPATIAL INDEX ... GEOGRAPHY_AUTO_GRID`. EF’s index mapping and migration index entry do not establish spatial DDL or actual index use on a running server |

Actual query excerpt from `DonorRepository.GetNearbyDonorsAsync`.

```csharp
var query = GetDonorsWithoutActiveCommitments(currentTime)
    .AsNoTracking()
    .Where(d =>
        compatibleBloodGroups.Contains(d.BloodGroup) &&
        d.IsAvailable &&
        d.IsVerified &&
        d.Location != null &&
        d.Location.Distance(hospitalLocation) <= radiusMeters);

var totalCount = await query.CountAsync(cancellationToken);
```

The base query excludes donors with an accepted response or invitation on an active request unless a terminal donation record resolves that commitment. The spatial query has no direct LastDonationDate predicate. Cooldown influences availability through application workflows, and acceptance checks apply their own eligibility rules. Compatibility is an allowed group set derived from the request’s blood group, so a simple equality check would change the behavior. Availability and verification are independent criteria. The radius filter runs server-side because this is an EF query. A second statement orders by distance then ID, skips previous rows and selects a page of `DonorMatchResult`. The distance expression is divided by 1000 in the projection. [DonorRepository.cs](../../LifeLink.Infrastructure/Repositories/DonorRepository.cs#L294), [BloodGroupCompatibility.cs](../../LifeLink.Domain/Services/BloodGroupCompatibility.cs)

## 7. What happens when a requester clicks Find Nearby Donors?

1. The authenticated requester opens the dashboard and sees an existing blood request. Its coordinates came from request creation. The optional browser capture occurs in `CreateBloodRequestPage.handleGetLocation` via `navigator.geolocation.getCurrentPosition`. The success callback fills latitude and longitude from `position.coords`.
2. `RequesterDashboard.loadNearbyDonors(requestId)` sets loading state, clears the per-request error and calls `bloodRequestService.getNearbyDonors(requestId)`. This click uses saved request coordinates even if the requester is now elsewhere. The separate `RequesterInvitations` screen also calls the same service.
3. `getNearbyDonors` uses the shared credentialed Axios client for `GET /api/blood-requests/{id}/nearby-donors` with radius/page query parameters. The dashboard uses defaults. The invitation view explicitly sends 20 km, page 1 and page size 10.
4. `BloodRequestsController.GetNearbyDonors` requires `RequesterOnly`, checks the ID and resolves the requester ID from `sub` or `NameIdentifier`. It calls `BloodRequestService.GetBloodRequestByIdAsync` with that identity and the Requester role. A missing or inaccessible request returns 404. Missing saved coordinates return 400.
5. The controller sends the saved blood group and coordinates to `IDonorService.GetNearbyDonorsAsync`. `DonorService` requires finite coordinates within latitude and longitude bounds, a positive radius up to 100 km, page ≥ 1, page size 1–100, and a representable offset. The defaults are 20 km, page 1 and size 10.
6. `DonorRepository.GetNearbyDonorsAsync` creates `new Point(hospitalLongitude, hospitalLatitude) { SRID = 4326 }`, converts kilometers to meters, and builds the eligibility and distance query. The provider translates `Distance` to `STDistance`. The database applies matching predicates and counts the candidates.
7. The repository requests a second SQL result for the selected page. The ordering is distance then donor ID. `Skip`/`Take` limit the transmitted rows. The projected `DistanceKm` is computed from the SQL distance before rounding.
8. The controller maps `DonorMatchResult` to `NearbyDonorResponse` with donor ID, city ID, blood group and distance rounded to two decimal places. `NearbyDonorsPagedResponse` wraps those items with page number, page size, total count and total pages.
9. Axios returns the response data. The dashboard stores it by request ID and renders the donor results and empty state. `RequesterInvitations` extracts the first page’s items and loads the request’s invitations. Neither inspected search handler requests subsequent pages. Loading and error handling are maintained in the respective components.

[Dashboard search handler](../../LifeLink.Client/src/features/dashboard/components/RequesterDashboard.jsx#L89), [invitation search](../../LifeLink.Client/src/features/dashboard/components/RequesterInvitations.jsx#L112), [Axios service](../../LifeLink.Client/src/features/bloodRequests/services/bloodRequestService.js#L34), [controller](../../LifeLink.Api/Controllers/BloodRequestsController.cs#L293)

```mermaid
sequenceDiagram
    actor R as Requester
    participant UI as RequesterDashboard
    participant API as BloodRequestsController
    participant Req as BloodRequestService
    participant Match as DonorService
    participant Repo as DonorRepository
    participant DB as SQL Server
    R->>UI: Click Find Nearby Donors for saved request
    UI->>API: GET nearby donors with request ID and page parameters
    API->>Req: Load accessible request by requester identity
    Req->>DB: Read request through repository
    DB-->>Req: Saved request fields
    Req-->>API: Request data including coordinates
    API->>Match: Validate and search around saved coordinates
    Match->>Repo: Normalized group, coordinates, radius and page
    Repo->>DB: Count eligible donors within geography radius
    DB-->>Repo: Total count
    Repo->>DB: Select distance ordered page
    DB-->>Repo: Projected donors and distances
    Repo-->>Match: Items and count
    Match-->>API: Match results
    API-->>UI: Paged response with rounded kilometers
    UI-->>R: Donor list or empty state
```

| Case | Actual behavior |
| --- | --- |
| Browser blocks permission, cannot get a fix, or times out | The capture callback on the request form displays its shared retry/permission message. If the browser lacks geolocation, the form shows a separate message. There is no automatic address geocoding fallback. A saved request’s nearby search never calls browser geolocation |
| Missing coordinates on saved request | Controller returns 400. Supplying only one coordinate is rejected by form validation and supporting server guards |
| Invalid coordinates, radius, or page | Controller maps `ArgumentException` (including `ArgumentOutOfRangeException`) to 400 when it reaches the service. Badly formatted query values may fail MVC binding earlier |
| Donor without a location | The query skips null spatial locations. It has no query-time location backfill or SRID conversion |
| No matching donors | The API returns an empty page with count metadata. A page past the end can have empty items with a nonzero total |
| SQL execution failure | The action has no database-error fallback. An unexpected provider exception can reach framework error handling. The dashboard catch can show a generic message because the shared Axios interceptor normalizes errors and the dashboard looks for `error.response` |
| Many candidates | Server-side filtering and projection bound the returned data. Count and offset can still become costly and can observe different database states under concurrent writes |

Two adjacent journeys use different predicates or output shapes. The Hangfire `BloodRequestDonorNotificationJob` calls `GetEligibleDonorsForBloodRequestAsync` for a 50 km fan-out. `GetEligibleDonorForInvitationAsync` checks a particular donor in the invitation path. Follow each caller before making claims about response shape, role checks, or paging. [DonorRepository.cs](../../LifeLink.Infrastructure/Repositories/DonorRepository.cs), [Hangfire job](../../LifeLink.Api/BackgroundJobs/BloodRequestDonorNotificationJob.cs)

## 8. Advantages, drawbacks, and trade-offs

- **Modeling.** NTS gives strongly typed shapes and EF LINQ composition. The cost is knowing coordinate order and which methods your provider can translate. In-memory NTS execution changes the distance semantics.
- **Storage.** Scalar coordinates allow ordinary DTOs and convenient display. A separate geography value supports spatial SQL. Every location write must keep both representations aligned. Decimal scale and browser accuracy are separate limits. Formatting a distance to two decimals is a UI decision.
- **Efficiency.** Filter, sort and project inside SQL to avoid moving donor profiles to the API. The database still performs count and page work and may evaluate expensive spatial expressions. Offsets grow with deeper pages. Index shape, predicate selectivity and statistics determine the plan.
- **Consistency.** Donor status can change after a search. Acceptance workflows recheck eligibility and commitments in their own state-changing path. A distance-ranked shortlist is application coordination data.
- **Testing and operations.** Check allowed groups, nulls, matching SRIDs, near-radius boundaries, stable tie-breaking and page overflow. A repository mock can verify service arguments. A SQL Server fixture is needed for emitted geography SQL and locking. Inspect actual plans and logical reads with synthetic representative distributions before attributing gains to an index. [Testing learning guide](03-XUNIT-MOQ-TESTING-LEARNING-GUIDE.md)

## 9. Alternatives and when to choose them

| Choice | Appropriate use | Trade-off |
| --- | --- | --- |
| NTS plus EF provider | Business code works with spatial types and composes queries | Inspect provider translation and client/server evaluation |
| Haversine in C# | Small in-memory computations and a portable spherical approximation | Large scans move data and repeat CPU work. It gives a different Earth model from SQL geography |
| SQL Server geography | Data already lives in SQL Server and needs Earth distances and spatial predicates | Provider-specific schema and plan tuning |
| PostgreSQL with PostGIS | An existing PostgreSQL footprint or requirements best served by its spatial ecosystem | Provider and schema migration cost. Revalidate units, indexes and SQL expressions |
| External geocoding or routing | Turn addresses into coordinates, or estimate travel time and routes | Network dependency, quotas, privacy and cost. This complements a stored donor search |

LifeLink uses NTS plus SQL Server geography for the nearby query, and has a separate Haversine utility. An LLM-generated hospital address is a draft field. It does not resolve a trustworthy coordinate. [AI learning guide](02-LLM-OLLAMA-AGENT-LEARNING-GUIDE.md)

## 10. Interview preparation

### Beginner

1. **What is geospatial data?** Data with a position or spatial extent. LifeLink can ask whether a donor position is within a radius because a position is stored alongside the profile.
2. **What is latitude?** The angular displacement north or south of the equator. Use the latitude axis for the north–south component and reject values outside ±90°.
3. **What is longitude?** The angular displacement east or west of the prime meridian. The application validates it separately against ±180°.
4. **What is a coordinate system?** A reference surface or plane combined with axes and units. Interpreting a coordinate pair requires knowing all three.
5. **What does an SRID identify?** The spatial reference system. A distance function needs consistent reference systems between its operands because their numeric positions otherwise have incompatible meanings.
6. **What is SRID 4326?** The identifier for the WGS 84 geographic reference system used here. Its coordinate values are degrees, while SQL Server geography distance for this SRID is in meters.
7. **What is a projected coordinate system?** A map from the Earth to a plane, usually with linear units. Projections make some operations convenient within a region and introduce distortion.
8. **What is a spatial point?** A single position. A donor point can be built from longitude and latitude without carrying an address field inside the shape.
9. **When do you use a LineString?** Use it for a sequence of connected segments, such as a route on a map. Its length has meaning only under the chosen distance model.
10. **When do you use a Polygon?** Use it when area membership matters, such as a district boundary. Include interior rings if some enclosed regions should be holes.
11. **Why a MultiPolygon?** A single logical region can have separated parts. A group of islands is clearer as separate polygon components than as a single boundary joining unrelated land.
12. **Why are two degree differences insufficient for distance?** Longitude degrees cover different ground lengths at different latitudes, and the Earth is curved. A distance model converts the angular coordinates using an Earth reference.
13. **What does Haversine estimate?** Spherical great-circle distance. It needs radians and a chosen radius, so it is an approximation with a predictable unit.
14. **What is geography in SQL Server?** A spatial type designed for positions on an Earth model. It stores shapes and supports database methods such as distance and intersection.
15. **What is SQL Server geometry?** A planar spatial type. Its distance units follow the coordinate plane, so lon/lat degree input in a planar column should not be reported as kilometers.
16. **What does STDistance answer?** How far apart the closest positions of two shapes are under the spatial type’s distance model. For two points in this guide it estimates surface distance.
17. **What does intersection answer?** Whether shapes have common space. Comparing two distinct points gives false, while a point inside an area intersects that area.
18. **Why use a radius?** It expresses a meaningful maximum distance in any direction. A radius gives a shortlist. It does not estimate travel time.
19. **What problem does NTS solve for C#?** It supplies spatial types and operations that can be used in models and expressions. EF integration is the additional layer that maps supported operations to SQL.
20. **Why does pagination matter?** It bounds the returned results and UI work. It still requires a stable sort so that IDs tied on distance appear in a predictable order.

### Intermediate

1. **Why choose NetTopologySuite here?** LifeLink can express points and distance in typed EF LINQ, alongside business filters. SQL Server remains responsible for executing the translated query.
2. **Why use geography instead of geometry?** Coordinates come from geographic browser positions. Geography preserves the Earth-based distance meaning without selecting a local planar projection first.
3. **How do NTS and the SQL point factory differ?** NTS new Point uses X then Y, so LifeLink passes longitude then latitude. SQL geography::Point takes latitude first. Test with visibly different coordinates.
4. **What happens with two different SRIDs?** SQL Server returns NULL for geography distance. In a radius comparison NULL does not evaluate to true. Repair the coordinate transformation upstream rather than relabel different data indiscriminately.
5. **Why validate finite numbers?** Comparisons alone can miss NaN and parsing can admit non-finite values. Validation protects radius math, ordering and parameter creation.
6. **What does EF translate?** The SQL Server spatial provider converts supported spatial operations in the IQueryable expression tree to SQL. The generated query usually uses STDistance for Distance.
7. **What changes after ToListAsync?** Further operations execute in .NET on materialized objects. NTS planar distance on degrees can no longer implement a meter-based geography radius.
8. **Why multiply radius by 1000?** API radius is in kilometers, and the SQL comparison is in meters. The projection reverses this conversion for the response.
9. **How does a bounding box help?** It can narrow candidates cheaply before an exact distance predicate. The corners are farther from the center than the circle radius, so keep the exact predicate.
10. **How does a spatial index help?** It reduces the candidate search area through cells representing spatial objects. Exact predicate evaluation resolves candidates where cell membership alone is inconclusive.
11. **Why might a spatial index be unused?** Query form, statistics and alternative predicate selectivity affect planning. Check the actual execution plan for representative cases.
12. **Why add ThenBy on donor ID?** Distances can tie exactly or because donors share a location. A unique key makes page boundaries deterministic for the same data snapshot.
13. **Why round distance at the API edge?** Keeps the radius test and ordering at their calculated precision. Two donors can display the same value while their precise distances differ.
14. **Why project only a few columns?** Mapping just the contract reduces returned data and avoids returning donor credentials or coordinates where the UI does not need them.
15. **Why use a count plus a page?** The UI can display total results and number of pages. A high-selectivity count is useful but still adds a statement and may need its own plan tuning.
16. **What does AsNoTracking do?** It prevents EF change-tracker state from being populated for results read without editing. It does not alter SQL Server’s geography distance semantics.
17. **How are spatial and business filters combined?** Eligibility predicates narrow the same IQueryable before count and page. A closer candidate with an incompatible group should never appear ahead of eligible candidates.
18. **When should an index use geography tessellation?** When the stored type is geography and the workload benefits from supported geography predicates. The Earth grid differs from a geometry bounding-box index.
19. **What is the difference between intersects and contains?** Intersection allows any shared point. Containment asks whether one shape contains another. Its result at a boundary deserves a specific test for your predicate.
20. **Why keep a separate scalar coordinate pair?** It simplifies DTOs and reconstructing search origins. The trade-off is keeping scalar values and the geography value consistent on writes.

### Advanced

1. **What happens internally when STDistance executes?** SQL evaluates a shortest-distance approximation under the operands’ geography reference system for matching SRIDs. An index may narrow candidate rows for the query, but the function still determines actual distances for surviving candidates.
2. **How would you tune discovery for millions of rows?** Seed representative density and eligibility distributions, capture SQL actual plans and reads, and compare supported spatial shapes with selective ordinary filters. Test deep offsets and count cost independently before changing contracts.
3. **Could a radius endpoint be converted to nearest-neighbor SQL?** Yes if product semantics fit a top-N request and the SQL follows SQL Server’s documented nearest-neighbor shape. A capped-radius page with total count has additional requirements.
4. **How could cursor pagination work?** Use a deterministic sort key containing distance to a fixed origin and donor ID. Keep the origin and filters stable and design for changes in donor locations or eligibility between requests.
5. **Why might two reads disagree?** A donor can become unavailable after the count and before the page query. Decide whether approximate count is fine or whether a snapshot contract is worth the coordination cost.
6. **How do you check which query actually executes?** Inspect EF query SQL or database tracing in an isolated environment. Compare the executed plan, parameter values, logical reads, and row estimates against observed rows.
7. **How do you verify migration and actual schema match?** Inspect migration SQL and the target database’s catalog on an authorized instance. An EF HasIndex mapping or exported schema alone cannot say which index exists in every environment.
8. **How do you maintain scalar/spatial consistency?** Build both values from a validated pair in one write operation. Add migration checks and fixture rows for imported data that may skip application helpers.
9. **What precision issues occur near the radius boundary?** Browser error, persisted decimal precision and Earth-model approximation can move a candidate across a hard threshold. Test clearly inside, clearly outside and intentional near-boundary cases.
10. **How do longitude ranges complicate bounding boxes?** A range that crosses +180° wraps to −180°. A naive single interval can omit nearby points across the antimeridian.
11. **Why can a client filter produce the wrong page?** Applying eligibility after paging can hide valid donors on later pages and misstate totals. Apply eligibility with the distance predicate before counting and paging.
12. **Why test with actual SQL Server?** SQLite and mocks lack the production provider’s geography translation and plan behavior. A disposable SQL Server test can assert results using the same database operations.
13. **When is stored place geometry preferable to geography?** In a suitable projected CRS with known linear units or a truly planar problem. Reprojection and acceptable distortion for the entire search region are design inputs.
14. **How does active eligibility interact with caching?** A cached page can become stale after a commitment or cooldown change. Keep authoritative checks at commitment time and define freshness before introducing a search cache.
15. **How would you compare spatial-index strategies?** Measure sparse and dense areas across multiple radii, count and page shapes, and write cost. Report the provider, data distribution and query plan so the comparison can be reproduced.

### LifeLink scenarios

1. **A requester moves after creating a request. What origin is used?** The persisted request latitude and longitude. The search is scoped to the hospital/request and does not request the browser location on click.
2. **Browser location permission is denied. What does the app do?** The capture form reports that location could not be obtained and invites the user to allow access and retry. A stored request with no coordinates gets a 400 in nearby search.
3. **A requester submits a search for someone else’s request ID. What happens?** The controller requires requester authorization and the request read is scoped to the authenticated requester. No accessible result yields 404.
4. **A compatible donor has both scalar coordinates but no geography Location. Will that donor appear?** No, the spatial query explicitly requires a non-null Location. It does not calculate from scalar columns during the search.
5. **A donor is near the request but has a conflicting commitment. Why can they be absent?** Distance is only one constraint. The repository starts from its workflow eligibility query, so proximity cannot override an active commitment.
6. **What does a default search send?** The front end uses a request ID and default radius/page settings. The controller receives 20 km, page 1, page size 10 when defaults apply and resolves the origin server-side.
7. **Where do the meters become kilometers?** DonorRepository divides the SQL geography distance by 1000 in the projection. The controller rounds the resulting kilometers for the public response.
8. **Can the repository’s location index entry prove a production spatial seek?** No. The Azure schema export has explicit spatial DDL, but the production index and the query plan need separate verification.
9. **Why did a nearby unit test pass when a SQL query might still fail?** The service tests stub IDonorRepository. They verify the service contract and validation while leaving SQL translation and execution to a separate integration test.
10. **What does a successful empty search look like?** The API returns a page DTO with empty items and metadata. With no candidates total count and total pages are zero. An out-of-range page can retain a nonzero total.

### Interview explanation

LifeLink stores donor and request latitude/longitude alongside nullable geography points and uses SRID 4326. The requester searches around a saved request. A role- and ownership-checked API passes the request data to a validation service and repository. EF Core with NetTopologySuite translates the spatial expression into SQL Server `STDistance`. SQL applies eligibility and radius filters, orders by distance and ID, and returns a projected page. Distances are converted to kilometers for the UI. I would check a representative SQL Server plan before claiming spatial-index or latency gains.

## Glossary

- **Geodesic** — A shortest path under the chosen curved-surface model.
- **SRID** — Identifier for a spatial reference system.
- **NTS** — NetTopologySuite, a .NET spatial types and operations library.
- **Tessellation** — Partitioning space into cells to represent spatial candidates in an index.
- **Projection** — A geographic-to-planar coordinate transformation, or, in an EF query, selection of result fields.
- **Spatial predicate** — An expression that tests a spatial relationship or a distance bound.
- **Offset pagination** — Skipping a calculated number of sorted rows before taking the requested page.

## Revision checklist

- [ ] Explain longitude/latitude order in NTS, SQL factory and browser properties.
- [ ] Explain why a geography distance in meters differs from an in-memory NTS calculation.
- [ ] Reconstruct the saved-request search and explain what browser permission affects.
- [ ] Point to the service, predicate, projection and DTO in the repository.
- [ ] Distinguish eligibility, distance order, total count and page results.
- [ ] Explain what an actual plan would need to show before claiming an index benefit.
