# Lecture 5 â€“ NoSQL Journey Search

## Document model and boundary

PostgreSQL remains the source of truth, while MongoDB provides a separate read model optimized for direct journey searches.

Each document represents a combination of city, route, origin, destination and service date. Departures are embedded in an array, allowing related departures to be retrieved from the same document.

## Query implementation

The search uses `$elemMatch` to ensure that the status and departure time belong to the same array element. `$unwind` and a second `$match` return only matching departures.

The time interval is start-inclusive and end-exclusive. Results are sorted by departure time.

All six search tests and both invalid-input tests passed.

## Handling changes

A trip can appear in multiple journey documents. Cancelling `LAB05-T-OK` using `updateMany` and `arrayFilters` produced the following results:

| Operation | Matched documents | Modified documents |
|---|---:|---:|
| First cancellation | 2 | 2 |
| Repeated cancellation | 2 | 0 |

Before cancellation, the search returned `LAB05-T-OK`. After cancellation, it returned an empty array.

The repeated update is idempotent because the status is already cancelled.

## Design trade-offs

Embedding departures makes journey searches convenient but introduces duplicated trip data. Changes must reach every relevant document.

An alternative is to store one trip and stop pair per document. This simplifies array-free queries and avoids growing departure arrays, but duplication across different stop pairs remains.

The embedded model was retained because it fits the journey-search access pattern. The alternative model was not implemented or benchmarked.

A limitation is that updates across multiple documents are not atomic as a group. A production solution would need a reliable mechanism for synchronizing the search model with PostgreSQL.

## Reproduce

Run from the `lecture05-06` directory:

```bash
docker compose up -d --wait mongo
docker compose exec -T mongo mongosh --quiet --file /scripts/lecture05/reset.js
docker compose exec -T mongo mongosh --quiet --file /scripts/lecture05/search_tests.js
docker compose exec -T mongo mongosh --quiet --file /scripts/lecture05/updates.js
```

## Code and evidence

- [Journey search](../../../database/mongodb/lecture05/search.js)
- [Search tests](../../../database/mongodb/lecture05/search_tests.js)
- [Cancellation](../../../database/mongodb/lecture05/updates.js)
- [Document model and fixture](../../../database/mongodb/lecture05/setup.js)
- [Search results](../../../docs/evidence/lecture05/search-results.txt)
- [Update results](../../../docs/evidence/lecture05/update-results.txt)
