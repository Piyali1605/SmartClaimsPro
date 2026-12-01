using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SmartClaims.Domain.Entities;
using SmartClaims.Domain.Interfaces;

namespace SmartClaims.Infrastructure.Caching;

public class CachedClaimsRepository : IClaimsRepository
{
    private readonly IClaimsRepository _innerRepository;
    private readonly IDistributedCache _cache;
    private readonly ILogger<CachedClaimsRepository> _logger;

    public CachedClaimsRepository(
        IClaimsRepository innerRepository,
        IDistributedCache cache,
        ILogger<CachedClaimsRepository> logger)
    {
        _innerRepository = innerRepository;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IEnumerable<InsurancePolicy>> SearchPoliciesAsync(string? keyword)
    {
        string normalizedKey = string.IsNullOrWhiteSpace(keyword) ? "all" : keyword.Trim().ToLowerInvariant();
        string cacheKey = $"policies:{normalizedKey}";

        // TODO 1: Check Redis first using _cache.GetStringAsync(cacheKey)
        string? cachedJson = await _cache.GetStringAsync(cacheKey);
        if (!string.IsNullOrEmpty(cachedJson))
        {
            _logger.LogInformation("[Redis CACHE HIT] Key: {CacheKey}", cacheKey);
            return JsonSerializer.Deserialize<List<InsurancePolicy>>(cachedJson) ?? new List<InsurancePolicy>();
        }

        _logger.LogInformation("[Redis CACHE MISS] Key: {CacheKey} -> Querying PostgreSQL", cacheKey);
        var policies = (await _innerRepository.SearchPoliciesAsync(keyword)).ToList();

        // TODO 2: Save serialized JSON into Redis with a 5-minute TTL using _cache.SetStringAsync(...)
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        };

       await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(policies), options);
        return policies;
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

        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        };
        await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(ratios), options);

        return ratios;
    }

    public Task<string?> ValidateUserAndGetRoleAsync(string username, string password)
    {
        // Never cache credential checks—always delegate straight to PostgreSQL
        return _innerRepository.ValidateUserAndGetRoleAsync(username, password);
    }


    public async Task InvalidateCatalogCacheAsync()
{
    await _cache.RemoveAsync("policies:all");
    await _cache.RemoveAsync("ratios:all");
    _logger.LogInformation("[Redis CACHE INVALIDATED] Evicted policies:all and ratios:all");
}

}
