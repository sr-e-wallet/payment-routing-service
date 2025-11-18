using RoutingService.Domain.Aggregates;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Domain.Services;

public class ChannelScoreCalculator
{
    public decimal CalculateScore(
        PaymentChannel channel,
        RoutingRequest request,
        ChannelPerformance performance,
        RoutingFactors factors)
    {
        var costScore = CalculateCostScore(channel, request.Amount);
        var successScore = CalculateSuccessScore(performance);
        var performanceScore = CalculatePerformanceScore(performance);
        var businessScore = CalculateBusinessRulesScore(channel, request);

        var totalScore = (costScore * factors.CostWeight) +
                        (successScore * factors.SuccessRateWeight) +
                        (performanceScore * factors.SpeedWeight) +
                        (businessScore * factors.BusinessWeight);

        // Apply multipliers
        if (request.IsPeakHour())
        {
            totalScore *= factors.PeakHourMultiplier;
        }

        if (request.IsHighValue())
        {
            totalScore *= factors.HighAmountMultiplier;
        }

        return Math.Round(totalScore, 4);
    }

    public Dictionary<string, decimal> CalculateScoreBreakdown(
        PaymentChannel channel,
        RoutingRequest request,
        ChannelPerformance performance,
        RoutingFactors factors)
    {
        var costScore = CalculateCostScore(channel, request.Amount);
        var successScore = CalculateSuccessScore(performance);
        var performanceScore = CalculatePerformanceScore(performance);
        var businessScore = CalculateBusinessRulesScore(channel, request);

        return new Dictionary<string, decimal>
        {
            { "cost", costScore },
            { "success_rate", successScore },
            { "performance", performanceScore },
            { "business_rules", businessScore },
            { "cost_weighted", costScore * factors.CostWeight },
            { "success_weighted", successScore * factors.SuccessRateWeight },
            { "performance_weighted", performanceScore * factors.SpeedWeight },
            { "business_weighted", businessScore * factors.BusinessWeight }
        };
    }

    public decimal CalculateCostScore(PaymentChannel channel, decimal amount)
    {
        var cost = channel.CalculateCost(amount);
        var costPercentage = amount > 0 ? (cost / amount) : 0;

        // Lower cost = higher score
        // Normalize: 0% fee = 1.0, 5% fee = 0.0
        return Math.Max(0, 1.0m - (costPercentage * 20));
    }

    public decimal CalculateSuccessScore(ChannelPerformance performance)
    {
        // Recent success rate is more important than historical
        var recentSuccessRate = performance.GetRecentSuccessRate();
        var overallSuccessRate = performance.GetSuccessRate();

        return (recentSuccessRate * 0.7m) + (overallSuccessRate * 0.3m);
    }

    public decimal CalculatePerformanceScore(ChannelPerformance performance)
    {
        var avgResponseTime = performance.RecentAverageResponseTimeMs;

        // Normalize response time: 0ms = 1.0, 10000ms+ = 0.0
        if (avgResponseTime <= 0)
            return 1.0m;

        if (avgResponseTime >= 10000)
            return 0.0m;

        return Math.Max(0, 1.0m - ((decimal)avgResponseTime / 10000));
    }

    public decimal CalculateBusinessRulesScore(PaymentChannel channel, RoutingRequest request)
    {
        decimal score = 0.5m; // Base score

        // Preferred channel
        if (!string.IsNullOrEmpty(request.ChannelPreference) &&
            channel.Name.Equals(request.ChannelPreference, StringComparison.OrdinalIgnoreCase))
        {
            score += 0.3m;
        }

        // User tier bonuses
        if (request.UserTier == Enums.UserTier.Platinum || request.UserTier == Enums.UserTier.Diamond)
        {
            score += 0.1m;
        }

        // Channel type preferences
        if (request.IsHighValue() && channel.ChannelType == Enums.PaymentChannelType.BankTransfer)
        {
            score += 0.1m; // Prefer bank transfers for high value
        }

        return Math.Min(1.0m, score);
    }
}

public class RoutingFactors
{
    public decimal CostWeight { get; set; } = 0.3m;        // 30%
    public decimal SuccessRateWeight { get; set; } = 0.4m; // 40%
    public decimal SpeedWeight { get; set; } = 0.2m;       // 20%
    public decimal BusinessWeight { get; set; } = 0.1m;    // 10%

    public decimal PeakHourMultiplier { get; set; } = 1.1m;
    public decimal HighAmountMultiplier { get; set; } = 1.2m;

    public static RoutingFactors Default => new();

    public static RoutingFactors CostOptimized => new()
    {
        CostWeight = 0.6m,
        SuccessRateWeight = 0.2m,
        SpeedWeight = 0.1m,
        BusinessWeight = 0.1m
    };

    public static RoutingFactors SuccessRateOptimized => new()
    {
        CostWeight = 0.1m,
        SuccessRateWeight = 0.7m,
        SpeedWeight = 0.1m,
        BusinessWeight = 0.1m
    };

    public static RoutingFactors PerformanceOptimized => new()
    {
        CostWeight = 0.1m,
        SuccessRateWeight = 0.3m,
        SpeedWeight = 0.5m,
        BusinessWeight = 0.1m
    };
}
