using RoutingService.Domain.Aggregates;

namespace RoutingService.Application.Common.Interfaces;

public interface IRoutingRuleRepository
{
    Task<RoutingRule?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<RoutingRule>> GetActiveRulesAsync(CancellationToken cancellationToken = default);
    Task<List<RoutingRule>> GetEffectiveRulesAsync(DateTime dateTime, CancellationToken cancellationToken = default);
    Task<List<RoutingRule>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(RoutingRule rule, CancellationToken cancellationToken = default);
    Task UpdateAsync(RoutingRule rule, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
