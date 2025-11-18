using RoutingService.Domain.Aggregates;

namespace RoutingService.Application.Common.Interfaces;

public interface IChannelPerformanceRepository
{
    Task<ChannelPerformance?> GetByChannelIdAsync(Guid channelId, CancellationToken cancellationToken = default);
    Task<Dictionary<Guid, ChannelPerformance>> GetByChannelIdsAsync(
        List<Guid> channelIds, 
        CancellationToken cancellationToken = default);
    Task<List<ChannelPerformance>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(ChannelPerformance performance, CancellationToken cancellationToken = default);
    Task UpdateAsync(ChannelPerformance performance, CancellationToken cancellationToken = default);
    Task AddOrUpdateAsync(ChannelPerformance performance, CancellationToken cancellationToken = default);
}
