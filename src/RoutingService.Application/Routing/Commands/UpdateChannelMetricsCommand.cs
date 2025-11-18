using MediatR;

namespace RoutingService.Application.Routing.Commands;

public record UpdateChannelMetricsCommand(
    Guid ChannelId,
    bool IsSuccess,
    decimal Amount,
    TimeSpan ResponseTime) : IRequest<Unit>;
