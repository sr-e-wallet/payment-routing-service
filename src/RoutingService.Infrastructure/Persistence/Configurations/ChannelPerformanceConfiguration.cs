using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoutingService.Domain.Aggregates;

namespace RoutingService.Infrastructure.Persistence.Configurations;

public class ChannelPerformanceConfiguration : IEntityTypeConfiguration<ChannelPerformance>
{
    public void Configure(EntityTypeBuilder<ChannelPerformance> builder)
    {
        builder.ToTable("channel_performance");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");

        builder.Property(x => x.ChannelId)
            .HasColumnName("channel_id")
            .IsRequired();

        builder.Property(x => x.SuccessCount)
            .HasColumnName("success_count")
            .IsRequired();

        builder.Property(x => x.FailureCount)
            .HasColumnName("failure_count")
            .IsRequired();

        builder.Property(x => x.TotalAmountProcessed)
            .HasColumnName("total_amount")
            .HasColumnType("decimal(18,4)")
            .IsRequired();

        builder.Property(x => x.AverageResponseTimeMs)
            .HasColumnName("average_response_time_ms")
            .IsRequired();

        builder.Property(x => x.LastFailureTime)
            .HasColumnName("last_failure_time");

        builder.Property(x => x.LastUpdated)
            .HasColumnName("last_updated")
            .IsRequired();

        builder.Property(x => x.RecentSuccessCount)
            .HasColumnName("recent_success_count")
            .IsRequired();

        builder.Property(x => x.RecentFailureCount)
            .HasColumnName("recent_failure_count")
            .IsRequired();

        builder.Property(x => x.RecentAverageResponseTimeMs)
            .HasColumnName("recent_average_response_time_ms")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        // Indexes
        builder.HasIndex(x => x.ChannelId).IsUnique();
        builder.HasIndex(x => x.LastUpdated);

        // Ignore domain events and navigation properties
        builder.Ignore(x => x.DomainEvents);
    }
}
