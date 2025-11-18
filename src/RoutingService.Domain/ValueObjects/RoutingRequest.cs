using RoutingService.Domain.Common;
using RoutingService.Domain.Enums;

namespace RoutingService.Domain.ValueObjects;

public class RoutingRequest : ValueObject
{
    public Guid TransactionId { get; private set; }
    public TransactionType TransactionType { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public string OperationType { get; private set; } = string.Empty;
    public Guid? MerchantId { get; private set; }
    public UserTier UserTier { get; private set; }
    public string? ChannelPreference { get; private set; }
    public Dictionary<string, object> AdditionalContext { get; private set; } = new();

    private RoutingRequest()
    {
    }

    public RoutingRequest(
        Guid transactionId,
        TransactionType transactionType,
        decimal amount,
        string currency,
        string operationType,
        Guid? merchantId = null,
        UserTier userTier = UserTier.Standard,
        string? channelPreference = null,
        Dictionary<string, object>? additionalContext = null)
    {
        if (amount <= 0)
            throw new ArgumentException("Amount must be greater than zero", nameof(amount));

        if (string.IsNullOrWhiteSpace(currency))
            throw new ArgumentException("Currency is required", nameof(currency));

        if (string.IsNullOrWhiteSpace(operationType))
            throw new ArgumentException("Operation type is required", nameof(operationType));

        TransactionId = transactionId;
        TransactionType = transactionType;
        Amount = amount;
        Currency = currency.ToUpperInvariant();
        OperationType = operationType;
        MerchantId = merchantId;
        UserTier = userTier;
        ChannelPreference = channelPreference;
        AdditionalContext = additionalContext ?? new Dictionary<string, object>();
    }

    public bool IsPeakHour()
    {
        var hour = DateTime.UtcNow.Hour;
        // Peak hours: 9 AM - 5 PM UTC
        return hour >= 9 && hour <= 17;
    }

    public bool IsHighValue()
    {
        // High value transactions > 10,000,000 VND or equivalent
        return Amount > 10_000_000;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return TransactionId;
        yield return TransactionType;
        yield return Amount;
        yield return Currency;
        yield return OperationType;
    }
}
