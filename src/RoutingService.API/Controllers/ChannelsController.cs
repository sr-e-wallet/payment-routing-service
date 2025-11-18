using MediatR;
using Microsoft.AspNetCore.Mvc;
using RoutingService.Application.Channels.Commands;
using RoutingService.Application.Common.Interfaces;

namespace RoutingService.API.Controllers;

[ApiController]
[Route("api/channels")]
public class ChannelsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IPaymentChannelRepository _channelRepository;
    private readonly IChannelPerformanceRepository _performanceRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ChannelsController> _logger;

    public ChannelsController(
        IMediator mediator,
        IPaymentChannelRepository channelRepository,
        IChannelPerformanceRepository performanceRepository,
        IUnitOfWork unitOfWork,
        ILogger<ChannelsController> logger)
    {
        _mediator = mediator;
        _channelRepository = channelRepository;
        _performanceRepository = performanceRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <summary>
    /// Get all payment channels
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllChannels()
    {
        var channels = await _channelRepository.GetAllActiveAsync();
        return Ok(channels);
    }

    /// <summary>
    /// Get channel by ID
    /// </summary>
    [HttpGet("{channelId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetChannelById(Guid channelId)
    {
        var channel = await _channelRepository.GetByIdAsync(channelId);
        
        if (channel == null)
        {
            return NotFound();
        }

        return Ok(channel);
    }

    /// <summary>
    /// Create new payment channel
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateChannel([FromBody] CreatePaymentChannelCommand command)
    {
        var channelId = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetChannelById), new { channelId }, new { id = channelId });
    }

    /// <summary>
    /// Activate a payment channel
    /// </summary>
    [HttpPut("{channelId:guid}/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActivateChannel(Guid channelId)
    {
        var channel = await _channelRepository.GetByIdAsync(channelId);
        
        if (channel == null)
        {
            return NotFound();
        }

        channel.Activate();
        await _channelRepository.UpdateAsync(channel);
        await _unitOfWork.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Deactivate a payment channel
    /// </summary>
    [HttpPut("{channelId:guid}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateChannel(Guid channelId)
    {
        var channel = await _channelRepository.GetByIdAsync(channelId);
        
        if (channel == null)
        {
            return NotFound();
        }

        channel.Deactivate();
        await _channelRepository.UpdateAsync(channel);
        await _unitOfWork.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Get channel performance metrics
    /// </summary>
    [HttpGet("{channelId:guid}/performance")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetChannelPerformance(Guid channelId)
    {
        var performance = await _performanceRepository.GetByChannelIdAsync(channelId);
        
        if (performance == null)
        {
            return NotFound();
        }

        var result = new
        {
            performance.ChannelId,
            performance.SuccessCount,
            performance.FailureCount,
            SuccessRate = performance.GetSuccessRate(),
            RecentSuccessRate = performance.GetRecentSuccessRate(),
            performance.AverageResponseTimeMs,
            performance.RecentAverageResponseTimeMs,
            performance.TotalAmountProcessed,
            performance.LastFailureTime,
            performance.LastUpdated
        };

        return Ok(result);
    }

    /// <summary>
    /// Reset circuit breaker for a channel
    /// </summary>
    [HttpPut("{channelId:guid}/circuit-breaker/reset")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResetCircuitBreaker(Guid channelId)
    {
        var channel = await _channelRepository.GetByIdAsync(channelId);
        
        if (channel == null)
        {
            return NotFound();
        }

        channel.CloseCircuitBreaker();
        await _channelRepository.UpdateAsync(channel);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Circuit breaker manually reset for channel {ChannelId}", channelId);

        return NoContent();
    }

    /// <summary>
    /// Manual health check for a channel
    /// </summary>
    [HttpPost("{channelId:guid}/health-check")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PerformHealthCheck(Guid channelId)
    {
        var channel = await _channelRepository.GetByIdAsync(channelId);
        
        if (channel == null)
        {
            return NotFound();
        }

        if (string.IsNullOrEmpty(channel.HealthCheckEndpoint))
        {
            return BadRequest(new { error = "Channel has no health check endpoint configured" });
        }

        bool isHealthy;
        try
        {
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            var response = await httpClient.GetAsync(channel.HealthCheckEndpoint);
            isHealthy = response.IsSuccessStatusCode;
        }
        catch
        {
            isHealthy = false;
        }

        channel.UpdateHealthStatus(isHealthy);
        await _channelRepository.UpdateAsync(channel);
        await _unitOfWork.SaveChangesAsync();

        return Ok(new { channelId, isHealthy, checkedAt = DateTime.UtcNow });
    }
}
