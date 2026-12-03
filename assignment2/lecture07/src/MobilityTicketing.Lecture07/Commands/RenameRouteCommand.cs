
using Microsoft.EntityFrameworkCore;
using MobilityTicketing.Lecture07.Contracts;
using MobilityTicketing.Lecture07.Data;

namespace MobilityTicketing.Lecture07.Commands;

public static class RenameRouteCommand
{
    public static async Task<RenameResult> ExecuteAsync(
        string connection,
        string routeId,
        string name,
        CancellationToken ct = default)
    {
        DatabaseSession.RequireText(routeId, nameof(routeId));
        DatabaseSession.RequireText(name, nameof(name));

        return await DatabaseSession.WriteAsync(
            connection,
            $"rename:{routeId}",
            async db =>
            {
                var route = await db.Routes
                    .SingleOrDefaultAsync(
                        r => r.Id == routeId, ct);

                if (route == null)
                    return RenameResult.NotFound;

                route.Name = name.Trim();

                return RenameResult.Renamed;
            },
            ct);
    }
}
