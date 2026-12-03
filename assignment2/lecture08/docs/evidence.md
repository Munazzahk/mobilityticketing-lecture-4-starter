# Lecture 8 – Query Optimization

## Objective

Optimize the departure-search query for scheduled trips belonging to a selected route and UTC calendar day, while preserving the original result columns, ordering and LIMIT.

The fixture contains 120,008 trips. R-0 is a high-density route, while R-7 is a lower-density route. Both routes were tested to evaluate the effect of different data distributions.

## Query rewrite

The baseline converts each departure timestamp to a UTC calendar date before comparing it with the requested date.

The candidate replaces this expression with a half-open UTC timestamp range:

- Departure timestamp greater than or equal to the start of the requested UTC day.
- Departure timestamp strictly less than the start of the following UTC day.

This makes the time predicate suitable for a conventional B-tree range scan while preserving the original UTC date semantics.

The original baseline query and fixture were left unchanged.

## Experimental method

Four configurations were evaluated independently:

1. Original baseline query without additional indexes.
2. Rewritten candidate query without additional indexes.
3. Candidate query with a route_id index.
4. Candidate query with a composite partial index.

Each configuration was measured for R-7 and R-0 using the supplied measurement helper, with one warm-up followed by five recorded executions.

The measurements below represent PostgreSQL execution time, not end-to-end application latency.

## Performance results

All times are in milliseconds.

| Configuration | Route | Median | Minimum | Maximum |
|---|---|---:|---:|---:|
| Baseline | R-7 | 16.834 | 14.091 | 24.021 |
| Baseline | R-0 | 38.378 | 34.994 | 39.994 |
| Rewrite without index | R-7 | 10.460 | 9.965 | 17.292 |
| Rewrite without index | R-0 | 23.569 | 20.643 | 54.189 |
| Route-only index | R-7 | 2.873 | 2.657 | 2.964 |
| Route-only index | R-0 | 10.569 | 10.446 | 13.832 |
| Composite partial index | R-7 | 0.179 | 0.175 | 0.300 |
| Composite partial index | R-0 | 0.291 | 0.181 | 0.325 |

Compared with the baseline, the final configuration reduced median execution time by approximately 98.94% for R-7 and 99.24% for R-0.

## Execution plan comparison

The following buffer counts are taken from the first recorded execution of each configuration and exclude planning buffers.

| Configuration | R-7 scan | R-0 scan | R-7 buffer hits | R-0 buffer hits |
|---|---|---|---:|---:|
| Baseline | Sequential | Sequential | 1007 | 1007 |
| Rewrite without index | Sequential | Sequential | 1007 | 1007 |
| Route-only index | Bitmap Heap | Sequential | 1011 | 1007 |
| Composite partial index | Index Scan | Index Scan | 23 | 24 |

The query rewrite alone improved median execution time but did not eliminate the sequential scan or sorting.

The route-only index improved R-7 by allowing a bitmap index scan. However, PostgreSQL still selected a sequential scan for R-0 because of its high route frequency.

Although R-0 execution time was lower during the route-only experiment, its execution plan did not use the index. Therefore, the improvement cannot be attributed directly to that index.

The composite partial index eliminated the separate sorting operation and allowed PostgreSQL to retrieve the first 20 matching departures directly in the requested order.

## Index size and trade-offs

| Index | Size |
|---|---:|
| Existing primary key | 2640 kB |
| Route-only index | 832 kB |
| Composite partial index | 4408 kB |

The composite partial index requires approximately 5.3 times the storage of the route-only index.

It also introduces index maintenance costs for inserts, deletes and relevant updates. Changing a trip from Scheduled to Cancelled removes its entry from the partial index.

However, its substantially lower execution time and buffer usage justify the additional storage for the selected departure-search workload.

## Final design decision

Retain the rewritten query and the composite partial B-tree index on:

- route_id
- scheduled_departure_utc
- id

The index includes only rows where status = 'Scheduled'.

The column order supports route equality filtering, timestamp range filtering and the required result ordering.

The route-only index is not retained because it provides inconsistent benefits across the two route distributions and still requires filtering and sorting.

## Correctness

All four correctness checks passed before and after the index experiments.

| Route | LIMIT | Matching rows |
|---|---|---:|
| R-7 | 20 | 20 |
| R-7 | NULL | 38 |
| R-0 | 20 | 20 |
| R-0 | NULL | 991 |

The candidate returned the same rows in the same order as the baseline, including the fixture's UTC midnight boundary cases.

## Implementation

- [Original baseline](../queries/baseline.sql)
- [Optimized candidate](../queries/candidate.sql)
- [Route-only index experiment](../queries/indexes-route-only.sql)
- [Final composite partial index](../queries/indexes.sql)

## Recorded evidence

### Baseline

- [R-7](baseline-r7.txt)
- [R-0](baseline-r0.txt)

### Rewrite without index

- [R-7](candidate-no-index-r7.txt)
- [R-0](candidate-no-index-r0.txt)

### Route-only index

- [R-7](candidate-route-index-r7.txt)
- [R-0](candidate-route-index-r0.txt)
- [Index size](route-index-size.txt)

### Composite partial index

- [R-7](candidate-composite-index-r7.txt)
- [R-0](candidate-composite-index-r0.txt)
- [Index size](composite-index-size.txt)

### Correctness

- [Initial correctness checks](correctness-results.txt)
- [Final correctness checks](final-correctness-results.txt)

## Limitations and next steps

The experiments use a synthetic fixture, two route distributions and a single UTC query day. The measurements represent warmed database execution and do not establish production latency.

Index maintenance overhead was considered but not measured.

A useful next step would be to measure performance across additional dates, concurrent requests and a workload containing frequent trip updates and cancellations.

Partitioning was not investigated at the moment - to be implemented