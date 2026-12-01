using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmartClaims.Domain.Interfaces;
using SmartClaims.Infrastructure.Caching;
using SmartClaims.Infrastructure.Messaging;
using SmartClaims.Infrastructure.Persistence;

namespace SmartClaims.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Register Redis Distributed Cache
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration["Redis:Connection"] ?? "localhost:6379";
            options.InstanceName = "SmartClaims_";
        });

        // Register concrete Postgres repository and wrap it with CachedClaimsRepository (Decorator Pattern)
        services.AddScoped<PostgresClaimsRepository>();
        services.AddScoped<IClaimsRepository>(sp =>
        {
            var innerRepo = sp.GetRequiredService<PostgresClaimsRepository>();
            var cache = sp.GetRequiredService<IDistributedCache>();
            var logger = sp.GetRequiredService<ILogger<CachedClaimsRepository>>();
            return new CachedClaimsRepository(innerRepo, cache, logger);
        });

        services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
        return services;
    }
}
