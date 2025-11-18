namespace RoutingService.Domain.Enums;

public enum CircuitBreakerState
{
    Closed = 1,      // Normal operation
    Open = 2,        // Circuit is open, rejecting requests
    HalfOpen = 3     // Testing if service recovered
}
