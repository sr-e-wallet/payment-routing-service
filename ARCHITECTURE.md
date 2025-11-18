# Architecture Overview

## System Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                      Payment Routing Service                     │
└─────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────┐
│                         API Layer (Port 7003)                    │
├─────────────────────────────────────────────────────────────────┤
│  • RoutingController     - Transaction routing                   │
│  • ChannelsController    - Channel management                    │
│  • RoutingRulesController - Rule management                      │
│                                                                   │
│  Middleware:                                                     │
│  • Swagger/OpenAPI                                               │
│  • Prometheus Metrics                                            │
│  • Serilog Logging                                               │
│  • CORS                                                          │
└─────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────┐
│                      Application Layer (CQRS)                    │
├─────────────────────────────────────────────────────────────────┤
│                                                                   │
│  Commands:                      Queries:                         │
│  • RouteTransactionCommand      • GetAvailableChannelsQuery      │
│  • UpdateChannelMetricsCommand                                   │
│  • CreatePaymentChannelCommand                                   │
│                                                                   │
│  MediatR Pipeline:                                               │
│  • Validation (FluentValidation)                                 │
│  • Logging                                                       │
│  • Error Handling                                                │
└─────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────┐
│                        Domain Layer (DDD)                        │
├─────────────────────────────────────────────────────────────────┤
│                                                                   │
│  Aggregates:                    Value Objects:                   │
│  • PaymentChannel               • ChannelCostConfig              │
│  • ChannelPerformance           • ChannelLimits                  │
│  • RoutingRule                  • RoutingDecision                │
│                                 • RoutingRequest                 │
│                                                                   │
│  Services:                      Domain Events:                   │
│  • IRoutingStrategy             • ChannelSelectedEvent           │
│  • ChannelScoreCalculator       • CircuitBreakerOpenedEvent      │
│                                 • RoutingDecisionRecordedEvent   │
│                                                                   │
│  Strategies:                                                     │
│  • CostOptimizedStrategy                                         │
│  • SuccessRateOptimizedStrategy                                  │
│  • PerformanceOptimizedStrategy                                  │
│  • HybridScoringStrategy                                         │
└─────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────┐
│                     Infrastructure Layer                         │
├─────────────────────────────────────────────────────────────────┤
│                                                                   │
│  Persistence:               Caching:                             │
│  • RoutingDbContext         • RedisCacheService                  │
│  • Repositories             • 5min TTL for channels              │
│  • Unit of Work             • 30sec TTL for metrics              │
│                                                                   │
│  Messaging:                 Resilience:                          │
│  • KafkaEventPublisher      • ChannelCircuitBreaker              │
│  • Topic: routing-service.* • Auto recovery                      │
│                                                                   │
│  Background Services:                                            │
│  • ChannelHealthCheckService (1min interval)                     │
└─────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────┐
│                    External Dependencies                         │
├─────────────────────────────────────────────────────────────────┤
│                                                                   │
│  PostgreSQL              Redis                  Kafka            │
│  • payment_channels      • Channel cache        • Events         │
│  • channel_performance   • Rule cache           • Integration    │
│  • routing_rules         • Metrics cache                         │
│  • routing_decisions                                             │
│                                                                   │
│  Prometheus              Grafana                                 │
│  • Metrics collection    • Dashboards                            │
│  • /metrics endpoint     • Alerting                              │
└─────────────────────────────────────────────────────────────────┘
```

## Routing Flow Sequence

```
Client                API              Application         Domain              Infrastructure
  │                   │                    │                 │                      │
  │─── POST /route ──→│                    │                 │                      │
  │                   │                    │                 │                      │
  │                   │── RouteTransaction →│                 │                      │
  │                   │    Command         │                 │                      │
  │                   │                    │                 │                      │
  │                   │                    │── Create       →│                      │
  │                   │                    │   RoutingRequest│                      │
  │                   │                    │                 │                      │
  │                   │                    │←── Validate ───│                      │
  │                   │                    │                 │                      │
  │                   │                    │─── Get Channels ──────────────────────→│
  │                   │                    │                 │   (Cache/DB)         │
  │                   │                    │←─────────────────────────────────────│
  │                   │                    │                 │                      │
  │                   │                    │─── Filter by    →│                     │
  │                   │                    │    CanHandle()  │                      │
  │                   │                    │                 │                      │
  │                   │                    │── Get Performance ─────────────────────→│
  │                   │                    │   Metrics       │   (Cache/DB)         │
  │                   │                    │←─────────────────────────────────────│
  │                   │                    │                 │                      │
  │                   │                    │── Select        →│                     │
  │                   │                    │   Strategy      │                      │
  │                   │                    │                 │                      │
  │                   │                    │                 │── Calculate ────────→│
  │                   │                    │                 │   Scores            │
  │                   │                    │                 │                      │
  │                   │                    │                 │←── Best Channel ───│
  │                   │                    │                 │                      │
  │                   │                    │── Publish Event ──────────────────────→│
  │                   │                    │   (Kafka)       │                      │
  │                   │                    │                 │                      │
  │                   │←── RoutingResult ─│                 │                      │
  │                   │                    │                 │                      │
  │←── 200 OK ───────│                    │                 │                      │
  │    {channel,     │                    │                 │                      │
  │     score,       │                    │                 │                      │
  │     alternatives}│                    │                 │                      │
```

## Data Flow

```
┌──────────────────┐
│  Route Request   │
└────────┬─────────┘
         │
         ▼
┌────────────────────────────┐
│  1. Validate Request       │
│     • Amount > 0           │
│     • Currency valid       │
│     • Operation supported  │
└────────┬───────────────────┘
         │
         ▼
┌────────────────────────────┐
│  2. Get Available Channels │
│     • Check cache (Redis)  │
│     • Fallback to DB       │
│     • Filter active        │
└────────┬───────────────────┘
         │
         ▼
┌────────────────────────────┐
│  3. Filter Eligible        │
│     • IsActive ✓           │
│     • IsHealthy ✓          │
│     • Circuit != Open ✓    │
│     • Supports currency ✓  │
│     • Supports operation ✓ │
│     • Within limits ✓      │
└────────┬───────────────────┘
         │
         ▼
┌────────────────────────────┐
│  4. Get Performance        │
│     • Success rate         │
│     • Response time        │
│     • Recent metrics       │
└────────┬───────────────────┘
         │
         ▼
┌────────────────────────────┐
│  5. Apply Strategy         │
│     ┌─────────────────┐    │
│     │ Cost Optimized  │    │
│     │ Success Optimized    │
│     │ Performance Opt │    │
│     │ Hybrid Scoring  │    │
│     └─────────────────┘    │
└────────┬───────────────────┘
         │
         ▼
┌────────────────────────────┐
│  6. Calculate Scores       │
│     Cost:      30% × 0.95  │
│     Success:   40% × 0.99  │
│     Speed:     20% × 0.88  │
│     Business:  10% × 0.60  │
│     ─────────────────────  │
│     Total:     0.8542      │
└────────┬───────────────────┘
         │
         ▼
┌────────────────────────────┐
│  7. Select Best Channel    │
│     Primary: VNPAY_WALLET  │
│     Alternatives:          │
│       - VIETQR             │
│       - MOMO_WALLET        │
└────────┬───────────────────┘
         │
         ▼
┌────────────────────────────┐
│  8. Publish Event          │
│     ChannelSelectedEvent   │
│     → Transaction Service  │
└────────┬───────────────────┘
         │
         ▼
┌────────────────────────────┐
│  9. Return Decision        │
│     {                      │
│       channelId,           │
│       score: 0.8542,       │
│       reason,              │
│       alternatives         │
│     }                      │
└────────────────────────────┘
```

## Circuit Breaker State Machine

```
┌──────────────────┐
│     CLOSED       │  Normal operation
│  (Healthy)       │  All requests allowed
└────────┬─────────┘
         │
         │ Failure rate > 50%
         ▼
┌──────────────────┐
│      OPEN        │  Circuit opened
│  (Failing)       │  Requests blocked
└────────┬─────────┘
         │
         │ After timeout (5 min)
         ▼
┌──────────────────┐
│    HALF_OPEN     │  Testing recovery
│  (Testing)       │  Limited requests
└────────┬─────────┘
         │
   ┌─────┴─────┐
   │           │
   ▼           ▼
Success    Failure
rate>90%   rate>10%
   │           │
   ▼           ▼
CLOSED      OPEN
```

## Technology Stack Details

```
┌───────────────────────────────────────┐
│          .NET 8 Web API               │
├───────────────────────────────────────┤
│  • Minimal APIs + Controllers         │
│  • Dependency Injection               │
│  • Configuration System               │
│  • Built-in Logging                   │
└───────────────────────────────────────┘

┌───────────────────────────────────────┐
│         Design Patterns               │
├───────────────────────────────────────┤
│  • DDD (Aggregates, Value Objects)    │
│  • CQRS (Commands, Queries)           │
│  • Mediator (MediatR)                 │
│  • Strategy (Routing algorithms)      │
│  • Repository + Unit of Work          │
│  • Circuit Breaker (Resilience)       │
└───────────────────────────────────────┘

┌───────────────────────────────────────┐
│           NuGet Packages              │
├───────────────────────────────────────┤
│  • MediatR                    12.2.0  │
│  • FluentValidation           11.9.0  │
│  • EF Core (PostgreSQL)        8.0.0  │
│  • StackExchange.Redis         2.7.10 │
│  • Confluent.Kafka             2.3.0  │
│  • Serilog                     8.0.0  │
│  • Prometheus                  8.2.0  │
│  • Swashbuckle (Swagger)       6.5.0  │
└───────────────────────────────────────┘

┌───────────────────────────────────────┐
│        Infrastructure                 │
├───────────────────────────────────────┤
│  • PostgreSQL 14+                     │
│  • Redis 7                            │
│  • Apache Kafka 3.5                   │
│  • Prometheus + Grafana               │
│  • Docker Compose                     │
└───────────────────────────────────────┘
```

## Deployment Architecture

```
                    ┌──────────────┐
                    │  Load        │
                    │  Balancer    │
                    └──────┬───────┘
                           │
         ┌─────────────────┼─────────────────┐
         │                 │                 │
    ┌────▼────┐       ┌────▼────┐      ┌────▼────┐
    │ Service │       │ Service │      │ Service │
    │ Pod 1   │       │ Pod 2   │      │ Pod 3   │
    └────┬────┘       └────┬────┘      └────┬────┘
         │                 │                 │
         └─────────────────┼─────────────────┘
                           │
         ┌─────────────────┼─────────────────┐
         │                 │                 │
    ┌────▼────┐       ┌────▼────┐      ┌────▼────┐
    │PostgreSQL│       │  Redis  │      │  Kafka  │
    │ Primary  │       │ Cluster │      │ Cluster │
    └─────────┘       └─────────┘      └─────────┘
         │
    ┌────▼────┐
    │PostgreSQL│
    │ Replica  │
    └─────────┘
```
