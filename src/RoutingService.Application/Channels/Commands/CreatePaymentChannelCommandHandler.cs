using MediatR;
using RoutingService.Application.Common.Interfaces;
using RoutingService.Domain.Aggregates;
using RoutingService.Domain.Enums;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Application.Channels.Commands;

public class CreatePaymentChannelCommandHandler : IRequestHandler<CreatePaymentChannelCommand, Guid>
{
    private readonly IPaymentChannelRepository _channelRepository;
    private readonly IChannelPerformanceRepository _performanceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreatePaymentChannelCommandHandler(
        IPaymentChannelRepository channelRepository,
        IChannelPerformanceRepository performanceRepository,
        IUnitOfWork unitOfWork)
    {
        _channelRepository = channelRepository;
        _performanceRepository = performanceRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreatePaymentChannelCommand request, CancellationToken cancellationToken)
    {
        // Parse channel type
        var channelType = Enum.Parse<PaymentChannelType>(request.ChannelType, true);

        // Create cost config
        var costType = Enum.Parse<CostType>(request.CostConfig.Type, true);
        var costConfig = new ChannelCostConfig(
            costType,
            request.CostConfig.Rate,
            request.CostConfig.MinFee,
            request.CostConfig.MaxFee,
            request.CostConfig.FixedFee);

        // Create limits
        var limits = new ChannelLimits(
            request.Limits.MinAmount,
            request.Limits.MaxAmount,
            request.Limits.DailyLimit,
            request.Limits.MonthlyLimit,
            request.Limits.MaxTransactionsPerDay);

        // Create channel
        var channel = new PaymentChannel(
            request.Name,
            request.ProviderName,
            channelType,
            request.SupportedCurrencies,
            request.SupportedOperations,
            costConfig,
            limits,
            request.HealthCheckEndpoint);

        await _channelRepository.AddAsync(channel, cancellationToken);

        // Initialize performance tracking
        var performance = new ChannelPerformance(channel.Id);
        await _performanceRepository.AddAsync(performance, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return channel.Id;
    }
}
