# AI-assisted Query Review

## Model

ChatGPT (GPT-6.2)

## Review question

Given a PostgreSQL trips table containing 120,008 rows, a departure-search query filtering by route_id, Scheduled status and a half-open UTC timestamp range, ordered by scheduled_departure_utc and id with LIMIT 20:

Compare a route-only B-tree index with a composite partial B-tree index on (route_id, scheduled_departure_utc, id) WHERE status = 'Scheduled'.

Consider the observed execution plans, different route distributions, buffer usage, index size and write-maintenance costs.

## AI assessment

The composite partial index is better aligned with the selected query because it supports equality filtering, range filtering and ordering.

A route-only index may be useful for selective routes, but it does not support the timestamp range and requested ordering directly. PostgreSQL may prefer a sequential scan for a high-frequency route.

The composite partial index should allow early termination after retrieving the requested 20 rows without a separate sort.

The main disadvantages are additional storage and maintenance costs when indexed values or trip status change.

## Comparison with measured evidence

The actual measurements support this assessment:

- R-7 used a bitmap scan with the route-only index.
- R-0 retained a sequential scan with the route-only index.
- Both routes used the composite partial index without a separate sort.
- Median execution times were 0.179 ms and 0.291 ms with the composite partial index.
- The composite partial index occupied 4408 kB compared with 832 kB for the route-only index.

The final decision is based on the recorded database measurements rather than the AI recommendation alone.

## Further alternative

A covering partial index including status could potentially allow an index-only scan, depending on PostgreSQL visibility-map conditions.

This alternative was not tested. The existing composite partial index already provides a substantial improvement, and adding further index storage is not justified without additional workload measurements.

This AI-assisted review was performed after the main experiments and is a retrospective assessment, not an independent prediction made before testing.