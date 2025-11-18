using RoutingService.Domain.Common;
using RoutingService.Domain.Events;

namespace RoutingService.Domain.Aggregates;

public class ChannelPerformance : AggregateRoot
{
    public Guid ChannelId { get; private set; }
    public long SuccessCount { get; private set; }
    public long FailureCount { get; private set; }
    public decimal TotalAmountProcessed { get; private set; }
    public double AverageResponseTimeMs { get; private set; }
    public DateTime? LastFailureTime { get; private set; }
    public DateTime LastUpdated { get; private set; }

    // Rolling window metrics (last 24 hours)
    public long RecentSuccessCount { get; private set; }
    public long RecentFailureCount { get; private set; }
    public double RecentAverageResponseTimeMs { get; private set; }

    private PaymentChannel _channel = null!;

    private ChannelPerformance()
    {
    }

    public ChannelPerformance(Guid channelId)
    {
        ChannelId = channelId;
        SuccessCount = 0;
        FailureCount = 0;
        TotalAmountProcessed = 0;
        AverageResponseTimeMs = 0;
        LastUpdated = DateTime.UtcNow;
        RecentSuccessCount = 0;
        RecentFailureCount = 0;
        RecentAverageResponseTimeMs = 0;
    }

    public void RecordSuccess(decimal amount, TimeSpan responseTime)
    {
        SuccessCount++;
        RecentSuccessCount++;
        TotalAmountProcessed += amount;
        
        // Update rolling average
        AverageResponseTimeMs = ((AverageResponseTimeMs * (SuccessCount - 1)) + responseTime.TotalMilliseconds) / SuccessCount;
        RecentAverageResponseTimeMs = ((RecentAverageResponseTimeMs * (RecentSuccessCount - 1)) + responseTime.TotalMilliseconds) / RecentSuccessCount;
        
        LastUpdated = DateTime.UtcNow;
        UpdateTimestamp();
    }

    public void RecordFailure(TimeSpan? responseTime = null)
    {
        FailureCount++;
        RecentFailureCount++;
        LastFailureTime = DateTime.UtcNow;
        LastUpdated = DateTime.UtcNow;
        UpdateTimestamp();

        // Check if failure threshold exceeded
        if (GetRecentFailureRate() > 0.5m) // 50% failure rate
        {
            AddDomainEvent(new ChannelPerformanceDegradedEvent(ChannelId, GetRecentFailureRate()));
        }
    }

    public decimal GetSuccessRate()
    {
        var total = SuccessCount + FailureCount;
        return total == 0 ? 1.0m : (decimal)SuccessCount / total;
    }

    public decimal GetRecentSuccessRate()
    {
        var total = RecentSuccessCount + RecentFailureCount;
        return total == 0 ? 1.0m : (decimal)RecentSuccessCount / total;
    }

    public decimal GetRecentFailureRate()
    {
        var total = RecentSuccessCount + RecentFailureCount;
        return total == 0 ? 0m : (decimal)RecentFailureCount / total;
    }

    public void ResetRecentMetrics()
    {
        RecentSuccessCount = 0;
        RecentFailureCount = 0;
        RecentAverageResponseTimeMs = 0;
        LastUpdated = DateTime.UtcNow;
        UpdateTimestamp();
    }

    public bool IsPerformingWell()
    {
        return GetRecentSuccessRate() >= 0.95m && // 95% success rate
               RecentAverageResponseTimeMs < 5000; // Less than 5 seconds
    }
}
