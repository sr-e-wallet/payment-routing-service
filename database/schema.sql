-- Routing Service Database Schema
-- PostgreSQL 14+

-- Extensions
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- Payment Channels Table
CREATE TABLE payment_channels (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    name VARCHAR(100) NOT NULL,
    provider_name VARCHAR(100) NOT NULL,
    channel_type VARCHAR(50) NOT NULL,
    supported_currencies JSONB NOT NULL,
    supported_operations JSONB NOT NULL,
    
    -- Cost Configuration (flattened from owned type)
    cost_type VARCHAR(20) NOT NULL,
    cost_rate DECIMAL(10,6) NOT NULL DEFAULT 0,
    cost_min_fee DECIMAL(18,4) NOT NULL DEFAULT 0,
    cost_max_fee DECIMAL(18,4) NOT NULL DEFAULT 0,
    cost_fixed_fee DECIMAL(18,4) NOT NULL DEFAULT 0,
    
    -- Limits (flattened from owned type)
    min_amount DECIMAL(18,4) NOT NULL,
    max_amount DECIMAL(18,4) NOT NULL,
    daily_limit DECIMAL(18,4) NOT NULL,
    monthly_limit DECIMAL(18,4) NOT NULL,
    max_transactions_per_day INTEGER NOT NULL,
    
    is_active BOOLEAN NOT NULL DEFAULT true,
    health_check_endpoint VARCHAR(500),
    circuit_breaker_state VARCHAR(20) NOT NULL DEFAULT 'Closed',
    last_health_check_at TIMESTAMP,
    is_healthy BOOLEAN NOT NULL DEFAULT true,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP NOT NULL DEFAULT NOW()
);

-- Indexes for payment_channels
CREATE INDEX idx_payment_channels_name ON payment_channels(name);
CREATE INDEX idx_payment_channels_is_active ON payment_channels(is_active);
CREATE INDEX idx_payment_channels_channel_type ON payment_channels(channel_type);
CREATE INDEX idx_payment_channels_is_healthy ON payment_channels(is_healthy);

-- Channel Performance Table
CREATE TABLE channel_performance (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    channel_id UUID NOT NULL UNIQUE,
    success_count BIGINT NOT NULL DEFAULT 0,
    failure_count BIGINT NOT NULL DEFAULT 0,
    total_amount DECIMAL(18,4) NOT NULL DEFAULT 0,
    average_response_time_ms DOUBLE PRECISION NOT NULL DEFAULT 0,
    last_failure_time TIMESTAMP,
    last_updated TIMESTAMP NOT NULL DEFAULT NOW(),
    recent_success_count BIGINT NOT NULL DEFAULT 0,
    recent_failure_count BIGINT NOT NULL DEFAULT 0,
    recent_average_response_time_ms DOUBLE PRECISION NOT NULL DEFAULT 0,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP NOT NULL DEFAULT NOW(),
    
    CONSTRAINT fk_channel_performance_channel FOREIGN KEY (channel_id) 
        REFERENCES payment_channels(id) ON DELETE CASCADE
);

-- Indexes for channel_performance
CREATE INDEX idx_channel_performance_channel_id ON channel_performance(channel_id);
CREATE INDEX idx_channel_performance_last_updated ON channel_performance(last_updated);

-- Routing Rules Table
CREATE TABLE routing_rules (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    name VARCHAR(255) NOT NULL,
    priority INTEGER NOT NULL DEFAULT 0,
    conditions JSONB NOT NULL,
    action JSONB NOT NULL,
    effective_from TIMESTAMP NOT NULL,
    effective_to TIMESTAMP,
    is_active BOOLEAN NOT NULL DEFAULT true,
    description VARCHAR(1000),
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP NOT NULL DEFAULT NOW()
);

-- Indexes for routing_rules
CREATE INDEX idx_routing_rules_priority ON routing_rules(priority);
CREATE INDEX idx_routing_rules_is_active ON routing_rules(is_active);
CREATE INDEX idx_routing_rules_effective_dates ON routing_rules(effective_from, effective_to);

-- Routing Decisions Table (for audit/analytics)
CREATE TABLE routing_decisions (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    transaction_id UUID NOT NULL,
    selected_channel_id UUID,
    alternative_channels JSONB,
    routing_score DECIMAL(5,4) NOT NULL,
    decision_reason TEXT NOT NULL,
    timestamp TIMESTAMP NOT NULL DEFAULT NOW(),
    
    CONSTRAINT fk_routing_decisions_channel FOREIGN KEY (selected_channel_id) 
        REFERENCES payment_channels(id) ON DELETE SET NULL
);

-- Indexes for routing_decisions
CREATE INDEX idx_routing_decisions_transaction_id ON routing_decisions(transaction_id);
CREATE INDEX idx_routing_decisions_selected_channel ON routing_decisions(selected_channel_id);
CREATE INDEX idx_routing_decisions_timestamp ON routing_decisions(timestamp);

-- Sample Data: Payment Channels
INSERT INTO payment_channels (
    id, name, provider_name, channel_type, 
    supported_currencies, supported_operations,
    cost_type, cost_rate, cost_min_fee, cost_max_fee, cost_fixed_fee,
    min_amount, max_amount, daily_limit, monthly_limit, max_transactions_per_day,
    is_active, is_healthy
) VALUES 
(
    'a1111111-1111-1111-1111-111111111111',
    'VNPAY_WALLET',
    'VNPAY',
    'Wallet',
    '["VND"]'::jsonb,
    '["TopUp", "Transfer", "Payment"]'::jsonb,
    'Percentage',
    0.01,
    1000,
    100000,
    0,
    10000,
    50000000,
    100000000,
    500000000,
    100,
    true,
    true
),
(
    'a2222222-2222-2222-2222-222222222222',
    'NAPAS_247',
    'NAPAS',
    'BankTransfer',
    '["VND"]'::jsonb,
    '["TopUp", "Transfer", "Withdraw"]'::jsonb,
    'Fixed',
    0,
    5500,
    5500,
    5500,
    50000,
    500000000,
    1000000000,
    5000000000,
    50,
    true,
    true
),
(
    'a3333333-3333-3333-3333-333333333333',
    'MOMO_WALLET',
    'MOMO',
    'Wallet',
    '["VND"]'::jsonb,
    '["TopUp", "Payment"]'::jsonb,
    'Percentage',
    0.015,
    1000,
    50000,
    0,
    10000,
    20000000,
    50000000,
    200000000,
    200,
    true,
    true
),
(
    'a4444444-4444-4444-4444-444444444444',
    'VIETQR',
    'VietQR',
    'QR',
    '["VND"]'::jsonb,
    '["Payment"]'::jsonb,
    'Percentage',
    0.005,
    500,
    10000,
    0,
    5000,
    10000000,
    50000000,
    100000000,
    500,
    true,
    true
);

-- Sample Data: Channel Performance (initialize with good metrics)
INSERT INTO channel_performance (
    channel_id, success_count, failure_count, 
    average_response_time_ms, recent_success_count, recent_failure_count,
    recent_average_response_time_ms
) VALUES 
('a1111111-1111-1111-1111-111111111111', 10000, 100, 1200, 500, 5, 1100),
('a2222222-2222-2222-2222-222222222222', 8000, 50, 2500, 400, 2, 2400),
('a3333333-3333-3333-3333-333333333333', 15000, 200, 800, 750, 10, 750),
('a4444444-4444-4444-4444-444444444444', 20000, 100, 500, 1000, 5, 480);

-- Sample Data: Routing Rules
INSERT INTO routing_rules (
    name, priority, conditions, action, 
    effective_from, is_active, description
) VALUES 
(
    'High Value Transactions - Prefer Bank Transfer',
    10,
    '{
        "amountRange": {"min": 10000000, "max": 1000000000},
        "allowedCurrencies": ["VND"],
        "userTiers": ["GOLD", "PLATINUM", "DIAMOND"]
    }'::jsonb,
    '{
        "preferredChannels": ["NAPAS_247"],
        "strategy": "SuccessRateOptimized"
    }'::jsonb,
    NOW(),
    true,
    'For high-value transactions, prioritize bank transfer channels for security'
),
(
    'Small Amounts - Prefer Low Cost',
    20,
    '{
        "amountRange": {"min": 5000, "max": 1000000},
        "allowedCurrencies": ["VND"]
    }'::jsonb,
    '{
        "strategy": "CostOptimized"
    }'::jsonb,
    NOW(),
    true,
    'For small transactions, optimize for lowest cost'
),
(
    'Peak Hours - Prefer Fast Channels',
    15,
    '{
        "timeRestrictions": {"peakHours": true}
    }'::jsonb,
    '{
        "preferredChannels": ["VIETQR", "VNPAY_WALLET"],
        "strategy": "PerformanceOptimized"
    }'::jsonb,
    NOW(),
    true,
    'During peak hours, prioritize fast response channels'
);

-- Comments
COMMENT ON TABLE payment_channels IS 'Payment channel configurations and metadata';
COMMENT ON TABLE channel_performance IS 'Real-time performance metrics for each payment channel';
COMMENT ON TABLE routing_rules IS 'Business rules for intelligent routing decisions';
COMMENT ON TABLE routing_decisions IS 'Audit log of all routing decisions made';
