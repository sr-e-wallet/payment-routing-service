using MediatR;
using Microsoft.Extensions.Logging;
using RoutingService.Application.Common.Interfaces;
using RoutingService.Domain.Aggregates;

namespace RoutingService.Application.Routing.Commands;

public class UpdateChannelMetricsCommandHandler : IRequestHandler<UpdateChannelMetricsCommand, Unit>
{
    private readonly IChannelPerformanceRepository _performanceRepository;
    private readonly IPaymentChannelRepository _channelRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UpdateChannelMetricsCommandHandler> _logger;

    public UpdateChannelMetricsCommandHandler(
        IChannelPerformanceRepository performanceRepository,
        IPaymentChannelRepository channelRepository,
        IUnitOfWork unitOfWork,
        ILogger<UpdateChannelMetricsCommandHandler> logger)
    {
        _performanceRepository = performanceRepository;
        _channelRepository = channelRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Unit> Handle(UpdateChannelMetricsCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Get or create performance record
            var performance = await _performanceRepository.GetByChannelIdAsync(request.ChannelId, cancellationToken);
            
            if (performance == null)
            {
                performance = new ChannelPerformance(request.ChannelId);
                await _performanceRepository.AddAsync(performance, cancellationToken);
            }

            // Update metrics
            if (request.IsSuccess)
            {
                performance.RecordSuccess(request.Amount, request.ResponseTime);
            }
            else
            {
                performance.RecordFailure(request.ResponseTime);
            }

            await _performanceRepository.UpdateAsync(performance, cancellationToken);

            // Check if circuit breaker should be triggered
            var channel = await _channelRepository.GetByIdAsync(request.ChannelId, cancellationToken);
            if (channel != null)
            {
                var failureRate = performance.GetRecentFailureRate();
                
                // Open circuit if failure rate > 50%
                if (failureRate > 0.5m && channel.CircuitBreakerState != Domain.Enums.CircuitBreakerState.Open)
                {
                    channel.OpenCircuitBreaker();
                    await _channelRepository.UpdateAsync(channel, cancellationToken);
                    
                    _logger.LogWarning(
                        "Circuit breaker opened for channel {ChannelId} - Failure rate: {FailureRate:P2}",
                        request.ChannelId, failureRate);
                }
                // Close circuit if performing well
                else if (failureRate < 0.1m && channel.CircuitBreakerState == Domain.Enums.CircuitBreakerState.Open)
                {
                    channel.CloseCircuitBreaker();
                    await _channelRepository.UpdateAsync(channel, cancellationToken);
                    
                    _logger.LogInformation(
                        "Circuit breaker closed for channel {ChannelId} - Failure rate improved: {FailureRate:P2}",
                        request.ChannelId, failureRate);
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating metrics for channel {ChannelId}", request.ChannelId);
            throw;
        }
    }
}
