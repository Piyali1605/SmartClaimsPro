using Microsoft.Extensions.DependencyInjection;
using SmartClaims.Domain.Interfaces;
using SmartClaims.Infrastructure.Messaging;
using SmartClaims.Infrastructure.Persistence;

namespace SmartClaims.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IClaimsRepository, PostgresClaimsRepository>();
        services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
        return services;
    }
}
