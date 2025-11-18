# Quick Start Guide

## Prerequisites
- .NET 8 SDK
- Docker Desktop
- Visual Studio 2022 / VS Code / Rider

## Option 1: Run with Docker Compose (Recommended)

### 1. Start Infrastructure
```bash
# Start PostgreSQL, Redis, Kafka, Prometheus, Grafana
docker-compose up -d

# Wait for services to be ready (~30 seconds)
docker-compose ps
```

### 2. Build and Run API
```bash
cd src/RoutingService.API
dotnet restore
dotnet run
```

### 3. Access Services
- **API**: https://localhost:7003
- **Swagger**: https://localhost:7003/swagger
- **Health Check**: http://localhost:5003/health
- **Metrics**: http://localhost:5003/metrics
- **Prometheus**: http://localhost:9090
- **Grafana**: http://localhost:3000 (admin/admin)

## Option 2: Manual Setup

### 1. PostgreSQL Setup
```bash
# Install PostgreSQL 14+
# Create database
createdb routing_service_db

# Run migration
psql -d routing_service_db -f database/schema.sql
```

### 2. Redis Setup
```bash
# Install Redis
# Start Redis server
redis-server
```

### 3. Update Configuration
Edit `src/RoutingService.API/appsettings.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=routing_service_db;Username=postgres;Password=yourpassword",
    "Redis": "localhost:6379"
  }
}
```

### 4. Run Service
```bash
cd src/RoutingService.API
dotnet restore
dotnet run
```

## Testing the API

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
    "routingStrategy": "HybridScoring"
  }'
```

### 2. Get Available Channels
```bash
curl "https://localhost:7003/api/routing/available-channels?amount=100000&currency=VND&operationType=TopUp"
```

### 3. View Channel Performance
```bash
curl https://localhost:7003/api/channels/a1111111-1111-1111-1111-111111111111/performance
```

## Development

### Database Migrations
```bash
cd src/RoutingService.Infrastructure

# Add migration
dotnet ef migrations add InitialCreate --startup-project ../RoutingService.API

# Update database
dotnet ef database update --startup-project ../RoutingService.API
```

### Build Solution
```bash
dotnet build RoutingService.sln
```

### Run Tests (if available)
```bash
dotnet test
```

## Troubleshooting

### Port Conflicts
If ports are in use, update `docker-compose.yml` and `launchSettings.json`

### Database Connection Issues
Check PostgreSQL is running:
```bash
docker-compose logs postgres
```

### Redis Connection Issues
Check Redis is running:
```bash
docker-compose logs redis
```

### View Logs
```bash
# All services
docker-compose logs -f

# Specific service
docker-compose logs -f postgres
```

## Stop Services
```bash
# Stop all containers
docker-compose down

# Stop and remove volumes
docker-compose down -v
```

## Production Deployment

### Environment Variables
Set these in production:
- `ConnectionStrings__DefaultConnection`
- `ConnectionStrings__Redis`
- `Kafka__BootstrapServers`

### Health Checks
Monitor: `http://your-domain/health`

### Metrics
Configure Prometheus to scrape: `http://your-domain/metrics`

## Next Steps
1. ✅ Configure Grafana dashboards
2. ✅ Set up alerting rules
3. ✅ Configure backup strategies
4. ✅ Implement authentication/authorization
5. ✅ Add integration tests
