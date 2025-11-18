using FluentValidation;
using RoutingService.Application.Routing.Commands;

namespace RoutingService.Application.Routing.Validators;

public class RouteTransactionCommandValidator : AbstractValidator<RouteTransactionCommand>
{
    public RouteTransactionCommandValidator()
    {
        RuleFor(x => x.TransactionId)
            .NotEmpty()
            .WithMessage("Transaction ID is required");

        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithMessage("Amount must be greater than zero");

        RuleFor(x => x.Currency)
            .NotEmpty()
            .Length(3)
            .WithMessage("Currency code must be 3 characters (e.g., VND, USD)");

        RuleFor(x => x.OperationType)
            .NotEmpty()
            .Must(BeValidOperationType)
            .WithMessage("Operation type must be one of: TopUp, Transfer, Withdraw, Payment, Refund");

        RuleFor(x => x.RoutingStrategy)
            .Must(BeValidStrategy)
            .When(x => !string.IsNullOrEmpty(x.RoutingStrategy))
            .WithMessage("Routing strategy must be one of: CostOptimized, SuccessRateOptimized, PerformanceOptimized, HybridScoring");
    }

    private bool BeValidOperationType(string operationType)
    {
        var validTypes = new[] { "TopUp", "Transfer", "Withdraw", "Payment", "Refund" };
        return validTypes.Contains(operationType, StringComparer.OrdinalIgnoreCase);
    }

    private bool BeValidStrategy(string? strategy)
    {
        if (string.IsNullOrEmpty(strategy))
            return true;

        var validStrategies = new[] { "CostOptimized", "SuccessRateOptimized", "PerformanceOptimized", "HybridScoring" };
        return validStrategies.Contains(strategy, StringComparer.OrdinalIgnoreCase);
    }
}
