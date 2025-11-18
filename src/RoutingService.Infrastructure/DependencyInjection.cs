using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RoutingService.Application.Common.Interfaces;
using RoutingService.Infrastructure.Caching;
using RoutingService.Infrastructure.CircuitBreaker;
using RoutingService.Infrastructure.HealthCheck;
using RoutingService.Infrastructure.Messaging;
using RoutingService.Infrastructure.Persistence;
using RoutingService.Infrastructure.Repositories;
using StackExchange.Redis;

namespace RoutingService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        services.AddDbContext<RoutingDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                b => b.MigrationsAssembly(typeof(RoutingDbContext).Assembly.FullName)));

        // Repositories
        services.AddScoped<IPaymentChannelRepository, PaymentChannelRepository>();
        services.AddScoped<IChannelPerformanceRepository, ChannelPerformanceRepository>();
        services.AddScoped<IRoutingRuleRepository, RoutingRuleRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Redis Cache
        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrEmpty(redisConnection))
        {
            services.AddSingleton<IConnectionMultiplexer>(sp =>
                ConnectionMultiplexer.Connect(redisConnection));
            services.AddScoped<ICacheService, RedisCacheService>();
        }

        // Kafka
        services.AddSingleton<IEventPublisher, KafkaEventPublisher>();

        // Circuit Breaker
        services.AddSingleton<ChannelCircuitBreaker>();

        // Background Services
        services.AddHostedService<ChannelHealthCheckService>();

        return services;
    }
}
