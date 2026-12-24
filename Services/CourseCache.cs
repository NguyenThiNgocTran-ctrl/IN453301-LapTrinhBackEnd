using System.Text.Json;
using EduHub.Api.Dtos;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;

namespace EduHub.Api.Services;

/// <summary>
/// Cache for course reads (see ICourseCache). CourseService and RegistrationService already call these methods in
/// the right places; right now every method just goes to the database. Your work is in this file: T1 and T2.
/// </summary>
public sealed class CourseCache : ICourseCache
{
    // Lists are cached under "courses:list:v<version>:<search>:<page>:<size>"; changing the version in Redis abandons
    // all old lists at once (they expire by TTL). This is how many keys are invalidated without scanning for them.
    private const string VersionKey = "courses:list:version";

    private readonly IMemoryCache _memory;
    private readonly IDistributedCache _distributed;
    private readonly ILogger<CourseCache> _logger;

    public CourseCache(IMemoryCache memory, IDistributedCache distributed, ILogger<CourseCache> logger)
    {
        _memory = memory;
        _distributed = distributed;
        _logger = logger;
    }

    private static string DetailKey(int id) => $"course:{id}";

    // ---- ch3b-T1: IMemoryCache, cache-aside ----

    public async Task<CourseDetailDto?> GetOrLoadDetailAsync(int id, Func<Task<CourseDetailDto?>> load)
    {
        var key = DetailKey(id);
        if (_memory.TryGetValue(key, out CourseDetailDto? cached))
            return cached;

        var item = await load();
        if (item is not null)
        {
            _memory.Set(key, item, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5),
                SlidingExpiration = TimeSpan.FromMinutes(1)
            });
        }

        return item;
    }

    public void RemoveDetail(int id)
    {
        _memory.Remove(DetailKey(id));
    }

    // ---- ch3b-T2: IDistributedCache (Redis), cache-aside with a version key ----

    public async Task<IReadOnlyList<CourseDetailDto>> GetOrLoadListAsync(
        string? search, int page, int size, Func<Task<IReadOnlyList<CourseDetailDto>>> load)
    {
        var term = Uri.EscapeDataString((search ?? "").Trim().ToLowerInvariant());
        if (term.Length > 100)
            return await load();

        string key;
        try
        {
            var version = await _distributed.GetStringAsync(VersionKey) ?? "0";
            key = $"courses:list:v{version}:{term}:{page}:{size}";

            var json = await _distributed.GetStringAsync(key);
            if (json is not null)
            {
                var cached = JsonSerializer.Deserialize<List<CourseDetailDto>>(json);
                if (cached is not null)
                    return cached;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis read failed for course list; falling back to database.");
            return await load();
        }

        var list = await load();

        try
        {
            await _distributed.SetStringAsync(
                key,
                JsonSerializer.Serialize(list),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
                });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis write failed for key {CacheKey}.", key);
        }

        return list;
    }

    public async Task InvalidateListsAsync()
    {
        try
        {
            await _distributed.SetStringAsync(
                VersionKey,
                Guid.NewGuid().ToString("N"),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1)
                });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis invalidation failed for {VersionKey}.", VersionKey);
        }
    }
}