
using System.Diagnostics;
using MongoDB.Bson;
using MongoDB.Driver;
using StackExchange.Redis;

var source = new MongoJourneySearch();

var request = new SearchRequest(
    "CPH",
    "STOP-NORREPORT",
    "STOP-AIRPORT",
    DateTimeOffset.Parse("2026-10-02T06:00:00Z"),
    DateTimeOffset.Parse("2026-10-02T07:00:00Z"));

ConnectionMultiplexer? connection = null;

try
{
    connection = await ConnectionMultiplexer.ConnectAsync(
        "127.0.0.1:6379,connectTimeout=1000," +
        "syncTimeout=1000,asyncTimeout=1000,connectRetry=0");
}
catch (RedisException)
{
    Console.WriteLine("Redis connection failed");
}

using var redis = connection;

var database = redis?.GetDatabase();
var cached = new CachedJourneySearch(source, database);

async Task<List<Journey>> Run(
    string name, SearchRequest query)
{
    Console.WriteLine($"\n--- {name} ---");

    int before = source.Calls;
    var timer = Stopwatch.StartNew();

    var result = await cached.Search(query);

    timer.Stop();

    Console.WriteLine(
        $"Trips: [{string.Join(", ", result.Select(x => x.TripId))}]");

    Console.WriteLine(
        $"MongoDB calls: {source.Calls - before}");

    Console.WriteLine(
        $"Elapsed: {timer.Elapsed.TotalMilliseconds:F2} ms");

    return result;
}

void Check(bool condition, string name)
{
    if (!condition)
        throw new Exception($"FAILED: {name}");

    Console.WriteLine($"PASS: {name}");
}

// Test Redis outage separately.
if (database == null)
{
    var fallback = await Run("Redis fallback", request);

    Check(source.Calls == 1, "MongoDB fallback used");
    Check(fallback.Count == 1, "Journey returned");

    return;
}

await cached.Invalidate(request);

var first = await Run("First search", request);

Check(first.Count == 1 &&
      first[0].TripId == "LAB05-T-OK",
      "Correct initial result");

Check(source.Calls == 1, "First search calls MongoDB");

var second = await Run("Repeated search", request);

Check(source.Calls == 1 &&
      first.SequenceEqual(second),
      "Cache hit avoids MongoDB");

// Cache empty results too.
var emptyRequest = request with
{
    ToStopId = "STOP-NO-MATCH"
};

await cached.Invalidate(emptyRequest);

var empty1 = await Run("Empty search", emptyRequest);
int emptyCalls = source.Calls;
var empty2 = await Run("Repeated empty search", emptyRequest);

Check(empty1.Count == 0 &&
      empty2.Count == 0 &&
      source.Calls == emptyCalls,
      "Empty results cached");

// Refresh the cache before changing the source.
await cached.Invalidate(request);
await Run("Refresh before cancellation", request);

// Cancel the trip in MongoDB.
var collection = new MongoClient(
    "mongodb://127.0.0.1:27017")
    .GetDatabase("mobility")
    .GetCollection<BsonDocument>("journey_search");

var filter = Builders<BsonDocument>.Filter.Regex(
    "_id", new BsonRegularExpression("^LAB05:"))
    & Builders<BsonDocument>.Filter.Eq(
        "departures.tripId", "LAB05-T-OK");

var update = Builders<BsonDocument>.Update.Set(
    "departures.$[trip].status", "Cancelled");

var options = new UpdateOptions
{
    ArrayFilters = new[]
    {
        new BsonDocumentArrayFilterDefinition<BsonDocument>(
            new BsonDocument("trip.tripId", "LAB05-T-OK"))
    }
};

var changed = await collection.UpdateManyAsync(
    filter, update, options);

Console.WriteLine(
    $"\nSource documents modified: {changed.ModifiedCount}");

Check(changed.ModifiedCount == 2,
    "Both source documents cancelled");

var stale = await Run("Search after source change", request);

Check(stale.Count == 1, "Cached result is stale");

await cached.Invalidate(request);

var fresh = await Run("Search after invalidation", request);

Check(fresh.Count == 0, "Cancellation visible");

// Demonstrate TTL expiry.
Console.WriteLine("\nWaiting 21 seconds for TTL expiry...");
await Task.Delay(TimeSpan.FromSeconds(21));

int beforeExpiry = source.Calls;

await Run("Search after TTL expiry", request);

Check(source.Calls == beforeExpiry + 1,
    "Expired cache entry fetched again");

Console.WriteLine("\nAll cache tests passed.");
