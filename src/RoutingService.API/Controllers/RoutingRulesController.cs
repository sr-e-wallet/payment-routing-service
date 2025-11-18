using Microsoft.AspNetCore.Mvc;
using RoutingService.Application.Common.Interfaces;
using RoutingService.Domain.Aggregates;

namespace RoutingService.API.Controllers;

[ApiController]
[Route("api/routing-rules")]
public class RoutingRulesController : ControllerBase
{
    private readonly IRoutingRuleRepository _ruleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RoutingRulesController> _logger;

    public RoutingRulesController(
        IRoutingRuleRepository ruleRepository,
        IUnitOfWork unitOfWork,
        ILogger<RoutingRulesController> logger)
    {
        _ruleRepository = ruleRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <summary>
    /// Get all routing rules
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllRules()
    {
        var rules = await _ruleRepository.GetAllAsync();
        return Ok(rules);
    }

    /// <summary>
    /// Get active routing rules
    /// </summary>
    [HttpGet("active")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveRules()
    {
        var rules = await _ruleRepository.GetActiveRulesAsync();
        return Ok(rules);
    }

    /// <summary>
    /// Get rule by ID
    /// </summary>
    [HttpGet("{ruleId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRuleById(Guid ruleId)
    {
        var rule = await _ruleRepository.GetByIdAsync(ruleId);
        
        if (rule == null)
        {
            return NotFound();
        }

        return Ok(rule);
    }

    /// <summary>
    /// Create routing rule
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateRule([FromBody] CreateRoutingRuleRequest request)
    {
        try
        {
            var rule = new RoutingRule(
                request.Name,
                request.Priority,
                request.Conditions,
                request.Action,
                request.EffectiveFrom,
                request.EffectiveTo,
                request.Description);

            await _ruleRepository.AddAsync(rule);
            await _unitOfWork.SaveChangesAsync();

            return CreatedAtAction(nameof(GetRuleById), new { ruleId = rule.Id }, new { id = rule.Id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating routing rule");
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Update routing rule
    /// </summary>
    [HttpPut("{ruleId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateRule(Guid ruleId, [FromBody] UpdateRoutingRuleRequest request)
    {
        var rule = await _ruleRepository.GetByIdAsync(ruleId);
        
        if (rule == null)
        {
            return NotFound();
        }

        try
        {
            rule.UpdateRule(
                request.Name,
                request.Priority,
                request.Conditions,
                request.Action,
                request.EffectiveFrom,
                request.EffectiveTo,
                request.Description);

            await _ruleRepository.UpdateAsync(rule);
            await _unitOfWork.SaveChangesAsync();

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating routing rule {RuleId}", ruleId);
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Activate routing rule
    /// </summary>
    [HttpPut("{ruleId:guid}/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActivateRule(Guid ruleId)
    {
        var rule = await _ruleRepository.GetByIdAsync(ruleId);
        
        if (rule == null)
        {
            return NotFound();
        }

        rule.Activate();
        await _ruleRepository.UpdateAsync(rule);
        await _unitOfWork.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Deactivate routing rule
    /// </summary>
    [HttpPut("{ruleId:guid}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateRule(Guid ruleId)
    {
        var rule = await _ruleRepository.GetByIdAsync(ruleId);
        
        if (rule == null)
        {
            return NotFound();
        }

        rule.Deactivate();
        await _ruleRepository.UpdateAsync(rule);
        await _unitOfWork.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Delete routing rule
    /// </summary>
    [HttpDelete("{ruleId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteRule(Guid ruleId)
    {
        var rule = await _ruleRepository.GetByIdAsync(ruleId);
        
        if (rule == null)
        {
            return NotFound();
        }

        await _ruleRepository.DeleteAsync(ruleId);
        await _unitOfWork.SaveChangesAsync();

        return NoContent();
    }
}

public record CreateRoutingRuleRequest(
    string Name,
    int Priority,
    string Conditions,
    string Action,
    DateTime EffectiveFrom,
    DateTime? EffectiveTo = null,
    string? Description = null);

public record UpdateRoutingRuleRequest(
    string? Name = null,
    int? Priority = null,
    string? Conditions = null,
    string? Action = null,
    DateTime? EffectiveFrom = null,
    DateTime? EffectiveTo = null,
    string? Description = null);
