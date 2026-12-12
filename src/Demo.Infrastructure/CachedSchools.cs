using System.Text.Json;
using Demo.Application;
using Demo.Domain;
using StackExchange.Redis;

namespace Demo.Infrastructure;

/// <summary>
/// Cache-aside decorator. Redis xatosida PostgreSQL asosiy manba bo'lib qoladi.
/// </summary>
public sealed class CachedSchools : ISchoolRepository
{
    private const string CacheKey = "demo:schools:v1";
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromSeconds(30);

    private readonly ISchoolRepository _repository;
    private readonly IConnectionMultiplexer _redis;

    public CachedSchools(
        ISchoolRepository repository,
        IConnectionMultiplexer redis)
    {
        _repository = repository;
        _redis = redis;
    }

    public async Task<IReadOnlyList<School>> List(
        CancellationToken cancellationToken)
    {
        var cache = _redis.GetDatabase();

        try
        {
            var value = await cache.StringGetAsync(CacheKey);

            if (value.HasValue &&
                JsonSerializer.Deserialize<List<School>>(value.ToString()) is { } schools)
            {
                return schools;
            }
        }
        catch (RedisException)
        {
            // Cache mavjud bo'lmasa, DB orqali davom etamiz.
        }
        catch (JsonException)
        {
            // Eski yoki buzilgan cache formatini DBdan yangilaymiz.
        }

        var rows = await _repository.List(cancellationToken);

        try
        {
            await cache.StringSetAsync(
                CacheKey,
                JsonSerializer.Serialize(rows),
                CacheLifetime);
        }
        catch (RedisException)
        {
            // Cache yozuvi biznes so'rovini muvaffaqiyatsiz qilmasligi kerak.
        }

        return rows;
    }

    public async Task Add(School school, CancellationToken cancellationToken)
    {
        await _repository.Add(school, cancellationToken);

        try
        {
            await _redis.GetDatabase().KeyDeleteAsync(CacheKey);
        }
        catch (RedisException)
        {
            // Best effort invalidation. TTL eskirgan qiymatni chegaralaydi.
        }
    }
}
