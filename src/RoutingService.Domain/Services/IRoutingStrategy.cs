using RoutingService.Domain.Aggregates;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Domain.Services;

public interface IRoutingStrategy
{
    string StrategyName { get; }
    Task<RoutingResult> FindOptimalChannelAsync(
        RoutingRequest request,
        List<PaymentChannel> availableChannels,
        Dictionary<Guid, ChannelPerformance> performanceMetrics);
}

public class RoutingResult
{
    public bool IsSuccess { get; set; }
    public PaymentChannel? SelectedChannel { get; set; }
    public List<PaymentChannel> AlternativeChannels { get; set; } = new();
    public decimal RoutingScore { get; set; }
    public string Reason { get; set; } = string.Empty;
    public Dictionary<string, decimal> ScoreBreakdown { get; set; } = new();
    public string? ErrorMessage { get; set; }

    public static RoutingResult Success(
        PaymentChannel selectedChannel,
        List<PaymentChannel> alternatives,
        decimal score,
        string reason,
        Dictionary<string, decimal> scoreBreakdown)
    {
        return new RoutingResult
        {
            IsSuccess = true,
            SelectedChannel = selectedChannel,
            AlternativeChannels = alternatives,
            RoutingScore = score,
            Reason = reason,
            ScoreBreakdown = scoreBreakdown
        };
    }

    public static RoutingResult Failure(string errorMessage)
    {
        return new RoutingResult
        {
            IsSuccess = false,
            ErrorMessage = errorMessage
        };
    }
}
