using RoutingService.Domain.Common;

namespace RoutingService.Domain.ValueObjects;

public class ChannelLimits : ValueObject
{
    public decimal MinAmount { get; private set; }
    public decimal MaxAmount { get; private set; }
    public decimal DailyLimit { get; private set; }
    public decimal MonthlyLimit { get; private set; }
    public int MaxTransactionsPerDay { get; private set; }

    private ChannelLimits()
    {
    }

    public ChannelLimits(
        decimal minAmount, 
        decimal maxAmount, 
        decimal dailyLimit, 
        decimal monthlyLimit,
        int maxTransactionsPerDay)
    {
        if (minAmount < 0)
            throw new ArgumentException("Min amount cannot be negative", nameof(minAmount));
        
        if (maxAmount < minAmount)
            throw new ArgumentException("Max amount must be greater than min amount", nameof(maxAmount));

        MinAmount = minAmount;
        MaxAmount = maxAmount;
        DailyLimit = dailyLimit;
        MonthlyLimit = monthlyLimit;
        MaxTransactionsPerDay = maxTransactionsPerDay;
    }

    public bool IsWithinLimits(decimal amount)
    {
        return amount >= MinAmount && amount <= MaxAmount;
    }

    public bool IsWithinDailyLimit(decimal currentDailyTotal, decimal amount)
    {
        return (currentDailyTotal + amount) <= DailyLimit;
    }

    public bool IsWithinMonthlyLimit(decimal currentMonthlyTotal, decimal amount)
    {
        return (currentMonthlyTotal + amount) <= MonthlyLimit;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return MinAmount;
        yield return MaxAmount;
        yield return DailyLimit;
        yield return MonthlyLimit;
        yield return MaxTransactionsPerDay;
    }
}
