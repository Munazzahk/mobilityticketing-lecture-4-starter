# Lecture 6 â€“ Redis Journey Search Cache

## Implementation

The journey search uses a cache-aside pattern. Redis stores search results, while MongoDB remains the source for journey-search data.

The cache key includes the city, origin, destination, start time and end time. Identifiers are escaped to avoid delimiter collisions, and timestamps are normalized to UTC.

Cache entries contain a schema version, creation timestamp and the search results.

## Freshness and invalidation

Cache entries expire after 20 seconds. Both populated and empty search results are cached.

When `LAB05-T-OK` was cancelled in MongoDB, the cached result continued to return the trip. After explicit cache invalidation, the next search fetched the updated result from MongoDB and returned an empty array.

The TTL limits how long an existing cache entry remains available, while explicit invalidation allows changes to become visible sooner.

## Test results

| Scenario | MongoDB calls | Result |
|---|---:|---|
| First search | 1 | Cache miss |
| Repeated search | 0 | Cache hit |
| Empty search | 1 | Empty result cached |
| Repeated empty search | 0 | Cache hit |
| Source changed | 0 | Stale cached result |
| After invalidation | 1 | Updated result |
| After TTL expiry | 1 | Result fetched again |
| Redis unavailable | 1 | MongoDB fallback |

All implemented cache tests passed.

## Failure handling

Redis is treated as an optional performance optimization rather than a required data source.

When Redis was stopped, the application successfully returned `LAB05-T-OK` directly from MongoDB. The recorded execution time was 323.20 ms.

Redis read and write failures are handled without preventing MongoDB searches. MongoDB errors are not converted into empty search results.

## Design trade-offs and limitations

A short TTL reduces the freshness risk but increases the frequency of MongoDB queries. A longer TTL would improve cache reuse but could expose outdated journey information for longer.

Explicit invalidation improves freshness, but identifying every affected search key becomes more difficult when a trip appears in multiple search results.

The current implementation demonstrates manual invalidation for one search key. Automatic invalidation, concurrent cache-miss protection and complete cache-payload validation remain possible improvements.

## Reproduce

Run from the `lecture05-06` directory:

```bash
docker compose up -d --wait mongo redis
docker compose exec -T mongo mongosh --quiet --file /scripts/lecture05/reset.js
dotnet run --project database/redis/lecture06/CacheLab
```

To reproduce the Redis failure test:

```bash
docker compose exec -T mongo mongosh --quiet --file /scripts/lecture05/reset.js
docker compose stop redis
dotnet run --project database/redis/lecture06/CacheLab
docker compose up -d --wait redis
```

## Code and evidence

- [Cache implementation](../../../database/redis/lecture06/CacheLab/CachedJourneySearch.cs)
- [Test program](../../../database/redis/lecture06/CacheLab/Program.cs)
- [MongoDB source](../../../database/redis/lecture06/CacheLab/MongoJourneySearch.cs)
- [Cache test results](../../../docs/evidence/lecture06/cache-results.txt)
- [Redis failure results](../../../docs/evidence/lecture06/failure-results.txt)
