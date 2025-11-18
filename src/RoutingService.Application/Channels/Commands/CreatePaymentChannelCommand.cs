using MediatR;

namespace RoutingService.Application.Channels.Commands;

public record CreatePaymentChannelCommand(
    string Name,
    string ProviderName,
    string ChannelType,
    List<string> SupportedCurrencies,
    List<string> SupportedOperations,
    CostConfigDto CostConfig,
    LimitsDto Limits,
    string? HealthCheckEndpoint = null) : IRequest<Guid>;

public class CostConfigDto
{
    public string Type { get; set; } = "Percentage"; // Percentage, Fixed, Tiered, Hybrid
    public decimal Rate { get; set; }
    public decimal MinFee { get; set; }
    public decimal MaxFee { get; set; }
    public decimal FixedFee { get; set; }
}

public class LimitsDto
{
    public decimal MinAmount { get; set; }
    public decimal MaxAmount { get; set; }
    public decimal DailyLimit { get; set; }
    public decimal MonthlyLimit { get; set; }
    public int MaxTransactionsPerDay { get; set; }
}
