
load("/scripts/lecture05/search.js");

const journeys = db.getSiblingDB("mobility").journey_search;

const input = {
    cityId: "CPH",
    fromStopId: "STOP-NORREPORT",
    toStopId: "STOP-AIRPORT",
    start: new Date("2026-10-02T06:00:00Z"),
    end: new Date("2026-10-02T07:00:00Z")
};

function cancelTrip(tripId) {
    return journeys.updateMany(
        {
            _id: /^LAB05:/,
            "departures.tripId": tripId
        },
        {
            $set: {
                "departures.$[trip].status": "Cancelled"
            }
        },
        {
            arrayFilters: [
                { "trip.tripId": tripId }
            ]
        }
    );
}

print("Before cancellation:");
const before = search(input);
printjson(before);

if (!before.some(item => item.tripId === "LAB05-T-OK")) {
    throw new Error("Expected trip before cancellation");
}

print("First cancellation:");
const first = cancelTrip("LAB05-T-OK");
printjson(first);

if (first.matchedCount !== 2 || first.modifiedCount !== 2) {
    throw new Error("Expected two updated documents");
}

print("After cancellation:");
const after = search(input);
printjson(after);

if (after.length !== 0) {
    throw new Error("Cancelled trip still appears");
}

print("Repeated cancellation:");
const second = cancelTrip("LAB05-T-OK");
printjson(second);

if (second.matchedCount !== 2 || second.modifiedCount !== 0) {
    throw new Error("Repeated cancellation failed");
}

print("PASS: Cancellation and repeated update");
