using Microsoft.EntityFrameworkCore;
using RoutingService.Application.Common.Interfaces;
using RoutingService.Domain.Aggregates;
using RoutingService.Infrastructure.Persistence;

namespace RoutingService.Infrastructure.Repositories;

public class RoutingRuleRepository : IRoutingRuleRepository
{
    private readonly RoutingDbContext _context;

    public RoutingRuleRepository(RoutingDbContext context)
    {
        _context = context;
    }

    public async Task<RoutingRule?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.RoutingRules
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<List<RoutingRule>> GetActiveRulesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.RoutingRules
            .Where(x => x.IsActive)
            .OrderBy(x => x.Priority)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<RoutingRule>> GetEffectiveRulesAsync(DateTime dateTime, CancellationToken cancellationToken = default)
    {
        return await _context.RoutingRules
            .Where(x => x.IsActive &&
                       x.EffectiveFrom <= dateTime &&
                       (x.EffectiveTo == null || x.EffectiveTo >= dateTime))
            .OrderBy(x => x.Priority)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<RoutingRule>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.RoutingRules
            .OrderBy(x => x.Priority)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(RoutingRule rule, CancellationToken cancellationToken = default)
    {
        await _context.RoutingRules.AddAsync(rule, cancellationToken);
    }

    public Task UpdateAsync(RoutingRule rule, CancellationToken cancellationToken = default)
    {
        _context.RoutingRules.Update(rule);
        return Task.CompletedTask;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rule = await GetByIdAsync(id, cancellationToken);
        if (rule != null)
        {
            _context.RoutingRules.Remove(rule);
        }
    }
}
