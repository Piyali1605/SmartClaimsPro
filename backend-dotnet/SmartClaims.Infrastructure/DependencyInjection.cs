using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmartClaims.Domain.Interfaces;
using SmartClaims.Infrastructure.Caching;
using SmartClaims.Infrastructure.Messaging;
using SmartClaims.Infrastructure.Persistence;
using StackExchange.Redis;

namespace SmartClaims.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Register Redis Distributed Cache
       string redisConn = configuration["Redis:Connection"] ?? "localhost:6379";

        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConn));

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConn;
            options.InstanceName = "SmartClaims_";
        });

        services.AddScoped<PostgresClaimsRepository>();
        services.AddScoped<IClaimsRepository>(sp =>
        {
            var innerRepo = sp.GetRequiredService<PostgresClaimsRepository>();
            var cache = sp.GetRequiredService<IDistributedCache>();
            var redis = sp.GetRequiredService<IConnectionMultiplexer>();
            var logger = sp.GetRequiredService<ILogger<CachedClaimsRepository>>();
            return new CachedClaimsRepository(innerRepo, cache, redis, logger);
        });

        services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
        return services;
}
