using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Opportunities.Dtos;
using BeTre.Leads.Application.Modules.Opportunities.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/opportunity-stages")]
public sealed class OpportunityStagesController : ControllerBase
{
    private readonly IOpportunityStageService _service;

    public OpportunityStagesController(IOpportunityStageService service)
    {
        _service = service;
    }

    [Authorize(Policy = Capabilities.PipelineConfigRead)]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<OpportunityStageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List([FromQuery] bool activeOnly = false, CancellationToken ct = default) =>
        Ok(await _service.ListAsync(activeOnly, ct));

    [Authorize(Policy = Capabilities.PipelineConfigRead)]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OpportunityStageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.PipelineConfigWrite)]
    [HttpPost]
    [ProducesResponseType(typeof(OpportunityStageDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] OpportunityStageRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);
        return Created($"/api/v1/opportunity-stages/{result.Id}", result);
    }

    [Authorize(Policy = Capabilities.PipelineConfigWrite)]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(OpportunityStageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] OpportunityStageRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.PipelineConfigWrite)]
    [HttpPost("{id:guid}/deactivate")]
    [ProducesResponseType(typeof(OpportunityStageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        var result = await _service.DeactivateAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.PipelineConfigWrite)]
    [HttpPost("reorder")]
    [ProducesResponseType(typeof(IReadOnlyCollection<OpportunityStageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Reorder(
        [FromBody] ReorderOpportunityStagesRequest request,
        CancellationToken ct)
    {
        return Ok(await _service.ReorderAsync(request, ct));
    }

    [Authorize(Policy = Capabilities.PipelineConfigWrite)]
    [HttpPost("{id:guid}/activate")]
    [ProducesResponseType(typeof(OpportunityStageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        var result = await _service.ActivateAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.PipelineConfigDelete)]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] string? reason, CancellationToken ct) =>
        await _service.DeleteAsync(id, reason, ct) ? NoContent() : NotFound();
}
