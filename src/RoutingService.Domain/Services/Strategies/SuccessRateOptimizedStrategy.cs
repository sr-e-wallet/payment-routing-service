using RoutingService.Domain.Aggregates;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Domain.Services.Strategies;

public class SuccessRateOptimizedStrategy : IRoutingStrategy
{
    private readonly ChannelScoreCalculator _scoreCalculator;

    public string StrategyName => "SuccessRateOptimized";

    public SuccessRateOptimizedStrategy(ChannelScoreCalculator scoreCalculator)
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

        var factors = RoutingFactors.SuccessRateOptimized;
        var scoredChannels = new List<(PaymentChannel Channel, decimal Score, Dictionary<string, decimal> Breakdown, decimal SuccessRate)>();

        foreach (var channel in availableChannels)
        {
            if (!performanceMetrics.TryGetValue(channel.Id, out var performance))
            {
                continue;
            }

            var score = _scoreCalculator.CalculateScore(channel, request, performance, factors);
            var breakdown = _scoreCalculator.CalculateScoreBreakdown(channel, request, performance, factors);
            var successRate = performance.GetRecentSuccessRate();
            
            scoredChannels.Add((channel, score, breakdown, successRate));
        }

        if (!scoredChannels.Any())
        {
            return Task.FromResult(RoutingResult.Failure("No channels with performance data"));
        }

        // Sort by score descending
        var orderedChannels = scoredChannels.OrderByDescending(x => x.Score).ToList();
        var best = orderedChannels.First();
        var alternatives = orderedChannels.Skip(1).Take(3).Select(x => x.Channel).ToList();

        var result = RoutingResult.Success(
            best.Channel,
            alternatives,
            best.Score,
            $"Selected for high success rate: {best.SuccessRate:P2}",
            best.Breakdown
        );

        return Task.FromResult(result);
    }
}
