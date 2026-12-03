# Compulsory Assignment 2 – Review Guide

## MobilityTicketing

This assignment extends the previous MobilityTicketing work with document databases, key-value caching, database design optimization, query optimization and transactional concurrency control.

## Implementation and evidence

| Topic | Documentation | Test evidence |
|---|---|---|
| NoSQL databases | [Document model and journey search](assignment2/lecture05-06/database/mongodb/lecture05/README.md) | [Search tests](assignment2/lecture05-06/docs/evidence/lecture05/search-results.txt), [Cancellation](assignment2/lecture05-06/docs/evidence/lecture05/update-results.txt) |
| Key-value stores | [Redis cache-aside implementation](assignment2/lecture05-06/database/redis/lecture06/README.md) | [Cache tests](assignment2/lecture05-06/docs/evidence/lecture06/cache-results.txt), [Failure handling](assignment2/lecture05-06/docs/evidence/lecture06/failure-results.txt) |
| Database design optimization | [Design](assignment2/lecture07/docs/design.md) | [Measurements and tests](assignment2/lecture07/docs/evidence/lecture07/README.md) |
| Query optimization | [Query and index experiments](assignment2/lecture08/docs/evidence.md) | [Correctness checks](assignment2/lecture08/docs/final-correctness-results.txt) |
| Transactions | [Booking implementation](assignment2/lecture09/sql/book.sql) | [Transaction and concurrency evidence](assignment2/lecture09/docs/evidence.md) |

## Setup and reproduction

Docker Desktop with Docker Compose is required. The Redis cache application additionally requires a compatible .NET 8 SDK/runtime.

Each exercise has an independent environment. Run the commands from the corresponding lecture directory and stop the environment with `docker compose down` before starting another exercise.

- [Lecture 5–6 setup](assignment2/lecture05-06/README.md)
- [Lecture 7 setup](assignment2/lecture07/README.md)
- [Lecture 8 setup](assignment2/lecture08/README.md)
- [Lecture 9 setup](assignment2/lecture09/README.md)

Detailed reproduction commands and reset instructions are included in the linked documentation.

## Two design decisions worth discussing

### 1. Live projection instead of loading complete entities

The route overview uses an EF Core projection rather than loading routes and their associated trip entities through lazy loading.

This reduces database roundtrips and entity materialization while preserving live results and routes with zero matching departures.

For the large fixture containing 200 routes and 100,000 trips, the number of executed read commands decreased from 201 to 1. All 12 selected live-board tests passed.

[Supporting evidence](assignment2/lecture07/docs/evidence/lecture07/README.md)

### 2. Atomic conditional reservation with idempotent booking

The booking function combines a conditional UPDATE with request-specific transaction-level advisory locking.

A separate availability read followed by an unconditional write could use stale information. The conditional UPDATE instead checks capacity and reserves the seat atomically.

The concurrency experiments demonstrate that competing requests cannot overbook the last seat, rollback releases the reservation, and identical requests return the same booking ID.

[Supporting evidence](assignment2/lecture09/docs/evidence.md)

## Additional optimization results

The departure-search query uses a half-open UTC timestamp range and a composite partial index. Median execution time decreased from 16.834 ms to 0.179 ms for R-7 and from 38.378 ms to 0.291 ms for R-0.

All four correctness checks passed.

## Limitation and next step

The Redis cache uses a 20-second TTL and explicit invalidation. Source changes can therefore temporarily produce stale search results.

A useful next step is to implement event-driven invalidation across affected search keys and evaluate freshness under concurrent requests.

[Cache evidence](assignment2/lecture05-06/docs/evidence/lecture06/cache-results.txt)

## Submission

Repository: https://github.com/Munazzahk/mobilityticketing-lecture-4-starter

The exact submitted commit hash is provided with the assignment submission.

---

# Compulsory Assignment 1 review guide

**Group member:** Munazzah Khurshid

## Where to find the work

### Lecture 1 – Design and queries

* Workload map and relational model: https://github.com/Munazzahk/mobilityticketing-lecture-1-starter/blob/main/docs/notes.md
* Schema and seed data: https://github.com/Munazzahk/mobilityticketing-lecture-1-starter/blob/main/database/postgres/001_relational_baseline.sql 
* Required timetable queries: https://github.com/Munazzahk/mobilityticketing-lecture-1-starter/blob/main/database/postgres/003_queries.sql 

Covers route/timetable access patterns, the relational model, schema design, seed data, upcoming trips, ordered route stops, and routes including those with zero scheduled trips.

### Lecture 2 – Integrity and constraints

* Integrity map: https://github.com/Munazzahk/mobilityticketing-lecture-2-starter/blob/main/docs/integrity-map.md 
* Constraint migration: https://github.com/Munazzahk/mobilityticketing-lecture-2-starter/blob/main/database/postgres/migrations/011_ticketing_integrity.sql 
* Successful and rejected write tests: https://github.com/Munazzahk/mobilityticketing-lecture-2-starter/blob/main/database/postgres/experiments/constraints_should_fail.sql 

Covers important domain invariants, database constraints, foreign keys, valid writes, rejected writes, and known limitations of database constraints.

### Lecture 3 – Reporting

* Reporting experiment and evidence: https://github.com/Munazzahk/mobilityticketing-lecture-3-starter/blob/main/docs/report.md
* Reporting function, trigger and materialized view: https://github.com/Munazzahk/mobilityticketing-lecture-3-starter/blob/main/docs/report.md

Covers the reporting query/function, trigger-based summary, materialized view, stale reporting results, corrections, and comparison with the base-table query.

### Lecture 4 – Schema migration

* Migration stages and product identity: https://github.com/Munazzahk/mobilityticketing-lecture-4-starter/blob/main/database/postgres/migrations/030_expand_product_identity.sql
* Old, new and final readers/writers: https://github.com/Munazzahk/mobilityticketing-lecture-4-starter/blob/main/database/postgres/experiments/lecture04
* Migration experiments: https://github.com/Munazzahk/mobilityticketing-lecture-4-starter/blob/main/database/postgres/experiments/lecture04/remove_legacy.sql
* Verification scripts: https://github.com/Munazzahk/mobilityticketing-lecture-4-starter/blob/main/database/postgres/experiments/lecture04/verify.sql

Covers the transition from `product_code` to `product_id`, backfill and verification, old/new/final readers and writers, mismatch testing, legacy-column removal rehearsal, and requiring `product_id`.


## Two decisions worth discussing

### 1. Use (route_id, stop_sequence) as the primary key

I chose (route_id, stop_sequence) as the primary key for route_stops.

The reason is that the sequence identifies the position of a stop in a route. This also allows the same stop to appear more than once on a route.

An alternative would be to use (route_id, stop_id) as the primary key, but that would prevent the same stop from appearing more than once on a route.

**Evidence:** Lecture 1 lecture 1 notes.md and 001_relational_baseline.sql.
https://github.com/Munazzahk/mobilityticketing-lecture-1-starter/blob/main/database/postgres/001_relational_baseline.sql
https://github.com/Munazzahk/mobilityticketing-lecture-1-starter/blob/main/docs/notes.md

### 2. Use base tables as the reporting authority

For daily captured revenue, the payments table is treated as the source of truth. The SQL function reads the current base tables directly.

The alternatives explored were a materialized view and a trigger-maintained summary table. The experiments showed that the materialized view can become stale until refreshed, while the trigger summary can miss existing data and later corrections such as updates or deletes.

**Evidence:** Lecture 3 reporting experiment and comparison.
https://github.com/Munazzahk/mobilityticketing-lecture-3-starter/blob/main/docs/report.md

## One limitation or open question

The database constraints do not guarantee every business rule by themselves. In particular, the reserved_seats <= capacity check is a row-level constraint and does not by itself prevent concurrent transactions from overselling the same trip.

The Lecture 2 issue register identifies concurrent purchases as an open issue. A next step would be to test concurrent transactions and decide whether the purchase operation needs explicit transaction-level locking or another concurrency-control mechanism.

**Evidence:** Lecture 2 integrity map and issue register.
https://github.com/Munazzahk/mobilityticketing-lecture-2-starter/blob/main/docs/integrity-map.md 
