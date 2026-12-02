
const collection = db.getSiblingDB("mobility").journey_search;

function search(query) {
    const ids = ["cityId", "fromStopId", "toStopId"];

    if (!query || ids.some(key =>
        typeof query[key] !== "string" ||
        query[key].trim() === ""
    )) {
        throw new Error("Invalid search input");
    }

    if (!(query.start instanceof Date) ||
        !(query.end instanceof Date) ||
        !Number.isFinite(query.start.getTime()) ||
        !Number.isFinite(query.end.getTime()) ||
        query.end <= query.start) {
        throw new Error("Invalid search input");
    }

    const timeRange = {
        $gte: query.start,
        $lt: query.end
    };

    return collection.aggregate([
        {
            $match: {
                _id: /^LAB05:/,
                cityId: query.cityId,
                fromStopId: query.fromStopId,
                toStopId: query.toStopId,
                departures: {
                    $elemMatch: {
                        status: "Scheduled",
                        departureUtc: timeRange
                    }
                }
            }
        },
        { $unwind: "$departures" },
        {
            $match: {
                "departures.status": "Scheduled",
                "departures.departureUtc": timeRange
            }
        },
        {
            $project: {
                _id: 0,
                cityId: 1,
                routeId: 1,
                fromStopId: 1,
                toStopId: 1,
                tripId: "$departures.tripId",
                departureUtc: "$departures.departureUtc",
                arrivalUtc: "$departures.arrivalUtc",
                availableSeats: "$departures.availableSeats",
                price: 1,
                currency: 1
            }
        },
        { $sort: { departureUtc: 1 } }
    ]).toArray();
}
