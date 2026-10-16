using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.CommercialReasons.Dtos;
using BeTre.Leads.Application.Modules.CommercialReasons.Interfaces;
using BeTre.Leads.Domain.CommercialReasons;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

public abstract class CommercialReasonsControllerBase<T> : ControllerBase where T : CommercialReason
{
    private readonly ICommercialReasonService<T> _service;
    private readonly string _route;

    protected CommercialReasonsControllerBase(ICommercialReasonService<T> service, string route)
    {
        _service = service;
        _route = route;
    }

    [Authorize(Policy = Capabilities.PipelineConfigRead)]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<CommercialReasonDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List([FromQuery] bool activeOnly = false, CancellationToken ct = default) =>
        Ok(await _service.ListAsync(activeOnly, ct));

    [Authorize(Policy = Capabilities.PipelineConfigRead)]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CommercialReasonDto), StatusCodes.Status200OK)]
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
    [ProducesResponseType(typeof(CommercialReasonDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] CommercialReasonCreateRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);
        return Created($"/api/v1/{_route}/{result.Id}", result);
    }

    [Authorize(Policy = Capabilities.PipelineConfigWrite)]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CommercialReasonDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] CommercialReasonUpdateRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.PipelineConfigWrite)]
    [HttpPost("{id:guid}/deactivate")]
    [ProducesResponseType(typeof(CommercialReasonDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        var result = await _service.DeactivateAsync(id, ct);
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

    [Authorize(Policy = Capabilities.PipelineConfigWrite)]
    [HttpPost("{id:guid}/activate")]
    [ProducesResponseType(typeof(CommercialReasonDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        var result = await _service.ActivateAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }
}

[ApiController]
[Route("api/v1/opportunity-loss-reasons")]
public sealed class OpportunityLossReasonsController : CommercialReasonsControllerBase<OpportunityLossReason>
{
    public OpportunityLossReasonsController(ICommercialReasonService<OpportunityLossReason> service)
        : base(service, "opportunity-loss-reasons") { }
}

[ApiController]
[Route("api/v1/lead-disqualification-reasons")]
public sealed class LeadDisqualificationReasonsController : CommercialReasonsControllerBase<LeadDisqualificationReason>
{
    public LeadDisqualificationReasonsController(ICommercialReasonService<LeadDisqualificationReason> service)
        : base(service, "lead-disqualification-reasons") { }
}
