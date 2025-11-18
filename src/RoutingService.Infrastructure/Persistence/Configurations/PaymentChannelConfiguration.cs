using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoutingService.Domain.Aggregates;
using RoutingService.Domain.Enums;
using System.Text.Json;

namespace RoutingService.Infrastructure.Persistence.Configurations;

public class PaymentChannelConfiguration : IEntityTypeConfiguration<PaymentChannel>
{
    public void Configure(EntityTypeBuilder<PaymentChannel> builder)
    {
        builder.ToTable("payment_channels");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.ProviderName)
            .HasColumnName("provider_name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.ChannelType)
            .HasColumnName("channel_type")
            .HasMaxLength(50)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(x => x.SupportedCurrencies)
            .HasColumnName("supported_currencies")
            .HasColumnType("jsonb")
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>())
            .IsRequired();

        builder.Property(x => x.SupportedOperations)
            .HasColumnName("supported_operations")
            .HasColumnType("jsonb")
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>())
            .IsRequired();

        // Cost Config as owned type
        builder.OwnsOne(x => x.CostConfig, costConfig =>
        {
            costConfig.Property(c => c.Type)
                .HasColumnName("cost_type")
                .HasConversion<string>();
            
            costConfig.Property(c => c.Rate)
                .HasColumnName("cost_rate")
                .HasColumnType("decimal(10,6)");
            
            costConfig.Property(c => c.MinFee)
                .HasColumnName("cost_min_fee")
                .HasColumnType("decimal(18,4)");
            
            costConfig.Property(c => c.MaxFee)
                .HasColumnName("cost_max_fee")
                .HasColumnType("decimal(18,4)");
            
            costConfig.Property(c => c.FixedFee)
                .HasColumnName("cost_fixed_fee")
                .HasColumnType("decimal(18,4)");
        });

        // Limits as owned type
        builder.OwnsOne(x => x.Limits, limits =>
        {
            limits.Property(l => l.MinAmount)
                .HasColumnName("min_amount")
                .HasColumnType("decimal(18,4)");
            
            limits.Property(l => l.MaxAmount)
                .HasColumnName("max_amount")
                .HasColumnType("decimal(18,4)");
            
            limits.Property(l => l.DailyLimit)
                .HasColumnName("daily_limit")
                .HasColumnType("decimal(18,4)");
            
            limits.Property(l => l.MonthlyLimit)
                .HasColumnName("monthly_limit")
                .HasColumnType("decimal(18,4)");
            
            limits.Property(l => l.MaxTransactionsPerDay)
                .HasColumnName("max_transactions_per_day");
        });

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .IsRequired();

        builder.Property(x => x.HealthCheckEndpoint)
            .HasColumnName("health_check_endpoint")
            .HasMaxLength(500);

        builder.Property(x => x.CircuitBreakerState)
            .HasColumnName("circuit_breaker_state")
            .HasMaxLength(20)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(x => x.LastHealthCheckAt)
            .HasColumnName("last_health_check_at");

        builder.Property(x => x.IsHealthy)
            .HasColumnName("is_healthy")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        // Indexes
        builder.HasIndex(x => x.Name);
        builder.HasIndex(x => x.IsActive);
        builder.HasIndex(x => x.ChannelType);

        // Ignore domain events
        builder.Ignore(x => x.DomainEvents);
    }
}
