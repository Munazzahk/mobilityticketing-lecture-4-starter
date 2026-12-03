# Results

| Data size | Read | Executed commands | Route entities | Trip entities | SQL log |
| --- | --- | ---: | ---: | ---: | --- |
| 4 routes / 9 trips | Baseline | | | | |
| 4 routes / 9 trips | Live board | | | | |
| 200 routes / 100,000 trips | Baseline | | | | |
| 200 routes / 100,000 trips | Live board | | | | |

Show the cancellation, rename, rejected booking and unchanged snapshot. Link to the output and your tests. Put the design sketch and a short explanation in `docs/design.md`.

---------------------------------------------------

# Lecture 7 – Route Overview Evidence

## Measurements

| Measurement | Baseline small | Projection small | Baseline large | Projection large |
|---|---:|---:|---:|---:|
| Routes in fixture | 4 | 4 | 200 | 200 |
| Trips in fixture | 9 | 9 | 100000 | 100000 |
| Executed read commands | 5 | 1 | 201 | 1 |
| Materialized routes | 4 | 0 | 200 | 0 |
| Materialized trips | 9 | 0 | 100000 | 0 |

The projection reduced database read commands by 80% for the small fixture and approximately 99.5% for the large fixture.

No Route or Trip entities were materialized by the projected query. The query still returns all route overview DTOs.

These measurements demonstrate reduced database roundtrips and entity materialization, not a measured percentage reduction in execution time.

## Correctness

All 12 LiveBoardTests passed, with zero failures and a reported test duration of 17 seconds.

The tests verify:

- Expected route overview values.
- Inclusive lower and exclusive upper time boundaries.
- Routes without matching departures.
- Bounded database read commands.
- Read-only query behavior.
- Cancellation and repeated cancellation.
- Route renaming.
- Invalid input handling.
- Equivalent baseline and projection results for the large fixture.

Cancellation preserves the trip row while removing the cancelled departure from the scheduled overview. Renaming is visible on the next live read.

## Reproduce

Run from the lecture07 directory:

```sh
docker compose up -d --wait postgres
docker compose build app tests
docker compose run --rm app reset
docker compose run --rm app baseline
docker compose run --rm app overview
docker compose run --rm app scale
docker compose run --rm app baseline
docker compose run --rm app overview
docker compose run --rm tests --filter "FullyQualifiedName~LiveBoardTests"
```

## Setup issue

During the initial Docker startup, PostgreSQL exited with code 127. The application database subsequently became available, but the test database was missing.

The initial eight test cases failed during fixture initialization because `mobility_l07_test` did not exist.

The missing database was created manually:

```sh
docker compose exec -T postgres psql -U mobility -d postgres -c "CREATE DATABASE mobility_l07_test OWNER mobility;"
```

The test fixture then initialized successfully, and all 12 selected acceptance tests passed.

If the test database is missing during reproduction, run the command above before running the tests.

## Implementation

- [Projected route overview](../../../src/MobilityTicketing.Lecture07/Queries/ProjectedRouteOverviewQuery.cs)
- [Application integration](../../../src/MobilityTicketing.Lecture07/StudentApplication.cs)
- [Cancellation command](../../../src/MobilityTicketing.Lecture07/Commands/CancelTripCommand.cs)
- [Rename command](../../../src/MobilityTicketing.Lecture07/Commands/RenameRouteCommand.cs)
- [Acceptance tests](../../../tests/MobilityTicketing.Lecture07.Tests/LiveBoardTests.cs)
- [Design explanation](../../design.md)

## Recorded evidence

- [Small baseline](baseline-small.txt)
- [Small projection](overview-small.txt)
- [Large baseline](baseline-large.txt)
- [Large projection](overview-large.txt)
- [Initial test setup failure](overview-tests.txt)
- [Successful acceptance tests](live-board-tests.txt)
- [Executed SQL logs](logs/)

## Limitations

Only the live-board acceptance tests were executed in the final successful test run. Booking and snapshot functionality remain unimplemented. The underlying cause of the initial PostgreSQL startup failure has not been fully investigated.
