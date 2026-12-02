using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SmartClaims.Domain.Entities;
using SmartClaims.Domain.Interfaces;
using StackExchange.Redis;

namespace SmartClaims.Infrastructure.Caching;

public class CachedClaimsRepository : IClaimsRepository
{
    private readonly IClaimsRepository _innerRepository;
    private readonly IDistributedCache _cache;
    private readonly IDatabase _redisDb;
    private readonly ILogger<CachedClaimsRepository> _logger;

    public CachedClaimsRepository(
        IClaimsRepository innerRepository,
        IDistributedCache cache,
        IConnectionMultiplexer redis,
        ILogger<CachedClaimsRepository> logger)
    {
        _innerRepository = innerRepository;
        _cache = cache;
        _redisDb = redis.GetDatabase();
        _logger = logger;
    }

    private static DistributedCacheEntryOptions CreateJitteredOptions(int baseSeconds = 300)
    {
        int jitter = Random.Shared.Next(-30, 31);
        return new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(baseSeconds + jitter)
        };
    }

    public async Task<IEnumerable<InsurancePolicy>> SearchPoliciesAsync(string? keyword)
    {
        string normalizedKey = string.IsNullOrWhiteSpace(keyword) ? "all" : keyword.Trim().ToLowerInvariant();
        string cacheKey = $"policies:{normalizedKey}";

        string? cachedJson = await _cache.GetStringAsync(cacheKey);
        if (!string.IsNullOrEmpty(cachedJson))
        {
            _logger.LogInformation("[Redis CACHE HIT] Key: {CacheKey}", cacheKey);
            return JsonSerializer.Deserialize<List<InsurancePolicy>>(cachedJson) ?? new List<InsurancePolicy>();
        }

        // Acquire Distributed Mutex Lock (SET NX PX 5000) to prevent Cache Stampede
        string lockKey = $"lock:{cacheKey}";
        bool lockAcquired = await _redisDb.StringSetAsync(lockKey, "1", TimeSpan.FromSeconds(5), When.NotExists);

        if (!lockAcquired)
        {
            await Task.Delay(50);
            cachedJson = await _cache.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedJson))
            {
                return JsonSerializer.Deserialize<List<InsurancePolicy>>(cachedJson) ?? new List<InsurancePolicy>();
            }
        }

        try
        {
            _logger.LogInformation("[Redis CACHE MISS] Key: {CacheKey} -> Querying PostgreSQL", cacheKey);
            var policies = (await _innerRepository.SearchPoliciesAsync(keyword)).ToList();
            await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(policies), CreateJitteredOptions());
            return policies;
        }
        finally
        {
            if (lockAcquired)
            {
                await _redisDb.KeyDeleteAsync(lockKey);
            }
        }
    }

    public async Task<IEnumerable<SettlementRatio>> GetSettlementRatiosAsync(string? category)
    {
        string normalizedKey = string.IsNullOrWhiteSpace(category) ? "all" : category.Trim().ToLowerInvariant();
        string cacheKey = $"ratios:{normalizedKey}";

        string? cachedJson = await _cache.GetStringAsync(cacheKey);
        if (!string.IsNullOrEmpty(cachedJson))
        {
            _logger.LogInformation("[Redis CACHE HIT] Key: {CacheKey}", cacheKey);
            return JsonSerializer.Deserialize<List<SettlementRatio>>(cachedJson) ?? new List<SettlementRatio>();
        }

        _logger.LogInformation("[Redis CACHE MISS] Key: {CacheKey} -> Querying PostgreSQL", cacheKey);
        var ratios = (await _innerRepository.GetSettlementRatiosAsync(category)).ToList();
        await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(ratios), CreateJitteredOptions());

        return ratios;
    }

    public Task<string?> ValidateUserAndGetRoleAsync(string username, string password)
    {
        return _innerRepository.ValidateUserAndGetRoleAsync(username, password);
    }

    public async Task InvalidateCatalogCacheAsync()
    {
        await _cache.RemoveAsync("policies:all");
        await _cache.RemoveAsync("ratios:all");
        _logger.LogInformation("[Redis CACHE INVALIDATED] Evicted policies:all and ratios:all");
    }
}
