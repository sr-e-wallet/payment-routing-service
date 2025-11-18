using RoutingService.Domain.Aggregates;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Domain.Services.Strategies;

public class HybridScoringStrategy : IRoutingStrategy
{
    private readonly ChannelScoreCalculator _scoreCalculator;

    public string StrategyName => "HybridScoring";

    public HybridScoringStrategy(ChannelScoreCalculator scoreCalculator)
    {
        _scoreCalculator = scoreCalculator;
    }

    public Task<RoutingResult> FindOptimalChannelAsync(
        RoutingRequest request,
        List<PaymentChannel> availableChannels,
        Dictionary<Guid, ChannelPerformance> performanceMetrics)
    {
        if (!availableChannels.Any())
        {
            return Task.FromResult(RoutingResult.Failure("No available channels"));
        }

        // Use balanced factors - can be adjusted based on context
        var factors = DetermineFactors(request);
        var scoredChannels = new List<(PaymentChannel Channel, decimal Score, Dictionary<string, decimal> Breakdown)>();

        foreach (var channel in availableChannels)
        {
            if (!performanceMetrics.TryGetValue(channel.Id, out var performance))
            {
                continue;
            }

            // Skip channels with poor recent performance
            if (performance.GetRecentSuccessRate() < 0.8m)
            {
                continue;
            }

            var score = _scoreCalculator.CalculateScore(channel, request, performance, factors);
            var breakdown = _scoreCalculator.CalculateScoreBreakdown(channel, request, performance, factors);
            
            scoredChannels.Add((channel, score, breakdown));
        }

        if (!scoredChannels.Any())
        {
            return Task.FromResult(RoutingResult.Failure("No channels meeting minimum quality threshold"));
        }

        // Sort by score descending
        var orderedChannels = scoredChannels.OrderByDescending(x => x.Score).ToList();
        var best = orderedChannels.First();
        var alternatives = orderedChannels.Skip(1).Take(3).Select(x => x.Channel).ToList();

        var result = RoutingResult.Success(
            best.Channel,
            alternatives,
            best.Score,
            $"Selected using hybrid scoring (Cost: 30%, Success: 40%, Speed: 20%, Business: 10%)",
            best.Breakdown
        );

        return Task.FromResult(result);
    }

    private RoutingFactors DetermineFactors(RoutingRequest request)
    {
        // Adjust weights based on transaction characteristics
        var factors = RoutingFactors.Default;

        // High-value transactions prioritize success rate
        if (request.IsHighValue())
        {
            factors.SuccessRateWeight = 0.5m;
            factors.CostWeight = 0.2m;
        }

        // Peak hours prioritize speed
        if (request.IsPeakHour())
        {
            factors.SpeedWeight = 0.3m;
            factors.SuccessRateWeight = 0.35m;
            factors.CostWeight = 0.25m;
        }

        // Premium users get better routing
        if (request.UserTier == Enums.UserTier.Platinum || 
            request.UserTier == Enums.UserTier.Diamond)
        {
            factors.BusinessWeight = 0.2m;
            factors.CostWeight = 0.15m;
            factors.SuccessRateWeight = 0.45m;
        }

        return factors;
    }
}
