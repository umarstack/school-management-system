using Microsoft.Extensions.Caching.Memory;

namespace SchoolManagementSystem.Services;

public interface ICacheService
{
    Task<T?> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null);
    void Remove(string key);
    void ClearByPattern(string pattern);
}

public class CacheService : ICacheService
{
    private readonly IMemoryCache _cache;
    private static readonly TimeSpan DefaultExpiration = TimeSpan.FromMinutes(5);
    private static readonly HashSet<string> Keys = new();

    public CacheService(IMemoryCache cache)
    {
        _cache = cache;
    }

    public async Task<T?> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null)
    {
        if (_cache.TryGetValue(key, out T? cached))
            return cached;

        var result = await factory();
        if (result is null)
            return default;

        var expiry = expiration ?? DefaultExpiration;
        _cache.Set(key, result, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiry,
            SlidingExpiration = TimeSpan.FromMinutes(1),
            Priority = CacheItemPriority.Normal
        });

        lock (Keys) { Keys.Add(key); }
        return result;
    }

    public void Remove(string key)
    {
        _cache.Remove(key);
        lock (Keys) { Keys.Remove(key); }
    }

    public void ClearByPattern(string pattern)
    {
        lock (Keys)
        {
            var toRemove = Keys.Where(k => k.Contains(pattern, StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (var key in toRemove)
            {
                _cache.Remove(key);
                Keys.Remove(key);
            }
        }
    }
}

public static class CacheKeys
{
    public const string DashboardStats = "Dashboard_Stats";
    public const string StudentCount = "Student_Count";
    public const string TeacherCount = "Teacher_Count";
    public const string CourseDistribution = "Course_Distribution";
    public const string RecentActivity = "Recent_Activity";

    public static string StudentDetail(int id) => $"Student_Detail_{id}";
    public static string StudentList(int page, int size, string? q, string? sort) =>
        $"Student_List_{page}_{size}_{q ?? "all"}_{sort ?? "name"}";
}

