
using System.Text.Json;
using StackExchange.Redis;

public sealed class CachedJourneySearch
{
    private readonly MongoJourneySearch source;
    private readonly IDatabase? cache;

    private static readonly TimeSpan Ttl =
        TimeSpan.FromSeconds(20);

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private record CacheEntry(
        int SchemaVersion,
        DateTimeOffset CachedAtUtc,
        List<Journey> Items);

    public CachedJourneySearch(
        MongoJourneySearch source,
        IDatabase? cache)
    {
        this.source = source;
        this.cache = cache;
    }

    public static string BuildKey(SearchRequest q)
    {
        if (string.IsNullOrWhiteSpace(q.CityId) ||
            string.IsNullOrWhiteSpace(q.FromStopId) ||
            string.IsNullOrWhiteSpace(q.ToStopId) ||
            q.End <= q.Start)
        {
            throw new ArgumentException("Invalid search input");
        }

        return string.Join(":",
            "search:LAB06:v2",
            Uri.EscapeDataString(q.CityId),
            Uri.EscapeDataString(q.FromStopId),
            Uri.EscapeDataString(q.ToStopId),
            q.Start.UtcDateTime.Ticks,
            q.End.UtcDateTime.Ticks);
    }

    public async Task<List<Journey>> Search(SearchRequest q)
    {
        var key = BuildKey(q);

        if (cache != null)
        {
            try
            {
                var value = await cache.StringGetAsync(key);

                if (value.HasValue)
                {
                    var entry = JsonSerializer.Deserialize<CacheEntry>(
                        value.ToString(), JsonOptions);

                    if (entry != null &&
                        entry.SchemaVersion == 2 &&
                        entry.CachedAtUtc != default &&
                        entry.Items != null &&
                        entry.Items.All(item => item != null))
                    {
                        Console.WriteLine("CACHE HIT");
                        return entry.Items;
                    }
                }
            }
            catch (JsonException)
            {
                Console.WriteLine("Invalid cache entry");
            }
            catch (RedisException)
            {
                Console.WriteLine("Redis unavailable");
            }
        }

        Console.WriteLine("CACHE MISS");

        // MongoDB errors are not hidden.
        var result = await source.Fetch(q);

        if (cache != null)
        {
            try
            {
                var entry = new CacheEntry(
                    2,
                    DateTimeOffset.UtcNow,
                    result);

                await cache.StringSetAsync(
                    key,
                    JsonSerializer.Serialize(entry, JsonOptions),
                    Ttl);
            }
            catch (RedisException)
            {
                Console.WriteLine("Cache write failed");
            }
        }

        return result;
    }

    public async Task Invalidate(SearchRequest q)
    {
        if (cache != null)
        {
            await cache.KeyDeleteAsync(BuildKey(q));
        }
    }
}
