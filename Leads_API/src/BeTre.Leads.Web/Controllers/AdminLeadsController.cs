using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Deduplication.Dtos;
using BeTre.Leads.Application.Modules.Deduplication.Interfaces;
using BeTre.Leads.Application.Modules.Leads.Dtos;
using BeTre.Leads.Application.Modules.Leads.Interfaces;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using BeTre.Leads.Web.Security;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/admin/leads")]
public sealed class AdminLeadsController : ControllerBase
{
    private readonly IAdminLeadService _service;
    private readonly IDeduplicationService _deduplication;

    public AdminLeadsController(IAdminLeadService service, IDeduplicationService deduplication)
    {
        _service = service;
        _deduplication = deduplication;
    }

    [Authorize(Policy = Capabilities.LeadsRead)]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<LeadAdminListItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Search([FromQuery] LeadAdminQueryRequest request, CancellationToken ct)
    {
        var result = await _service.SearchAsync(request, ct);
        return Ok(result);
    }

    [Authorize(Policy = Capabilities.LeadsRead)]
    [HttpPost("duplicates/preflight")]
    [ProducesResponseType(typeof(DuplicateCandidatesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> PreflightDuplicates(
        [FromBody] LeadPreflightRequest request,
        CancellationToken ct) =>
        Ok(await _deduplication.PreflightLeadAsync(request, ct));

    [Authorize(Policy = Capabilities.LeadsRead)]
    [HttpGet("duplicates")]
    [ProducesResponseType(typeof(DuplicateCandidatesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDuplicates([FromQuery] Guid leadId, CancellationToken ct)
    {
        var result = await _deduplication.GetLeadDuplicatesAsync(leadId, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.LeadsRead)]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(LeadAdminDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, [FromQuery] bool includeSensitive = false, CancellationToken ct = default)
    {

        var canReadSensitive = User.ScopeFor(Capabilities.LeadsReadSensitive) != OwnershipScope.None;
        var result = await _service.GetByIdAsync(id, includeSensitive, canReadSensitive, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.LeadsWrite)]
    [HttpPost]
    [ProducesResponseType(typeof(LeadAdminDetails), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] LeadAdminUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);
        return Created($"/api/v1/admin/leads/{result.Id}", result);
    }

    [Authorize(Policy = Capabilities.LeadsWrite)]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(LeadAdminDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] LeadAdminUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.LeadsMerge)]
    [HttpPost("{winnerId:guid}/merge/preview")]
    [ProducesResponseType(typeof(MergePreviewResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PreviewMerge(
        Guid winnerId,
        [FromBody] MergeRequest request,
        CancellationToken ct)
    {
        var result = await _deduplication.PreviewLeadMergeAsync(winnerId, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.LeadsMerge)]
    [HttpPost("{winnerId:guid}/merge")]
    [ProducesResponseType(typeof(MergeResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Merge(Guid winnerId, [FromBody] MergeRequest request, CancellationToken ct)
    {
        var result = await _deduplication.MergeLeadAsync(winnerId, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.LeadsDelete)]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await _service.DeleteAsync(id, ct);
        return deleted ? NoContent() : NotFound();
    }

    [Authorize(Policy = Capabilities.LeadsAssign)]
    [HttpPost("{id:guid}/assign-owner")]
    [ProducesResponseType(typeof(LeadAdminDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignOwner(Guid id, [FromBody] LeadAssignOwnerRequest request, CancellationToken ct)
    {
        var result = await _service.AssignOwnerAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.LeadsWrite)]
    [HttpPost("{id:guid}/mark-processed")]
    [ProducesResponseType(typeof(LeadAdminDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkProcessed(Guid id, CancellationToken ct)
    {
        var result = await _service.MarkProcessedAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.LeadsWrite)]
    [HttpPost("{id:guid}/discard")]
    [ProducesResponseType(typeof(LeadAdminDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Discard(Guid id, [FromBody] LeadDiscardRequest request, CancellationToken ct)
    {
        var result = await _service.DiscardAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.LeadsWrite)]
    [HttpPut("{id:guid}/priority")]
    [ProducesResponseType(typeof(LeadAdminDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetPriority(
        Guid id,
        [FromBody] LeadPriorityRequest request,
        CancellationToken ct)
    {
        var result = await _service.SetPriorityAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.LeadsRead)]
    [HttpGet("{id:guid}/score")]
    [ProducesResponseType(typeof(LeadScoreExplanation), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExplainScore(Guid id, CancellationToken ct)
    {
        var result = await _service.ExplainScoreAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.LeadsWrite)]
    [HttpPost("rescore")]
    [ProducesResponseType(typeof(LeadRescoreResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Rescore([FromQuery] int limit = 100, CancellationToken ct = default) =>
        Ok(await _service.RescoreOutdatedAsync(limit, ct));

    [Authorize(Policy = Capabilities.LeadsRead)]
    [HttpGet("converted-into")]
    [ProducesResponseType(typeof(IReadOnlyCollection<LeadAdminListItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ConvertedInto(
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? contactId,
        [FromQuery] Guid? opportunityId,
        CancellationToken ct) =>
        Ok(await _service.FindConvertedIntoAsync(companyId, contactId, opportunityId, ct));

    [Authorize(Policy = Capabilities.LeadsQualify)]
    [HttpGet("{id:guid}/conversion-suggestions")]
    [ProducesResponseType(typeof(LeadConversionSuggestions), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConversionSuggestions(Guid id, CancellationToken ct)
    {
        var result = await _deduplication.GetLeadConversionSuggestionsAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.LeadsQualify)]
    [HttpPost("{id:guid}/convert")]
    [ProducesResponseType(typeof(LeadConversionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Convert(Guid id, [FromBody] LeadConvertRequest request, CancellationToken ct)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var actorUserId))
            return Forbid();

        var result = await _service.ConvertAsync(id, actorUserId, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.LeadsQualify)]
    [HttpPost("{id:guid}/qualify")]
    [ProducesResponseType(typeof(LeadQualificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Qualify(Guid id, [FromBody] LeadQualifyRequest request, CancellationToken ct)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var actorUserId))
            return Forbid();

        var result = await _service.QualifyAsync(id, actorUserId, request, ct);
        return result is null ? NotFound() : Ok(result);
    }
}
