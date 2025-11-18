using MediatR;
using RoutingService.Domain.Enums;

namespace RoutingService.Application.Routing.Commands;

public record RouteTransactionCommand(
    Guid TransactionId,
    TransactionType TransactionType,
    decimal Amount,
    string Currency,
    string OperationType,
    Guid? MerchantId = null,
    UserTier UserTier = UserTier.Standard,
    string? ChannelPreference = null,
    string? RoutingStrategy = "HybridScoring") : IRequest<RouteTransactionResult>;

public class RouteTransactionResult
{
    public bool IsSuccess { get; set; }
    public Guid? SelectedChannelId { get; set; }
    public string? SelectedChannelName { get; set; }
    public List<Guid> AlternativeChannels { get; set; } = new();
    public decimal RoutingScore { get; set; }
    public string Reason { get; set; } = string.Empty;
    public Dictionary<string, decimal> ScoreBreakdown { get; set; } = new();
    public string? ErrorMessage { get; set; }
}
