using RoutingService.Domain.Common;
using RoutingService.Domain.Enums;
using RoutingService.Domain.ValueObjects;
using RoutingService.Domain.Events;

namespace RoutingService.Domain.Aggregates;

public class PaymentChannel : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public string ProviderName { get; private set; } = string.Empty;
    public PaymentChannelType ChannelType { get; private set; }
    public List<string> SupportedCurrencies { get; private set; } = new();
    public List<string> SupportedOperations { get; private set; } = new();
    public ChannelCostConfig CostConfig { get; private set; } = null!;
    public ChannelLimits Limits { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public string? HealthCheckEndpoint { get; private set; }
    public CircuitBreakerState CircuitBreakerState { get; private set; }
    public DateTime? LastHealthCheckAt { get; private set; }
    public bool IsHealthy { get; private set; }

    private PaymentChannel()
    {
    }

    public PaymentChannel(
        string name,
        string providerName,
        PaymentChannelType channelType,
        List<string> supportedCurrencies,
        List<string> supportedOperations,
        ChannelCostConfig costConfig,
        ChannelLimits limits,
        string? healthCheckEndpoint = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Channel name is required", nameof(name));

        if (string.IsNullOrWhiteSpace(providerName))
            throw new ArgumentException("Provider name is required", nameof(providerName));

        Name = name;
        ProviderName = providerName;
        ChannelType = channelType;
        SupportedCurrencies = supportedCurrencies ?? new List<string>();
        SupportedOperations = supportedOperations ?? new List<string>();
        CostConfig = costConfig ?? throw new ArgumentNullException(nameof(costConfig));
        Limits = limits ?? throw new ArgumentNullException(nameof(limits));
        HealthCheckEndpoint = healthCheckEndpoint;
        IsActive = true;
        CircuitBreakerState = CircuitBreakerState.Closed;
        IsHealthy = true;

        AddDomainEvent(new ChannelCreatedEvent(Id, Name, ProviderName));
    }

    public bool CanHandle(RoutingRequest request)
    {
        return IsActive &&
               IsHealthy &&
               CircuitBreakerState != CircuitBreakerState.Open &&
               SupportsCurrency(request.Currency) &&
               SupportsOperation(request.OperationType) &&
               IsWithinLimits(request.Amount);
    }

    public bool SupportsCurrency(string currency)
    {
        return SupportedCurrencies.Contains(currency.ToUpperInvariant());
    }

    public bool SupportsOperation(string operationType)
    {
        return SupportedOperations.Contains(operationType, StringComparer.OrdinalIgnoreCase);
    }

    public bool IsWithinLimits(decimal amount)
    {
        return Limits.IsWithinLimits(amount);
    }

    public decimal CalculateCost(decimal amount)
    {
        return CostConfig.Calculate(amount);
    }

    public void Activate()
    {
        if (IsActive) return;
        
        IsActive = true;
        UpdateTimestamp();
        AddDomainEvent(new ChannelActivatedEvent(Id, Name));
    }

    public void Deactivate()
    {
        if (!IsActive) return;
        
        IsActive = false;
        UpdateTimestamp();
        AddDomainEvent(new ChannelDeactivatedEvent(Id, Name));
    }

    public void UpdateHealthStatus(bool isHealthy)
    {
        var previousHealth = IsHealthy;
        IsHealthy = isHealthy;
        LastHealthCheckAt = DateTime.UtcNow;
        UpdateTimestamp();

        if (previousHealth != isHealthy)
        {
            AddDomainEvent(new ChannelHealthChangedEvent(Id, Name, isHealthy));
        }
    }

    public void OpenCircuitBreaker()
    {
        if (CircuitBreakerState == CircuitBreakerState.Open) return;

        CircuitBreakerState = CircuitBreakerState.Open;
        IsHealthy = false;
        UpdateTimestamp();
        AddDomainEvent(new CircuitBreakerOpenedEvent(Id, Name));
    }

    public void CloseCircuitBreaker()
    {
        if (CircuitBreakerState == CircuitBreakerState.Closed) return;

        CircuitBreakerState = CircuitBreakerState.Closed;
        IsHealthy = true;
        UpdateTimestamp();
        AddDomainEvent(new CircuitBreakerClosedEvent(Id, Name));
    }

    public void SetHalfOpenCircuitBreaker()
    {
        CircuitBreakerState = CircuitBreakerState.HalfOpen;
        UpdateTimestamp();
    }

    public void UpdateConfiguration(
        ChannelCostConfig? costConfig = null,
        ChannelLimits? limits = null,
        List<string>? supportedCurrencies = null,
        List<string>? supportedOperations = null)
    {
        if (costConfig != null)
            CostConfig = costConfig;

        if (limits != null)
            Limits = limits;

        if (supportedCurrencies != null)
            SupportedCurrencies = supportedCurrencies;

        if (supportedOperations != null)
            SupportedOperations = supportedOperations;

        UpdateTimestamp();
        AddDomainEvent(new ChannelConfigurationUpdatedEvent(Id, Name));
    }
}
