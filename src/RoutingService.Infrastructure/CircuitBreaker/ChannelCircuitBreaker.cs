using RoutingService.Domain.Aggregates;
using RoutingService.Domain.Enums;

namespace RoutingService.Infrastructure.CircuitBreaker;

public class ChannelCircuitBreaker
{
    private readonly int _failureThreshold;
    private readonly TimeSpan _timeout;
    private readonly TimeSpan _halfOpenTestInterval;

    public ChannelCircuitBreaker(
        int failureThreshold = 5,
        TimeSpan? timeout = null,
        TimeSpan? halfOpenTestInterval = null)
    {
        _failureThreshold = failureThreshold;
        _timeout = timeout ?? TimeSpan.FromMinutes(5);
        _halfOpenTestInterval = halfOpenTestInterval ?? TimeSpan.FromMinutes(1);
    }

    public bool IsRequestAllowed(PaymentChannel channel, ChannelPerformance performance)
    {
        switch (channel.CircuitBreakerState)
        {
            case CircuitBreakerState.Closed:
                return true;

            case CircuitBreakerState.Open:
                // Check if timeout has elapsed
                if (performance.LastFailureTime.HasValue &&
                    DateTime.UtcNow - performance.LastFailureTime.Value >= _timeout)
                {
                    // Transition to half-open
                    return true;
                }
                return false;

            case CircuitBreakerState.HalfOpen:
                // Allow limited requests to test
                return true;

            default:
                return false;
        }
    }

    public CircuitBreakerState DetermineState(ChannelPerformance performance)
    {
        var recentFailureRate = performance.GetRecentFailureRate();
        var recentTotal = performance.RecentSuccessCount + performance.RecentFailureCount;

        // Need minimum samples
        if (recentTotal < 10)
        {
            return CircuitBreakerState.Closed;
        }

        // Open if failure rate too high
        if (recentFailureRate >= 0.5m) // 50%
        {
            return CircuitBreakerState.Open;
        }

        // Close if performing well
        if (recentFailureRate <= 0.1m) // 10%
        {
            return CircuitBreakerState.Closed;
        }

        // Half-open for testing
        return CircuitBreakerState.HalfOpen;
    }

    public bool ShouldOpenCircuit(ChannelPerformance performance)
    {
        var recentTotal = performance.RecentSuccessCount + performance.RecentFailureCount;
        
        // Need minimum samples
        if (recentTotal < _failureThreshold)
        {
            return false;
        }

        var failureRate = performance.GetRecentFailureRate();
        return failureRate >= 0.5m; // 50% failure rate
    }

    public bool ShouldCloseCircuit(ChannelPerformance performance)
    {
        var recentTotal = performance.RecentSuccessCount + performance.RecentFailureCount;
        
        // Need minimum successful samples
        if (recentTotal < 5)
        {
            return false;
        }

        var successRate = performance.GetRecentSuccessRate();
        return successRate >= 0.9m; // 90% success rate
    }
}
