using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using RoutingService.Domain.Services;
using RoutingService.Domain.Services.Strategies;

namespace RoutingService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // MediatR
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));

        // FluentValidation
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        // Routing Strategies
        services.AddScoped<ChannelScoreCalculator>();
        services.AddScoped<IRoutingStrategy, CostOptimizedStrategy>();
        services.AddScoped<IRoutingStrategy, SuccessRateOptimizedStrategy>();
        services.AddScoped<IRoutingStrategy, PerformanceOptimizedStrategy>();
        services.AddScoped<IRoutingStrategy, HybridScoringStrategy>();

        return services;
    }
}
