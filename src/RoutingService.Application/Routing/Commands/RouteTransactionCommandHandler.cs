using MediatR;
using Microsoft.Extensions.Logging;
using RoutingService.Application.Common.Interfaces;
using RoutingService.Domain.Services;
using RoutingService.Domain.Services.Strategies;
using RoutingService.Domain.ValueObjects;
using RoutingService.Domain.Events;

namespace RoutingService.Application.Routing.Commands;

public class RouteTransactionCommandHandler : IRequestHandler<RouteTransactionCommand, RouteTransactionResult>
{
    private readonly IPaymentChannelRepository _channelRepository;
    private readonly IChannelPerformanceRepository _performanceRepository;
    private readonly ICacheService _cacheService;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<RouteTransactionCommandHandler> _logger;
    private readonly Dictionary<string, IRoutingStrategy> _strategies;

    public RouteTransactionCommandHandler(
        IPaymentChannelRepository channelRepository,
        IChannelPerformanceRepository performanceRepository,
        ICacheService cacheService,
        IEventPublisher eventPublisher,
        ILogger<RouteTransactionCommandHandler> logger,
        IEnumerable<IRoutingStrategy> strategies)
    {
        _channelRepository = channelRepository;
        _performanceRepository = performanceRepository;
        _cacheService = cacheService;
        _eventPublisher = eventPublisher;
        _logger = logger;
        _strategies = strategies.ToDictionary(s => s.StrategyName, s => s);
    }

    public async Task<RouteTransactionResult> Handle(RouteTransactionCommand request, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Routing transaction {TransactionId} - Amount: {Amount} {Currency}, Type: {Type}",
                request.TransactionId, request.Amount, request.Currency, request.TransactionType);

            // 1. Create routing request
            var routingRequest = new RoutingRequest(
                request.TransactionId,
                request.TransactionType,
                request.Amount,
                request.Currency,
                request.OperationType,
                request.MerchantId,
                request.UserTier,
                request.ChannelPreference);

            // 2. Get available channels (with caching)
            var cacheKey = $"available_channels:{request.Currency}:{request.OperationType}";
            var availableChannels = await _cacheService.GetAsync<List<Domain.Aggregates.PaymentChannel>>(cacheKey, cancellationToken);

            if (availableChannels == null)
            {
                availableChannels = await _channelRepository.GetAvailableChannelsAsync(
                    request.Currency,
                    request.OperationType,
                    request.Amount,
                    cancellationToken);

                await _cacheService.SetAsync(cacheKey, availableChannels, TimeSpan.FromMinutes(5), cancellationToken);
            }

            // Filter channels that can handle the request
            var eligibleChannels = availableChannels.Where(c => c.CanHandle(routingRequest)).ToList();

            if (!eligibleChannels.Any())
            {
                _logger.LogWarning("No eligible channels found for transaction {TransactionId}", request.TransactionId);
                return new RouteTransactionResult
                {
                    IsSuccess = false,
                    ErrorMessage = "No eligible payment channels available for this transaction"
                };
            }

            // 3. Get performance metrics
            var channelIds = eligibleChannels.Select(c => c.Id).ToList();
            var performanceMetrics = await _performanceRepository.GetByChannelIdsAsync(channelIds, cancellationToken);

            // 4. Select routing strategy
            var strategyName = request.RoutingStrategy ?? "HybridScoring";
            if (!_strategies.TryGetValue(strategyName, out var strategy))
            {
                _logger.LogWarning("Unknown strategy {Strategy}, using HybridScoring", strategyName);
                strategy = _strategies["HybridScoring"];
            }

            // 5. Execute routing strategy
            var routingResult = await strategy.FindOptimalChannelAsync(
                routingRequest,
                eligibleChannels,
                performanceMetrics);

            if (!routingResult.IsSuccess || routingResult.SelectedChannel == null)
            {
                _logger.LogWarning("Routing failed for transaction {TransactionId}: {Error}", 
                    request.TransactionId, routingResult.ErrorMessage);
                
                return new RouteTransactionResult
                {
                    IsSuccess = false,
                    ErrorMessage = routingResult.ErrorMessage
                };
            }

            // 6. Publish routing event
            var channelSelectedEvent = new ChannelSelectedEvent(
                request.TransactionId,
                routingResult.SelectedChannel.Id,
                routingResult.SelectedChannel.Name,
                routingResult.RoutingScore,
                routingResult.Reason);

            await _eventPublisher.PublishAsync(channelSelectedEvent, cancellationToken);

            _logger.LogInformation(
                "Successfully routed transaction {TransactionId} to channel {Channel} with score {Score}",
                request.TransactionId, routingResult.SelectedChannel.Name, routingResult.RoutingScore);

            // 7. Return result
            return new RouteTransactionResult
            {
                IsSuccess = true,
                SelectedChannelId = routingResult.SelectedChannel.Id,
                SelectedChannelName = routingResult.SelectedChannel.Name,
                AlternativeChannels = routingResult.AlternativeChannels.Select(c => c.Id).ToList(),
                RoutingScore = routingResult.RoutingScore,
                Reason = routingResult.Reason,
                ScoreBreakdown = routingResult.ScoreBreakdown
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error routing transaction {TransactionId}", request.TransactionId);
            return new RouteTransactionResult
            {
                IsSuccess = false,
                ErrorMessage = $"Internal error: {ex.Message}"
            };
        }
    }
}
