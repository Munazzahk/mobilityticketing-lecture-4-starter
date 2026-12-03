# Lecture 7 – Database Design Optimization

## Design decision

The route overview is a read-heavy access pattern that requires route identifiers, route names, scheduled departure counts and the earliest matching departure.

The baseline uses lazy loading, retrieving routes first and then loading trips separately for each route. This creates an N+1 query problem and materializes entities that are not needed by the caller.

I replaced this approach with an EF Core projection that performs filtering, counting and minimum departure calculation in PostgreSQL. The query returns DTOs directly and preserves routes without matching departures.

## Alternatives and trade-offs

Lazy loading is convenient for navigating related entities, but its database roundtrips increase with the number of routes.

A stored or materialized read model could reduce repeated aggregation work, but would introduce additional storage, synchronization and freshness concerns.

Projection was selected because the live route overview must reflect current source data without requiring a separate refresh process.

The trade-off is that PostgreSQL performs the aggregation on every request. Further execution-plan analysis and timing measurements could determine whether additional indexing or precomputation would be beneficial.

## Scope

The live route overview, cancellation and route renaming are implemented and tested. Booking and published snapshots are outside the selected scope for Compulsory Assignment 2 and remain unimplemented.