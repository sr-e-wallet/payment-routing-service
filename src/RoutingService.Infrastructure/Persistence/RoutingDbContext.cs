using Microsoft.EntityFrameworkCore;
using RoutingService.Domain.Aggregates;
using RoutingService.Infrastructure.Persistence.Configurations;
using MediatR;

namespace RoutingService.Infrastructure.Persistence;

public class RoutingDbContext : DbContext
{
    private readonly IMediator? _mediator;

    public RoutingDbContext(DbContextOptions<RoutingDbContext> options, IMediator? mediator = null)
        : base(options)
    {
        _mediator = mediator;
    }

    public DbSet<PaymentChannel> PaymentChannels => Set<PaymentChannel>();
    public DbSet<ChannelPerformance> ChannelPerformances => Set<ChannelPerformance>();
    public DbSet<RoutingRule> RoutingRules => Set<RoutingRule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RoutingDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Dispatch domain events before saving
        if (_mediator != null)
        {
            await DispatchDomainEventsAsync(cancellationToken);
        }

        return await base.SaveChangesAsync(cancellationToken);
    }

    private async Task DispatchDomainEventsAsync(CancellationToken cancellationToken)
    {
        var domainEntities = ChangeTracker
            .Entries<Domain.Common.AggregateRoot>()
            .Where(x => x.Entity.DomainEvents.Any())
            .ToList();

        var domainEvents = domainEntities
            .SelectMany(x => x.Entity.DomainEvents)
            .ToList();

        domainEntities.ForEach(entity => entity.Entity.ClearDomainEvents());

        foreach (var domainEvent in domainEvents)
        {
            await _mediator!.Publish(domainEvent, cancellationToken);
        }
    }
}
