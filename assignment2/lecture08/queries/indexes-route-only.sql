drop index if exists lab08.idx_trips_route;
drop index if exists lab08.idx_trips_scheduled_departure;

create index idx_trips_route
on lab08.trips (route_id);

analyze lab08.trips;
