using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Opportunities.Dtos;
using BeTre.Leads.Application.Modules.Opportunities.Interfaces;
using BeTre.Leads.Application.Modules.Opportunities.Stakeholders;
using BeTre.Leads.Application.Modules.Opportunities.Terms;
using BeTre.Leads.Application.Modules.Overview.Dtos;
using BeTre.Leads.Application.Modules.Overview.Interfaces;
using Microsoft.AspNetCore.Authorization;
using BeTre.Leads.Web.Security;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/opportunities")]
public sealed class OpportunitiesController : ControllerBase
{
    private readonly IOpportunityService _service;
    private readonly IResourceOwnershipReader _ownership;
    private readonly IOpportunityOverviewService _overview;
    private readonly IOpportunityTermService _terms;
    private readonly IOpportunityStakeholderService _stakeholders;

    public OpportunitiesController(
        IOpportunityService service,
        IResourceOwnershipReader ownership,
        IOpportunityOverviewService overview,
        IOpportunityTermService terms,
        IOpportunityStakeholderService stakeholders)
    {
        _service = service;
        _ownership = ownership;
        _overview = overview;
        _terms = terms;
        _stakeholders = stakeholders;
    }

    [Authorize(Policy = Capabilities.OpportunitiesRead)]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<OpportunityDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Search([FromQuery] OpportunityListRequest request, CancellationToken ct)
    {
        var result = await _service.SearchAsync(request, ct);
        return Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesRead)]
    [HttpGet("board")]
    [ProducesResponseType(typeof(OpportunityBoardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetBoard([FromQuery] OpportunityBoardRequest request, CancellationToken ct)
    {

        return Ok(await _service.GetBoardAsync(
            request,
            User.ScopeFor(Capabilities.OpportunitiesRead),
            User.UserId(),
            ct));
    }

    [Authorize(Policy = Capabilities.OpportunitiesRead)]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OpportunityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesRead)]
    [HttpGet("{id:guid}/overview")]
    [ProducesResponseType(typeof(OpportunityOverviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOverview(Guid id, CancellationToken ct)
    {
        var result = await _overview.GetAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesRead)]
    [HttpGet("{id:guid}/stage-history")]
    [ProducesResponseType(typeof(IReadOnlyCollection<OpportunityStageHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStageHistory(Guid id, CancellationToken ct)
    {
        var result = await _service.GetStageHistoryAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesRead)]
    [HttpGet("{id:guid}/terms")]
    [ProducesResponseType(typeof(IReadOnlyCollection<OpportunityTermDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListTerms(Guid id, CancellationToken ct)
    {
        var result = await _terms.ListAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesRead)]
    [HttpGet("{id:guid}/stakeholders")]
    [ProducesResponseType(typeof(IReadOnlyCollection<OpportunityStakeholderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListStakeholders(Guid id, CancellationToken ct)
    {
        var result = await _stakeholders.ListAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesWrite)]
    [HttpPost("{id:guid}/stakeholders")]
    [ProducesResponseType(typeof(OpportunityStakeholderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddStakeholder(Guid id, [FromBody] OpportunityStakeholderUpsertRequest request, CancellationToken ct)
    {
        var result = await _stakeholders.AddAsync(id, request, ct);
        return result is null
            ? NotFound()
            : Created($"/api/v1/opportunities/{id}/stakeholders/{result.Id}", result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesWrite)]
    [HttpPut("{id:guid}/stakeholders/{stakeholderId:guid}")]
    [ProducesResponseType(typeof(OpportunityStakeholderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStakeholder(Guid id, Guid stakeholderId, [FromBody] OpportunityStakeholderUpsertRequest request, CancellationToken ct)
    {
        var result = await _stakeholders.UpdateAsync(id, stakeholderId, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesWrite)]
    [HttpDelete("{id:guid}/stakeholders/{stakeholderId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveStakeholder(Guid id, Guid stakeholderId, CancellationToken ct)
    {
        var removed = await _stakeholders.RemoveAsync(id, stakeholderId, ct);
        return removed ? NoContent() : NotFound();
    }

    [Authorize(Policy = Capabilities.OpportunitiesRead)]
    [HttpGet("{id:guid}/commercial-summary")]
    [ProducesResponseType(typeof(OpportunityCommercialSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCommercialSummary(Guid id, CancellationToken ct)
    {
        var result = await _terms.SummarizeAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesWrite)]
    [HttpPost("{id:guid}/terms")]
    [ProducesResponseType(typeof(OpportunityTermDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateTerm(Guid id, [FromBody] OpportunityTermUpsertRequest request, CancellationToken ct)
    {
        var result = await _terms.CreateAsync(id, request, ct);
        return result is null
            ? NotFound()
            : Created($"/api/v1/opportunities/{id}/terms/{result.Id}", result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesWrite)]
    [HttpPut("{id:guid}/terms/{termId:guid}")]
    [ProducesResponseType(typeof(OpportunityTermDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateTerm(Guid id, Guid termId, [FromBody] OpportunityTermUpsertRequest request, CancellationToken ct)
    {
        var result = await _terms.UpdateAsync(id, termId, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesWrite)]
    [HttpDelete("{id:guid}/terms/{termId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTerm(Guid id, Guid termId, CancellationToken ct)
    {
        var removed = await _terms.DeleteAsync(id, termId, ct);
        return removed ? NoContent() : NotFound();
    }

    [Authorize(Policy = Capabilities.OpportunitiesWrite)]
    [HttpPost]
    [ProducesResponseType(typeof(OpportunityDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] OpportunityUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);
        return Created($"/api/v1/opportunities/{result.Id}", result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesWrite)]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(OpportunityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] OpportunityUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesMoveStage)]
    [HttpPost("{id:guid}/move-stage")]
    [ProducesResponseType(typeof(OpportunityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MoveStage(Guid id, [FromBody] MoveOpportunityStageRequest request, CancellationToken ct)
    {
        var changedByUserId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : (Guid?)null;

        var result = await _service.MoveStageAsync(id, request, changedByUserId, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesClose)]
    [HttpPost("{id:guid}/mark-won")]
    [ProducesResponseType(typeof(OpportunityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkWon(Guid id, [FromBody] MarkOpportunityWonRequest request, CancellationToken ct)
    {
        var result = await _service.MarkWonAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesClose)]
    [HttpPost("{id:guid}/mark-lost")]
    [ProducesResponseType(typeof(OpportunityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkLost(Guid id, [FromBody] MarkOpportunityLostRequest request, CancellationToken ct)
    {
        var result = await _service.MarkLostAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesClose)]
    [HttpPost("{id:guid}/reopen")]
    [ProducesResponseType(typeof(OpportunityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reopen(Guid id, CancellationToken ct)
    {
        var result = await _service.ReopenAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.OpportunitiesDelete)]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var denied = OwnershipGuard.Check(
            this,
            Capabilities.OpportunitiesDelete,
            await _ownership.GetOpportunityOwnershipAsync(id, ct),
            "oportunidades");

        if (denied is not null)
            return denied;

        return await _service.DeleteAsync(id, ct) ? NoContent() : NotFound();
    }
}
