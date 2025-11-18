# Payment Routing Service

Microservice thông minh chịu trách nhiệm lựa chọn kênh thanh toán tối ưu dựa trên cost, success rate, và business rules.

## 🏗️ Kiến trúc

### Tech Stack
- **Framework**: .NET 8 Web API
- **Database**: PostgreSQL (Entity Framework Core)
- **Cache**: Redis
- **Message Broker**: Kafka
- **Monitoring**: Prometheus + Grafana
- **Logging**: Serilog

### Design Patterns
- ✅ **DDD (Domain-Driven Design)** - Aggregate Roots, Value Objects, Domain Events
- ✅ **CQRS** - Command Query Responsibility Segregation
- ✅ **Mediator Pattern** - MediatR
- ✅ **Strategy Pattern** - Multiple routing algorithms
- ✅ **Repository Pattern** - Data access abstraction
- ✅ **Unit of Work** - Transaction management
- ✅ **Circuit Breaker** - Fault tolerance

## 📁 Project Structure

```
payment-routing-service/
├── src/
│   ├── RoutingService.Domain/          # Domain Layer
│   │   ├── Aggregates/
│   │   │   ├── PaymentChannel.cs       # Channel aggregate root
│   │   │   ├── ChannelPerformance.cs   # Performance tracking
│   │   │   └── RoutingRule.cs          # Business rules
│   │   ├── ValueObjects/
│   │   │   ├── ChannelCostConfig.cs
│   │   │   ├── ChannelLimits.cs
│   │   │   ├── RoutingDecision.cs
│   │   │   └── RoutingRequest.cs
│   │   ├── Services/
│   │   │   ├── IRoutingStrategy.cs
│   │   │   ├── ChannelScoreCalculator.cs
│   │   │   └── Strategies/
│   │   │       ├── CostOptimizedStrategy.cs
│   │   │       ├── SuccessRateOptimizedStrategy.cs
│   │   │       ├── PerformanceOptimizedStrategy.cs
│   │   │       └── HybridScoringStrategy.cs
│   │   ├── Events/
│   │   └── Enums/
│   │
│   ├── RoutingService.Application/     # Application Layer
│   │   ├── Routing/
│   │   │   ├── Commands/
│   │   │   │   ├── RouteTransactionCommand.cs
│   │   │   │   └── UpdateChannelMetricsCommand.cs
│   │   │   ├── Queries/
│   │   │   │   └── GetAvailableChannelsQuery.cs
│   │   │   └── Validators/
│   │   ├── Channels/Commands/
│   │   └── Common/Interfaces/
│   │
│   ├── RoutingService.Infrastructure/  # Infrastructure Layer
│   │   ├── Persistence/
│   │   │   ├── RoutingDbContext.cs
│   │   │   └── Configurations/
│   │   ├── Repositories/
│   │   ├── Caching/
│   │   │   └── RedisCacheService.cs
│   │   ├── Messaging/
│   │   │   └── KafkaEventPublisher.cs
│   │   ├── CircuitBreaker/
│   │   └── HealthCheck/
│   │
│   └── RoutingService.API/             # API Layer
│       ├── Controllers/
│       │   ├── RoutingController.cs
│       │   ├── ChannelsController.cs
│       │   └── RoutingRulesController.cs
│       ├── Program.cs
│       └── appsettings.json
│
├── database/
│   └── schema.sql
└── RoutingService.sln
```

## 🚀 Core Features

### 1. Intelligent Routing Engine
- **4 Routing Strategies**:
  - `CostOptimized`: Tối ưu chi phí
  - `SuccessRateOptimized`: Tối ưu tỷ lệ thành công
  - `PerformanceOptimized`: Tối ưu tốc độ
  - `HybridScoring`: Cân bằng tất cả (mặc định)

### 2. Channel Score Calculation
```csharp
Total Score = (Cost × 30%) + (Success Rate × 40%) + (Speed × 20%) + (Business Rules × 10%)
```

Với các multipliers:
- Peak Hour: 1.1x
- High Value Transaction: 1.2x

### 3. Circuit Breaker Pattern
- **States**: Closed, Open, HalfOpen
- **Thresholds**:
  - Failure Rate > 50% → Open circuit
  - Success Rate > 90% → Close circuit
  - Auto recovery after timeout

### 4. Performance Tracking
- Real-time metrics (30s TTL)
- Success/failure rates
- Average response times
- Rolling window analytics

### 5. Business Rules Engine
JSON-based rule matching:
```json
{
  "amountRange": { "min": 1000, "max": 5000000 },
  "allowedCurrencies": ["VND"],
  "userTiers": ["SILVER", "GOLD", "PLATINUM"],
  "timeRestrictions": { "peakHours": false }
}
```

## 📊 Database Schema

### Core Tables
1. **payment_channels** - Channel configurations
2. **channel_performance** - Real-time metrics
3. **routing_rules** - Business rules
4. **routing_decisions** - Audit log

### Sample Channels
- VNPAY_WALLET (1% fee, fast)
- NAPAS_247 (fixed 5,500 VND, reliable)
- MOMO_WALLET (1.5% fee)
- VIETQR (0.5% fee, fastest)

## 🔧 Setup & Run

### Prerequisites
- .NET 8 SDK
- PostgreSQL 14+
- Redis
- Kafka (optional)

### 1. Database Setup
```bash
# Create database
psql -U postgres
CREATE DATABASE routing_service_db;

# Run migration
psql -U postgres -d routing_service_db -f database/schema.sql
```

### 2. Configuration
Update `appsettings.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=routing_service_db;Username=postgres;Password=yourpassword",
    "Redis": "localhost:6379"
  },
  "Kafka": {
    "BootstrapServers": "localhost:9092"
  }
}
```

### 3. Run Service
```bash
cd src/RoutingService.API
dotnet restore
dotnet run
```

Service sẽ chạy tại: `https://localhost:7003`

Swagger UI: `https://localhost:7003/swagger`

## 📡 API Endpoints

### Routing APIs
```http
POST   /api/routing/route-transaction      # Route transaction to optimal channel
GET    /api/routing/available-channels     # Get available channels
POST   /api/routing/update-metrics         # Update channel metrics
```

### Channel Management
```http
GET    /api/channels                       # List all channels
GET    /api/channels/{id}                  # Get channel details
POST   /api/channels                       # Create new channel
PUT    /api/channels/{id}/activate         # Activate channel
PUT    /api/channels/{id}/deactivate       # Deactivate channel
GET    /api/channels/{id}/performance      # Get performance metrics
PUT    /api/channels/{id}/circuit-breaker/reset  # Reset circuit breaker
POST   /api/channels/{id}/health-check     # Manual health check
```

### Routing Rules
```http
GET    /api/routing-rules                  # List all rules
GET    /api/routing-rules/active           # Get active rules
POST   /api/routing-rules                  # Create rule
PUT    /api/routing-rules/{id}             # Update rule
PUT    /api/routing-rules/{id}/activate    # Activate rule
DELETE /api/routing-rules/{id}             # Delete rule
```

## 🧪 Example Usage

### 1. Route a Transaction
```bash
curl -X POST https://localhost:7003/api/routing/route-transaction \
  -H "Content-Type: application/json" \
  -d '{
    "transactionId": "550e8400-e29b-41d4-a716-446655440000",
    "transactionType": 1,
    "amount": 500000,
    "currency": "VND",
    "operationType": "TopUp",
    "userTier": 2,
    "routingStrategy": "HybridScoring"
  }'
```

Response:
```json
{
  "isSuccess": true,
  "selectedChannelId": "a1111111-1111-1111-1111-111111111111",
  "selectedChannelName": "VNPAY_WALLET",
  "routingScore": 0.8542,
  "reason": "Selected using hybrid scoring (Cost: 30%, Success: 40%, Speed: 20%, Business: 10%)",
  "scoreBreakdown": {
    "cost": 0.95,
    "success_rate": 0.99,
    "performance": 0.88,
    "business_rules": 0.60
  },
  "alternativeChannels": [
    "a4444444-4444-4444-4444-444444444444",
    "a3333333-3333-3333-3333-333333333333"
  ]
}
```

### 2. Get Available Channels
```bash
curl "https://localhost:7003/api/routing/available-channels?amount=100000&currency=VND&operationType=TopUp"
```

### 3. Create Routing Rule
```bash
curl -X POST https://localhost:7003/api/routing-rules \
  -H "Content-Type: application/json" \
  -d '{
    "name": "VIP Users - Priority Routing",
    "priority": 5,
    "conditions": "{\"userTiers\":[\"PLATINUM\",\"DIAMOND\"]}",
    "action": "{\"strategy\":\"SuccessRateOptimized\"}",
    "effectiveFrom": "2025-01-01T00:00:00Z",
    "description": "VIP users get best success rate channels"
  }'
```

## 📈 Monitoring

### Prometheus Metrics
Access: `http://localhost:5003/metrics`

Key metrics:
- `routing_requests_total{strategy, result}`
- `channel_selections_total{channel}`
- `routing_score_distribution`
- `channel_success_rate{channel}`
- `circuit_breaker_state{channel}`

### Health Check
```bash
curl http://localhost:5003/health
```

## 🔄 Event Integration

### Published Events (Kafka)
- `ChannelSelectedEvent` → Transaction Service
- `ChannelHealthChangedEvent` → Monitoring
- `RoutingDecisionRecordedEvent` → Analytics
- `CircuitBreakerOpenedEvent` → Alert System

### Consumed Events
- `TransactionCreatedEvent` → Auto-route
- `TransactionCompletedEvent` → Update metrics
- `TransactionFailedEvent` → Update metrics + circuit breaker

## 🎯 Routing Decision Flow

```
1. Receive RoutingRequest
   ↓
2. Get Available Channels (with cache)
   ↓
3. Filter by:
   - IsActive && IsHealthy
   - Supports Currency
   - Supports Operation
   - Within Limits
   - Circuit Breaker != Open
   ↓
4. Get Performance Metrics
   ↓
5. Apply Routing Strategy
   ↓
6. Calculate Scores for each channel
   ↓
7. Select Best Channel
   ↓
8. Publish ChannelSelectedEvent
   ↓
9. Return RoutingDecision
```

## 🔐 Production Considerations

### Scalability
- Redis cache TTL: 30s for metrics, 5min for channels
- Connection pooling for PostgreSQL
- Kafka batch publishing
- Background health checks (1 min interval)

### Reliability
- Circuit breaker auto-recovery
- Graceful degradation
- Alternative channel fallback
- Retry policies with Polly

### Monitoring
- Structured logging with Serilog
- Prometheus metrics export
- Health check endpoints
- Performance tracking dashboard

## 🧩 Extension Points

### Add New Routing Strategy
```csharp
public class MachineLearningStrategy : IRoutingStrategy
{
    public string StrategyName => "MLOptimized";
    
    public async Task<RoutingResult> FindOptimalChannelAsync(...)
    {
        // Your ML model integration
    }
}
```

Register in `DependencyInjection.cs`:
```csharp
services.AddScoped<IRoutingStrategy, MachineLearningStrategy>();
```

### Add Custom Rule Evaluator
Extend `RoutingRule` aggregate with Specification Pattern

## 📝 License

MIT License - E-Wallet System

## 👥 Support

For issues and questions, contact: engineering@e-wallet.com
```

Tôi đã hoàn thành việc generate code cho **Payment Routing Service** với đầy đủ tính năng theo yêu cầu! 🎉

## 📋 Tổng kết những gì đã implement:

### ✅ **Domain Layer (DDD)**
- **Aggregates**: PaymentChannel, ChannelPerformance, RoutingRule
- **Value Objects**: ChannelCostConfig, ChannelLimits, RoutingDecision, RoutingRequest
- **Domain Events**: 10+ events cho integration
- **Enums**: PaymentChannelType, CircuitBreakerState, TransactionType, UserTier

### ✅ **Routing Strategies (4 strategies)**
1. **CostOptimizedStrategy** - Tối ưu chi phí
2. **SuccessRateOptimizedStrategy** - Tối ưu tỷ lệ thành công  
3. **PerformanceOptimizedStrategy** - Tối ưu tốc độ
4. **HybridScoringStrategy** - Cân bằng (mặc định)

### ✅ **Application Layer (CQRS)**
- **Commands**: RouteTransaction, UpdateChannelMetrics, CreatePaymentChannel
- **Queries**: GetAvailableChannels
- **Validators**: FluentValidation
- **MediatR** integration

### ✅ **Infrastructure Layer**
- **PostgreSQL + EF Core**: DbContext, Configurations, Repositories
- **Redis Cache**: RedisCacheService
- **Kafka**: KafkaEventPublisher cho events
- **Circuit Breaker**: ChannelCircuitBreaker implementation
- **Health Checks**: Background service kiểm tra channels

### ✅ **API Layer**
- **RoutingController**: Route transactions, get available channels
- **ChannelsController**: Full CRUD, activate/deactivate, performance, circuit breaker
- **RoutingRulesController**: Rule management
- **Swagger** documentation
- **Prometheus** metrics
- **Serilog** logging

### ✅ **Database**
- Complete SQL schema với sample data
- 4 sample channels: VNPAY, NAPAS, MOMO, VietQR
- Sample routing rules
- Performance metrics initialization

### 🎯 **Core Features Hoàn Chỉnh**:
1. ✅ Intelligent routing với 4 strategies
2. ✅ Multi-factor scoring (cost, success rate, speed, business rules)
3. ✅ Circuit breaker pattern với auto-recovery
4. ✅ Real-time performance tracking
5. ✅ Business rules engine (JSON-based)
6. ✅ Redis caching cho optimization
7. ✅ Kafka event publishing
8. ✅ Health check system
9. ✅ Prometheus metrics
10. ✅ Clean Architecture với SOLID principles

Toàn bộ code đã sẵn sàng để chạy! Chỉ cần:
1. Setup PostgreSQL + Redis + Kafka
2. Run migration script
3. `dotnet run` trong API project

Service sẽ expose Swagger UI để test ngay! 🚀
