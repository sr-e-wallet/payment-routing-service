using RoutingService.Domain.Common;

namespace RoutingService.Domain.ValueObjects;

public class RoutingDecision : ValueObject
{
    public Guid TransactionId { get; private set; }
    public Guid SelectedChannelId { get; private set; }
    public string SelectedChannelName { get; private set; } = string.Empty;
    public List<Guid> AlternativeChannels { get; private set; } = new();
    public decimal RoutingScore { get; private set; }
    public string DecisionReason { get; private set; } = string.Empty;
    public DateTime Timestamp { get; private set; }
    public Dictionary<string, decimal> ScoreBreakdown { get; private set; } = new();

    private RoutingDecision()
    {
    }

    public RoutingDecision(
        Guid transactionId,
        Guid selectedChannelId,
        string selectedChannelName,
        List<Guid> alternativeChannels,
        decimal routingScore,
        string decisionReason,
        Dictionary<string, decimal>? scoreBreakdown = null)
    {
        TransactionId = transactionId;
        SelectedChannelId = selectedChannelId;
        SelectedChannelName = selectedChannelName;
        AlternativeChannels = alternativeChannels ?? new List<Guid>();
        RoutingScore = routingScore;
        DecisionReason = decisionReason;
        Timestamp = DateTime.UtcNow;
        ScoreBreakdown = scoreBreakdown ?? new Dictionary<string, decimal>();
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return TransactionId;
        yield return SelectedChannelId;
        yield return RoutingScore;
        yield return Timestamp;
    }
}
