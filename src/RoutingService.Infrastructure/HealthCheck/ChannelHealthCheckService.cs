using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using RoutingService.Application.Common.Interfaces;

namespace RoutingService.Infrastructure.HealthCheck;

public class ChannelHealthCheckService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ChannelHealthCheckService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(1);

    public ChannelHealthCheckService(
        IServiceProvider serviceProvider,
        ILogger<ChannelHealthCheckService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Channel Health Check Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PerformHealthChecksAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error performing health checks");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }
    }

    private async Task PerformHealthChecksAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var channelRepository = scope.ServiceProvider.GetRequiredService<IPaymentChannelRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var activeChannels = await channelRepository.GetAllActiveAsync(cancellationToken);

        foreach (var channel in activeChannels)
        {
            if (string.IsNullOrEmpty(channel.HealthCheckEndpoint))
            {
                continue;
            }

            try
            {
                var isHealthy = await CheckChannelHealthAsync(channel.HealthCheckEndpoint, cancellationToken);
                channel.UpdateHealthStatus(isHealthy);
                
                await channelRepository.UpdateAsync(channel, cancellationToken);

                _logger.LogInformation(
                    "Health check for channel {Channel}: {Status}",
                    channel.Name, isHealthy ? "Healthy" : "Unhealthy");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking health for channel {Channel}", channel.Name);
                channel.UpdateHealthStatus(false);
                await channelRepository.UpdateAsync(channel, cancellationToken);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<bool> CheckChannelHealthAsync(string endpoint, CancellationToken cancellationToken)
    {
        using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        
        try
        {
            var response = await httpClient.GetAsync(endpoint, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}
