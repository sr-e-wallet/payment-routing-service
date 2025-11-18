# API Usage Examples

## 1. Routing Examples

### Example 1: Small Amount TopUp (Cost Optimized)
```bash
curl -X POST https://localhost:7003/api/routing/route-transaction \
  -H "Content-Type: application/json" \
  -d '{
    "transactionId": "11111111-1111-1111-1111-111111111111",
    "transactionType": 1,
    "amount": 50000,
    "currency": "VND",
    "operationType": "TopUp",
    "userTier": 1,
    "routingStrategy": "CostOptimized"
  }'
```

Expected: Select VIETQR (0.5% fee = 250 VND)

### Example 2: High Value Transfer (Success Rate Optimized)
```bash
curl -X POST https://localhost:7003/api/routing/route-transaction \
  -H "Content-Type: application/json" \
  -d '{
    "transactionId": "22222222-2222-2222-2222-222222222222",
    "transactionType": 2,
    "amount": 50000000,
    "currency": "VND",
    "operationType": "Transfer",
    "userTier": 4,
    "routingStrategy": "SuccessRateOptimized"
  }'
```

Expected: Select NAPAS_247 (high reliability for large amounts)

### Example 3: Payment with Channel Preference
```bash
curl -X POST https://localhost:7003/api/routing/route-transaction \
  -H "Content-Type: application/json" \
  -d '{
    "transactionId": "33333333-3333-3333-3333-333333333333",
    "transactionType": 4,
    "amount": 250000,
    "currency": "VND",
    "operationType": "Payment",
    "channelPreference": "VNPAY_WALLET",
    "routingStrategy": "HybridScoring"
  }'
```

Expected: Select VNPAY_WALLET (user preference)

### Example 4: Fast Routing for Small Payment
```bash
curl -X POST https://localhost:7003/api/routing/route-transaction \
  -H "Content-Type: application/json" \
  -d '{
    "transactionId": "44444444-4444-4444-4444-444444444444",
    "transactionType": 4,
    "amount": 75000,
    "currency": "VND",
    "operationType": "Payment",
    "routingStrategy": "PerformanceOptimized"
  }'
```

Expected: Select VIETQR (fastest ~500ms)

## 2. Channel Management

### Get All Channels
```bash
curl https://localhost:7003/api/channels
```

### Get Specific Channel
```bash
curl https://localhost:7003/api/channels/a1111111-1111-1111-1111-111111111111
```

### Create New Channel
```bash
curl -X POST https://localhost:7003/api/channels \
  -H "Content-Type: application/json" \
  -d '{
    "name": "ZALOPAY_WALLET",
    "providerName": "ZaloPay",
    "channelType": "Wallet",
    "supportedCurrencies": ["VND"],
    "supportedOperations": ["TopUp", "Payment", "Transfer"],
    "costConfig": {
      "type": "Percentage",
      "rate": 0.012,
      "minFee": 1000,
      "maxFee": 50000,
      "fixedFee": 0
    },
    "limits": {
      "minAmount": 10000,
      "maxAmount": 30000000,
      "dailyLimit": 100000000,
      "monthlyLimit": 300000000,
      "maxTransactionsPerDay": 150
    },
    "healthCheckEndpoint": "https://api.zalopay.vn/health"
  }'
```

### Deactivate Channel (Maintenance)
```bash
curl -X PUT https://localhost:7003/api/channels/a1111111-1111-1111-1111-111111111111/deactivate
```

### Activate Channel
```bash
curl -X PUT https://localhost:7003/api/channels/a1111111-1111-1111-1111-111111111111/activate
```

### Get Channel Performance
```bash
curl https://localhost:7003/api/channels/a1111111-1111-1111-1111-111111111111/performance
```

Response:
```json
{
  "channelId": "a1111111-1111-1111-1111-111111111111",
  "successCount": 10000,
  "failureCount": 100,
  "successRate": 0.9901,
  "recentSuccessRate": 0.99,
  "averageResponseTimeMs": 1200,
  "recentAverageResponseTimeMs": 1100,
  "totalAmountProcessed": 500000000,
  "lastUpdated": "2025-11-18T10:30:00Z"
}
```

### Manual Health Check
```bash
curl -X POST https://localhost:7003/api/channels/a1111111-1111-1111-1111-111111111111/health-check
```

### Reset Circuit Breaker
```bash
curl -X PUT https://localhost:7003/api/channels/a1111111-1111-1111-1111-111111111111/circuit-breaker/reset
```

## 3. Routing Rules

### Create High-Value Rule
```bash
curl -X POST https://localhost:7003/api/routing-rules \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Enterprise Customers - Premium Routing",
    "priority": 1,
    "conditions": "{\"amountRange\":{\"min\":10000000},\"userTiers\":[\"PLATINUM\",\"DIAMOND\"]}",
    "action": "{\"preferredChannels\":[\"NAPAS_247\"],\"strategy\":\"SuccessRateOptimized\"}",
    "effectiveFrom": "2025-11-18T00:00:00Z",
    "description": "Route enterprise high-value transactions to most reliable channel"
  }'
```

### Create Weekend Promotion Rule
```bash
curl -X POST https://localhost:7003/api/routing-rules \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Weekend Cashback Promotion",
    "priority": 10,
    "conditions": "{\"dayOfWeek\":[6,7],\"amountRange\":{\"min\":100000,\"max\":1000000}}",
    "action": "{\"preferredChannels\":[\"VNPAY_WALLET\",\"MOMO_WALLET\"],\"strategy\":\"CostOptimized\"}",
    "effectiveFrom": "2025-11-18T00:00:00Z",
    "effectiveTo": "2025-12-31T23:59:59Z",
    "description": "Weekend promotion - prefer wallet channels"
  }'
```

### Get All Active Rules
```bash
curl https://localhost:7003/api/routing-rules/active
```

### Update Rule Priority
```bash
curl -X PUT https://localhost:7003/api/routing-rules/550e8400-e29b-41d4-a716-446655440000 \
  -H "Content-Type: application/json" \
  -d '{
    "priority": 5
  }'
```

### Deactivate Rule
```bash
curl -X PUT https://localhost:7003/api/routing-rules/550e8400-e29b-41d4-a716-446655440000/deactivate
```

## 4. Performance Testing

### Simulate Transaction Success
```bash
curl -X POST https://localhost:7003/api/routing/update-metrics \
  -H "Content-Type: application/json" \
  -d '{
    "channelId": "a1111111-1111-1111-1111-111111111111",
    "isSuccess": true,
    "amount": 100000,
    "responseTime": "00:00:01.2"
  }'
```

### Simulate Transaction Failure
```bash
curl -X POST https://localhost:7003/api/routing/update-metrics \
  -H "Content-Type: application/json" \
  -d '{
    "channelId": "a2222222-2222-2222-2222-222222222222",
    "isSuccess": false,
    "amount": 500000,
    "responseTime": "00:00:05.0"
  }'
```

## 5. Monitoring

### Health Check
```bash
curl http://localhost:5003/health
```

### Prometheus Metrics
```bash
curl http://localhost:5003/metrics
```

Sample metrics:
```
# HELP routing_requests_total Total routing requests
# TYPE routing_requests_total counter
routing_requests_total{strategy="HybridScoring",result="success"} 1523

# HELP channel_selections_total Channel selection count
# TYPE channel_selections_total counter
channel_selections_total{channel="VNPAY_WALLET"} 452
channel_selections_total{channel="VIETQR"} 638

# HELP routing_score_distribution Routing score distribution
# TYPE routing_score_distribution histogram
routing_score_distribution_bucket{le="0.5"} 12
routing_score_distribution_bucket{le="0.7"} 145
routing_score_distribution_bucket{le="0.9"} 1203
```

## 6. Batch Operations

### Get Available Channels for Multiple Scenarios
```bash
# Low amount
curl "https://localhost:7003/api/routing/available-channels?amount=50000&currency=VND&operationType=TopUp"

# Medium amount
curl "https://localhost:7003/api/routing/available-channels?amount=1000000&currency=VND&operationType=Transfer"

# High amount
curl "https://localhost:7003/api/routing/available-channels?amount=50000000&currency=VND&operationType=Withdraw"
```

## 7. Error Scenarios

### Invalid Amount
```bash
curl -X POST https://localhost:7003/api/routing/route-transaction \
  -H "Content-Type: application/json" \
  -d '{
    "transactionId": "99999999-9999-9999-9999-999999999999",
    "transactionType": 1,
    "amount": -100,
    "currency": "VND",
    "operationType": "TopUp"
  }'
```

Expected: 400 Bad Request with validation error

### Unsupported Currency
```bash
curl -X POST https://localhost:7003/api/routing/route-transaction \
  -H "Content-Type: application/json" \
  -d '{
    "transactionId": "99999999-9999-9999-9999-999999999999",
    "transactionType": 1,
    "amount": 100000,
    "currency": "USD",
    "operationType": "TopUp"
  }'
```

Expected: 200 OK but isSuccess=false, errorMessage="No eligible channels"

## 8. Integration Testing Flow

```bash
# 1. Create transaction
TRANSACTION_ID=$(uuidgen)

# 2. Route transaction
ROUTING_RESULT=$(curl -X POST https://localhost:7003/api/routing/route-transaction \
  -H "Content-Type: application/json" \
  -d "{
    \"transactionId\": \"$TRANSACTION_ID\",
    \"transactionType\": 1,
    \"amount\": 250000,
    \"currency\": \"VND\",
    \"operationType\": \"TopUp\"
  }")

# 3. Extract selected channel
CHANNEL_ID=$(echo $ROUTING_RESULT | jq -r '.selectedChannelId')

# 4. Simulate successful transaction
curl -X POST https://localhost:7003/api/routing/update-metrics \
  -H "Content-Type: application/json" \
  -d "{
    \"channelId\": \"$CHANNEL_ID\",
    \"isSuccess\": true,
    \"amount\": 250000,
    \"responseTime\": \"00:00:01.5\"
  }"

# 5. Verify performance updated
curl "https://localhost:7003/api/channels/$CHANNEL_ID/performance"
```

## Tips

### Using jq for JSON parsing
```bash
# Get only selected channel name
curl -X POST https://localhost:7003/api/routing/route-transaction [...] | jq -r '.selectedChannelName'

# Get routing score
curl -X POST https://localhost:7003/api/routing/route-transaction [...] | jq -r '.routingScore'

# Get score breakdown
curl -X POST https://localhost:7003/api/routing/route-transaction [...] | jq '.scoreBreakdown'
```

### PowerShell Examples (Windows)
```powershell
# Route transaction
$body = @{
    transactionId = [guid]::NewGuid()
    transactionType = 1
    amount = 500000
    currency = "VND"
    operationType = "TopUp"
} | ConvertTo-Json

Invoke-RestMethod -Uri "https://localhost:7003/api/routing/route-transaction" `
    -Method Post `
    -ContentType "application/json" `
    -Body $body
```
