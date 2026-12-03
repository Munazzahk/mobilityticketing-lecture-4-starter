# Lecture 9 – Transactions and Concurrency

## Objective

Implement a safe and idempotent booking transaction for MobilityTicketing that prevents overbooking when concurrent requests compete for the last available seat.

The implementation must preserve the following invariants:

- Reserved seats must remain between zero and trip capacity.
- The number of reserved seats must equal the number of stored bookings.
- A request ID must identify at most one booking.
- An identical retry must return the original booking ID.
- Booking creation and seat reservation must succeed or roll back together.

## Implementation

The booking function combines an atomic conditional UPDATE with a transaction-level advisory lock.

The advisory lock is derived from the request ID and serializes concurrent requests using the same identifier.

The function checks for an existing booking before attempting to reserve a seat. An identical request returns the existing booking ID, while reuse of the request ID with different passenger or trip details is rejected.

For new requests, the conditional UPDATE increments reserved_seats only when the trip is scheduled and reserved_seats is below capacity.

PostgreSQL acquires a row-level lock during the UPDATE. Under READ COMMITTED isolation, a competing UPDATE waits for the first transaction to finish and re-evaluates its condition.

The booking is inserted within the same transaction. The function does not perform COMMIT internally.

The database also enforces capacity constraints, request ID uniqueness and referential integrity.

## Single-session verification

The supplied check.sql completed successfully.

Observed output:

    Single-session checks passed. Existing experiment data was restored.

The checks cover:

- Successful booking and returned booking ID.
- Idempotent retries when the trip is full or cancelled.
- Rejection of conflicting request IDs.
- Rejection of full, cancelled and missing trips.
- Multiple successful bookings within capacity.
- Rollback after a simulated later failure.
- Agreement between booking and reservation counts.

After the test transaction rolled back, all four trips had zero reservations and zero bookings.

[Single-session test output](single-session-tests.txt)

## Concurrency experiments

The following experiments were performed manually using two separate PostgreSQL sessions. Booking data and reservation counters were reset between experiments.

### Experiment 1 – Competing requests with commit

Session A:

    BEGIN;
    SELECT lab09.book('race-A', 'passenger-A', 'T-LAST');

Session B:

    BEGIN;
    SELECT lab09.book('race-B', 'passenger-B', 'T-LAST');

Session B waited while Session A held the row lock.

Session A:

    COMMIT;

Session B returned:

    ERROR: P0001: Trip unavailable: T-LAST
    CONTEXT: PL/pgSQL function lab09.book(text,text,text) line 45 at RAISE

Session B:

    ROLLBACK;

Observed final booking:

| ID | Request ID | Passenger | Trip |
|---:|---|---|---|
| 1 | race-A | passenger-A | T-LAST |

Final trip state:

| Capacity | Reserved seats | Booking count | Counts agree |
|---:|---:|---:|---|
| 1 | 1 | 1 | true |

Result: PASS.

The second request was rejected after the first transaction committed. The capacity invariant was preserved.

### Experiment 2 – Competing requests with rollback

Session A:

    BEGIN;
    SELECT lab09.book('rollback-A', 'passenger-A', 'T-LAST');

Session B:

    BEGIN;
    SELECT lab09.book('rollback-B', 'passenger-B', 'T-LAST');

Session A:

    ROLLBACK;

Session B returned:

    book
    ------
        2
    (1 row)

Session B:

    COMMIT;

Observed final booking:

| ID | Request ID | Passenger | Trip |
|---:|---|---|---|
| 2 | rollback-B | passenger-B | T-LAST |

Final trip state:

| Capacity | Reserved seats | Booking count | Counts agree |
|---:|---:|---:|---|
| 1 | 1 | 1 | true |

Result: PASS.

The first transaction's rollback did not leave a booking or reserved seat behind. The second request successfully acquired the available seat.

The booking ID is 2 because PostgreSQL identity sequence increments are not rolled back.

### Experiment 3 – Concurrent identical requests

Both sessions executed:

    BEGIN;
    SELECT lab09.book('retry-001', 'passenger-A', 'T-LAST');

Session A committed before Session B completed its request.

Both sessions returned:

    book
    ------
        1
    (1 row)

Both transactions committed successfully.

Observed final booking:

| ID | Request ID | Passenger | Trip |
|---:|---|---|---|
| 1 | retry-001 | passenger-A | T-LAST |

Final trip state:

| Capacity | Reserved seats | Booking count | Counts agree |
|---:|---:|---:|---|
| 1 | 1 | 1 | true |

Result: PASS.

Both requests returned the same booking ID without reserving an additional seat.

## Summary of observed results

| Experiment | Outcome | Reserved seats | Bookings |
|---|---|---:|---:|
| Competing requests, commit | A succeeds; B rejected with P0001 | 1 | 1 |
| Competing requests, rollback | B succeeds | 1 | 1 |
| Identical requests | Both return booking ID 1 | 1 | 1 |

All three experiments preserved the booking and capacity invariants. All four trips reported counts_agree = true after each experiment.

## Design decision and alternatives

A conditional UPDATE was selected instead of a separate read followed by an unconditional write.

A separate read can become stale when concurrent transactions observe the same available capacity. The conditional UPDATE combines the availability check and reservation change in one database statement.

Explicit row locking with SELECT FOR UPDATE is a valid alternative, but the conditional UPDATE is simpler for this particular operation.

Table-level locking would unnecessarily serialize bookings for unrelated trips.

The request-specific advisory lock complements the row-level locking mechanism by serializing retries of the same logical request.

## Reproduction

Start PostgreSQL:

    docker compose up -d --wait postgres

Reset the fixture and load the booking function:

    docker compose exec -T postgres bash /lab/run.sh reset
    docker compose exec -T postgres bash /lab/run.sh load

Run the supplied single-session checks:

    docker compose exec -T postgres bash /lab/run.sh check

For concurrency testing, open two terminals and connect in each:

    docker compose exec postgres psql -X -U mobility -d mobility_l09 -v ON_ERROR_STOP=1 -v VERBOSITY=verbose

Before each experiment, ensure both sessions have completed their transactions, then reset the booking data:

    TRUNCATE lab09.bookings RESTART IDENTITY;
    UPDATE lab09.trips SET reserved_seats = 0;

Follow the session order described above.

Inspect the final database state:

    docker compose exec -T postgres bash /lab/run.sh inspect

## Implementation references

- [Booking function](../sql/book.sql)
- [Database schema and fixture](../database/setup.sql)
- [Single-session checks](../sql/check.sql)
- [Database invariant inspection](../sql/inspect.sql)
- [Docker configuration](../compose.yaml)

## Environment adjustment

The original postgres:17 image failed to start after an interrupted image download and reported a damaged shared library.

The Docker configuration was changed to postgres:17-bookworm, reusing an existing PostgreSQL 17 image. Database initialization and the subsequent tests succeeded with this configuration.

## Limitations and next steps

The experiments cover the selected booking operation under PostgreSQL's default READ COMMITTED isolation.

The concurrency tests were performed manually rather than through an automated concurrent test harness.

The solution assumes that application booking operations use the booking function. Direct writes to the underlying tables could bypass the booking-count invariant.

Higher isolation levels, deadlock handling, transaction retry policies, advisory-lock contention and large concurrent workloads were not evaluated.

A useful next step would be to automate the concurrency experiments and repeat them with many competing requests.

The additional locking and isolation experiments from the full weekly lab were outside the selected scope of Compulsory Assignment 2.