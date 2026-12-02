
load("/scripts/lecture05/search.js");

const input = {
    cityId: "CPH",
    fromStopId: "STOP-NORREPORT",
    toStopId: "STOP-AIRPORT",
    start: new Date("2026-10-02T06:00:00Z"),
    end: new Date("2026-10-02T07:00:00Z")
};

const cases = [
    ["Normal search", input, ["LAB05-T-OK"]],

    ["Exclusive end", {
        ...input,
        end: new Date("2026-10-02T06:20:00Z")
    }, []],

    ["Inclusive start", {
        ...input,
        start: new Date("2026-10-02T06:20:00Z")
    }, ["LAB05-T-OK"]],

    ["Reverse direction", {
        ...input,
        fromStopId: "STOP-AIRPORT",
        toStopId: "STOP-NORREPORT"
    }, ["LAB05-T-E"]],

    ["Different date", {
        ...input,
        start: new Date("2026-10-03T06:00:00Z"),
        end: new Date("2026-10-03T07:00:00Z")
    }, ["LAB05-T-F"]],

    ["No matching destination", {
        ...input,
        toStopId: "STOP-NO-MATCH"
    }, []]
];

for (const [name, query, expected] of cases) {
    const result = search(query);
    const actual = result.map(item => item.tripId);

    if (JSON.stringify(actual) !== JSON.stringify(expected)) {
        throw new Error(name + " FAILED: " + JSON.stringify(actual));
    }

    print("PASS: " + name);
    printjson(result);
}

for (const invalid of [
    { ...input, end: input.start },
    { ...input, toStopId: "" }
]) {
    let rejected = false;

    try {
        search(invalid);
    } catch (error) {
        rejected = error.message === "Invalid search input";
    }

    if (!rejected) {
        throw new Error("Invalid input was accepted");
    }

    print("PASS: Invalid input rejected");
}

print("All search tests passed.");
