using RoutingService.Domain.Common;

namespace RoutingService.Domain.ValueObjects;

public class ChannelCostConfig : ValueObject
{
    public CostType Type { get; private set; }
    public decimal Rate { get; private set; }
    public decimal MinFee { get; private set; }
    public decimal MaxFee { get; private set; }
    public decimal FixedFee { get; private set; }

    private ChannelCostConfig()
    {
    }

    public ChannelCostConfig(CostType type, decimal rate, decimal minFee, decimal maxFee, decimal fixedFee)
    {
        Type = type;
        Rate = rate;
        MinFee = minFee;
        MaxFee = maxFee;
        FixedFee = fixedFee;
    }

    public decimal Calculate(decimal amount)
    {
        return Type switch
        {
            CostType.Percentage => CalculatePercentageFee(amount),
            CostType.Fixed => FixedFee,
            CostType.Tiered => CalculateTieredFee(amount),
            CostType.Hybrid => CalculateHybridFee(amount),
            _ => 0
        };
    }

    private decimal CalculatePercentageFee(decimal amount)
    {
        var fee = amount * Rate;
        return Math.Clamp(fee, MinFee, MaxFee);
    }

    private decimal CalculateTieredFee(decimal amount)
    {
        // Tiered pricing logic - could be extended with tier definitions
        var fee = amount * Rate;
        return Math.Clamp(fee, MinFee, MaxFee);
    }

    private decimal CalculateHybridFee(decimal amount)
    {
        var fee = FixedFee + (amount * Rate);
        return Math.Clamp(fee, MinFee, MaxFee);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Type;
        yield return Rate;
        yield return MinFee;
        yield return MaxFee;
        yield return FixedFee;
    }
}

public enum CostType
{
    Percentage = 1,
    Fixed = 2,
    Tiered = 3,
    Hybrid = 4
}
