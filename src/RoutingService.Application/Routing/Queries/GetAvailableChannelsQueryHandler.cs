using MediatR;
using RoutingService.Application.Common.Interfaces;

namespace RoutingService.Application.Routing.Queries;

public class GetAvailableChannelsQueryHandler : IRequestHandler<GetAvailableChannelsQuery, List<PaymentChannelDto>>
{
    private readonly IPaymentChannelRepository _channelRepository;
    private readonly IChannelPerformanceRepository _performanceRepository;

    public GetAvailableChannelsQueryHandler(
        IPaymentChannelRepository channelRepository,
        IChannelPerformanceRepository performanceRepository)
    {
        _channelRepository = channelRepository;
        _performanceRepository = performanceRepository;
    }

    public async Task<List<PaymentChannelDto>> Handle(GetAvailableChannelsQuery request, CancellationToken cancellationToken)
    {
        var channels = await _channelRepository.GetAvailableChannelsAsync(
            request.Currency,
            request.OperationType,
            request.Amount,
            cancellationToken);

        var channelIds = channels.Select(c => c.Id).ToList();
        var performanceMetrics = await _performanceRepository.GetByChannelIdsAsync(channelIds, cancellationToken);

        var result = channels.Select(channel =>
        {
            performanceMetrics.TryGetValue(channel.Id, out var performance);

            return new PaymentChannelDto
            {
                Id = channel.Id,
                Name = channel.Name,
                ProviderName = channel.ProviderName,
                ChannelType = channel.ChannelType.ToString(),
                IsActive = channel.IsActive,
                IsHealthy = channel.IsHealthy,
                MinAmount = channel.Limits.MinAmount,
                MaxAmount = channel.Limits.MaxAmount,
                EstimatedCost = channel.CalculateCost(request.Amount),
                SuccessRate = performance?.GetSuccessRate() ?? 1.0m,
                AverageResponseTimeMs = performance?.AverageResponseTimeMs ?? 0
            };
        }).ToList();

        return result;
    }
}
