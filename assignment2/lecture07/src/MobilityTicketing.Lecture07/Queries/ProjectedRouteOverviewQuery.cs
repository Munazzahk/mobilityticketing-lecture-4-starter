
using Microsoft.EntityFrameworkCore;
using MobilityTicketing.Lecture07.Data;
using MobilityTicketing.Lecture07.Contracts;

namespace MobilityTicketing.Lecture07.Queries;

public static class ProjectedRouteOverviewQuery
{
    public static async Task<List<RouteOverviewDto>> ExecuteAsync(
        LectureDbContext db,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken ct = default)
    {
        LabWindow.Validate(fromUtc, toUtc);

        return await db.Routes
            .AsNoTracking()
            .OrderBy(route => route.Id)
            .Select(route => new RouteOverviewDto(
                route.Id,
                route.Name,

                route.Trips.Count(trip =>
                    trip.Status == "Scheduled" &&
                    trip.DepartureUtc >= fromUtc &&
                    trip.DepartureUtc < toUtc),

                route.Trips
                    .Where(trip =>
                        trip.Status == "Scheduled" &&
                        trip.DepartureUtc >= fromUtc &&
                        trip.DepartureUtc < toUtc)
                    .Select(trip => (DateTime?)trip.DepartureUtc)
                    .Min()
            ))
            .ToListAsync(ct);
    }
}
