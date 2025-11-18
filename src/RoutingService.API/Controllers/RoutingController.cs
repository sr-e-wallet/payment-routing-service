using MediatR;
using Microsoft.AspNetCore.Mvc;
using RoutingService.Application.Routing.Commands;
using RoutingService.Application.Routing.Queries;

namespace RoutingService.API.Controllers;

[ApiController]
[Route("api/routing")]
public class RoutingController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<RoutingController> _logger;

    public RoutingController(IMediator mediator, ILogger<RoutingController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Route a transaction to optimal payment channel
    /// </summary>
    [HttpPost("route-transaction")]
    [ProducesResponseType(typeof(RouteTransactionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RouteTransaction([FromBody] RouteTransactionCommand command)
    {
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(new { error = result.ErrorMessage });
        }

        return Ok(result);
    }

    /// <summary>
    /// Get available payment channels for specific criteria
    /// </summary>
    [HttpGet("available-channels")]
    [ProducesResponseType(typeof(List<PaymentChannelDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAvailableChannels(
        [FromQuery] decimal amount,
        [FromQuery] string currency,
        [FromQuery] string operationType)
    {
        var query = new GetAvailableChannelsQuery(amount, currency, operationType);
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    /// <summary>
    /// Update channel metrics after transaction
    /// </summary>
    [HttpPost("update-metrics")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateChannelMetrics([FromBody] UpdateChannelMetricsCommand command)
    {
        await _mediator.Send(command);
        return NoContent();
    }
}
