using Microsoft.EntityFrameworkCore;
using RoutingService.Application.Common.Interfaces;
using RoutingService.Domain.Aggregates;
using RoutingService.Infrastructure.Persistence;

namespace RoutingService.Infrastructure.Repositories;

public class PaymentChannelRepository : IPaymentChannelRepository
{
    private readonly RoutingDbContext _context;

    public PaymentChannelRepository(RoutingDbContext context)
    {
        _context = context;
    }

    public async Task<PaymentChannel?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.PaymentChannels
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<List<PaymentChannel>> GetAllActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _context.PaymentChannels
            .Where(x => x.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<PaymentChannel>> GetAvailableChannelsAsync(
        string currency,
        string operationType,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        var channels = await _context.PaymentChannels
            .Where(x => x.IsActive && x.IsHealthy)
            .ToListAsync(cancellationToken);

        // Filter in memory due to complex JSONB queries
        return channels
            .Where(c => c.SupportsCurrency(currency) &&
                       c.SupportsOperation(operationType) &&
                       c.IsWithinLimits(amount))
            .ToList();
    }

    public async Task AddAsync(PaymentChannel channel, CancellationToken cancellationToken = default)
    {
        await _context.PaymentChannels.AddAsync(channel, cancellationToken);
    }

    public Task UpdateAsync(PaymentChannel channel, CancellationToken cancellationToken = default)
    {
        _context.PaymentChannels.Update(channel);
        return Task.CompletedTask;
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.PaymentChannels
            .AnyAsync(x => x.Id == id, cancellationToken);
    }
}
