using MediatR;
using RoutingService.Domain.Aggregates;

namespace RoutingService.Application.Routing.Queries;

public record GetAvailableChannelsQuery(
    decimal Amount,
    string Currency,
    string OperationType) : IRequest<List<PaymentChannelDto>>;

public class PaymentChannelDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string ChannelType { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsHealthy { get; set; }
    public decimal MinAmount { get; set; }
    public decimal MaxAmount { get; set; }
    public decimal EstimatedCost { get; set; }
    public decimal SuccessRate { get; set; }
    public double AverageResponseTimeMs { get; set; }
}
