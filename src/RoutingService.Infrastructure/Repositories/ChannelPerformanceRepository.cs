using Microsoft.EntityFrameworkCore;
using RoutingService.Application.Common.Interfaces;
using RoutingService.Domain.Aggregates;
using RoutingService.Infrastructure.Persistence;

namespace RoutingService.Infrastructure.Repositories;

public class ChannelPerformanceRepository : IChannelPerformanceRepository
{
    private readonly RoutingDbContext _context;

    public ChannelPerformanceRepository(RoutingDbContext context)
    {
        _context = context;
    }

    public async Task<ChannelPerformance?> GetByChannelIdAsync(Guid channelId, CancellationToken cancellationToken = default)
    {
        return await _context.ChannelPerformances
            .FirstOrDefaultAsync(x => x.ChannelId == channelId, cancellationToken);
    }

    public async Task<Dictionary<Guid, ChannelPerformance>> GetByChannelIdsAsync(
        List<Guid> channelIds,
        CancellationToken cancellationToken = default)
    {
        var performances = await _context.ChannelPerformances
            .Where(x => channelIds.Contains(x.ChannelId))
            .ToListAsync(cancellationToken);

        return performances.ToDictionary(x => x.ChannelId, x => x);
    }

    public async Task<List<ChannelPerformance>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.ChannelPerformances.ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ChannelPerformance performance, CancellationToken cancellationToken = default)
    {
        await _context.ChannelPerformances.AddAsync(performance, cancellationToken);
    }

    public Task UpdateAsync(ChannelPerformance performance, CancellationToken cancellationToken = default)
    {
        _context.ChannelPerformances.Update(performance);
        return Task.CompletedTask;
    }

    public async Task AddOrUpdateAsync(ChannelPerformance performance, CancellationToken cancellationToken = default)
    {
        var existing = await GetByChannelIdAsync(performance.ChannelId, cancellationToken);
        
        if (existing == null)
        {
            await AddAsync(performance, cancellationToken);
        }
        else
        {
            await UpdateAsync(performance, cancellationToken);
        }
    }
}
