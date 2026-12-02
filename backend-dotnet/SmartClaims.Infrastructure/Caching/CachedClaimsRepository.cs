    private readonly IDatabase _redisDb;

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
            // Another request is currently querying PostgreSQL—wait briefly and read from Redis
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
