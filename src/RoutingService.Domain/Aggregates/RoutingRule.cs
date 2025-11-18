using RoutingService.Domain.Common;
using RoutingService.Domain.Events;
using System.Text.Json;

namespace RoutingService.Domain.Aggregates;

public class RoutingRule : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public int Priority { get; private set; }
    public string Conditions { get; private set; } = "{}"; // JSON
    public string Action { get; private set; } = "{}";     // JSON
    public DateTime EffectiveFrom { get; private set; }
    public DateTime? EffectiveTo { get; private set; }
    public bool IsActive { get; private set; }
    public string? Description { get; private set; }

    private RoutingRule()
    {
    }

    public RoutingRule(
        string name,
        int priority,
        string conditions,
        string action,
        DateTime effectiveFrom,
        DateTime? effectiveTo = null,
        string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Rule name is required", nameof(name));

        if (string.IsNullOrWhiteSpace(conditions))
            throw new ArgumentException("Conditions are required", nameof(conditions));

        if (string.IsNullOrWhiteSpace(action))
            throw new ArgumentException("Action is required", nameof(action));

        // Validate JSON
        try
        {
            JsonDocument.Parse(conditions);
            JsonDocument.Parse(action);
        }
        catch (JsonException ex)
        {
            throw new ArgumentException("Invalid JSON format", ex);
        }

        Name = name;
        Priority = priority;
        Conditions = conditions;
        Action = action;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        IsActive = true;
        Description = description;

        AddDomainEvent(new RoutingRuleCreatedEvent(Id, Name, Priority));
    }

    public bool IsEffectiveAt(DateTime dateTime)
    {
        return IsActive &&
               dateTime >= EffectiveFrom &&
               (EffectiveTo == null || dateTime <= EffectiveTo);
    }

    public void Activate()
    {
        if (IsActive) return;
        
        IsActive = true;
        UpdateTimestamp();
        AddDomainEvent(new RoutingRuleActivatedEvent(Id, Name));
    }

    public void Deactivate()
    {
        if (!IsActive) return;
        
        IsActive = false;
        UpdateTimestamp();
        AddDomainEvent(new RoutingRuleDeactivatedEvent(Id, Name));
    }

    public void UpdateRule(
        string? name = null,
        int? priority = null,
        string? conditions = null,
        string? action = null,
        DateTime? effectiveFrom = null,
        DateTime? effectiveTo = null,
        string? description = null)
    {
        if (!string.IsNullOrWhiteSpace(name))
            Name = name;

        if (priority.HasValue)
            Priority = priority.Value;

        if (!string.IsNullOrWhiteSpace(conditions))
        {
            // Validate JSON
            JsonDocument.Parse(conditions);
            Conditions = conditions;
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            // Validate JSON
            JsonDocument.Parse(action);
            Action = action;
        }

        if (effectiveFrom.HasValue)
            EffectiveFrom = effectiveFrom.Value;

        if (effectiveTo.HasValue)
            EffectiveTo = effectiveTo.Value;

        if (description != null)
            Description = description;

        UpdateTimestamp();
        AddDomainEvent(new RoutingRuleUpdatedEvent(Id, Name));
    }
}
