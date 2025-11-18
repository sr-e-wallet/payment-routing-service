using MediatR;

namespace RoutingService.Domain.Events;

public record ChannelCreatedEvent(Guid ChannelId, string Name, string ProviderName) : INotification;

public record ChannelActivatedEvent(Guid ChannelId, string Name) : INotification;

public record ChannelDeactivatedEvent(Guid ChannelId, string Name) : INotification;

public record ChannelHealthChangedEvent(Guid ChannelId, string Name, bool IsHealthy) : INotification;

public record ChannelConfigurationUpdatedEvent(Guid ChannelId, string Name) : INotification;

public record CircuitBreakerOpenedEvent(Guid ChannelId, string Name) : INotification;

public record CircuitBreakerClosedEvent(Guid ChannelId, string Name) : INotification;

public record ChannelPerformanceDegradedEvent(Guid ChannelId, decimal FailureRate) : INotification;

public record RoutingRuleCreatedEvent(Guid RuleId, string Name, int Priority) : INotification;

public record RoutingRuleActivatedEvent(Guid RuleId, string Name) : INotification;

public record RoutingRuleDeactivatedEvent(Guid RuleId, string Name) : INotification;

public record RoutingRuleUpdatedEvent(Guid RuleId, string Name) : INotification;

public record ChannelSelectedEvent(
    Guid TransactionId,
    Guid ChannelId,
    string ChannelName,
    decimal RoutingScore,
    string Reason) : INotification;

public record RoutingDecisionRecordedEvent(
    Guid TransactionId,
    Guid SelectedChannelId,
    List<Guid> AlternativeChannels,
    decimal RoutingScore) : INotification;
