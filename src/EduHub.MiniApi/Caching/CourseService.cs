using System.Text.Json;
using EduHub.MiniApi.Data;
using Microsoft.Extensions.Caching.Distributed;

namespace EduHub.MiniApi.Caching;

/// <summary>Result of a cached read: the data plus whether it came from the cache (HIT) or the database (MISS).</summary>
public record CourseListResult(IReadOnlyList<CourseDto> Courses, bool FromCache);

/// <summary>
/// Cache-aside for the course list (slide "Cache danh sách khoá học EduHub").
/// Program.cs registers this class; it receives the repository, the cache and a logger.
/// </summary>
public sealed class CourseService(IEduHubRepository repo, IDistributedCache cache, ILogger<CourseService> logger)
{
    public const string ListKey = "courses:list";
    private static readonly TimeSpan ListTtl = TimeSpan.FromSeconds(60);

    public async Task<CourseListResult> GetCoursesAsync(CancellationToken ct = default)
    {
        try
        {
            var json = await cache.GetStringAsync(ListKey, ct);
            if (json is not null)
            {
                var cached = JsonSerializer.Deserialize<List<CourseDto>>(json);
                if (cached is not null)
                    return new CourseListResult(cached, FromCache: true);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis GET failed for key {Key}; falling back to database.", ListKey);
        }

        var courses = await repo.GetCoursesAsync(ct);

        try
        {
            var json = JsonSerializer.Serialize(courses);
            await cache.SetStringAsync(
                ListKey,
                json,
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ListTtl },
                ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis SET failed for key {Key}; continuing without cache.", ListKey);
        }

        return new CourseListResult(courses, FromCache: false);
    }

    public async Task InvalidateAsync(CancellationToken ct = default)
    {
        try
        {
            await cache.RemoveAsync(ListKey, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis REMOVE failed for key {Key}; ignoring cache invalidation error.", ListKey);
        }
    }
}