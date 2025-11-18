using RoutingService.Domain.Aggregates;

namespace RoutingService.Application.Common.Interfaces;

public interface IPaymentChannelRepository
{
    Task<PaymentChannel?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<PaymentChannel>> GetAllActiveAsync(CancellationToken cancellationToken = default);
    Task<List<PaymentChannel>> GetAvailableChannelsAsync(
        string currency,
        string operationType,
        decimal amount,
        CancellationToken cancellationToken = default);
    Task AddAsync(PaymentChannel channel, CancellationToken cancellationToken = default);
    Task UpdateAsync(PaymentChannel channel, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
}
