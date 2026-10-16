using BeTre.Leads.Application.Auth;
using BeTre.Leads.Web.Security;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Proposals.Dtos;
using BeTre.Leads.Application.Modules.Proposals.Interfaces;
using BeTre.Leads.Application.Modules.Proposals.Sharing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Security.Claims;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class ProposalsController : ControllerBase
{
    private readonly IProposalService _service;
    private readonly IProposalShareService _shareService;

    public ProposalsController(IProposalService service, IProposalShareService shareService)
    {
        _service = service;
        _shareService = shareService;
    }

    [Authorize(Policy = Capabilities.ProposalsRead)]
    [HttpGet("proposals")]
    [ProducesResponseType(typeof(PagedResult<ProposalDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Search([FromQuery] ProposalListRequest request, CancellationToken ct)
    {

        if (request.includeRemoved && !CanSeeRemoved())
            return Forbid();

        var result = await _service.SearchAsync(request, ct);
        return Ok(result);
    }

    private bool CanSeeRemoved() =>
        RoleCapabilityMatrix.Allows(User.RoleNames(), Capabilities.ProposalsDelete);

    [Authorize(Policy = Capabilities.ProposalsRead)]
    [HttpGet("proposals/{id:guid}")]
    [ProducesResponseType(typeof(ProposalDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken ct,
        [FromQuery] bool includeRemoved = false)
    {
        if (includeRemoved && !CanSeeRemoved())
            return Forbid();

        var result = await _service.GetByIdAsync(id, ct, includeRemoved);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.ProposalsExport)]
    [HttpGet("proposals/{id:guid}/document.html")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK, "text/html")]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Document(Guid id, CancellationToken ct)
    {
        var html = await _service.GenerateHtmlAsync(id, ct);
        return html is null ? NotFound() : Content(html, "text/html; charset=utf-8");
    }

    [Authorize(Policy = Capabilities.ProposalsExport)]
    [HttpGet("proposals/{id:guid}/document.pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, "application/pdf")]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PdfDocument(Guid id, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        var pdf = await _service.GeneratePdfAsync(id, userId, ct);
        return pdf is null ? NotFound() : File(pdf.Content, pdf.ContentType, pdf.FileName);
    }

    [Authorize(Policy = Capabilities.ProposalsWrite)]
    [HttpPost("opportunities/{opportunityId:guid}/proposals")]
    [ProducesResponseType(typeof(ProposalDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(Guid opportunityId, [FromBody] ProposalUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(opportunityId, request, ct);
        return Created($"/api/v1/proposals/{result.Id}", result);
    }

    [Authorize(Policy = Capabilities.ProposalsWrite)]
    [HttpPost("proposals/from-estimate")]
    [ProducesResponseType(typeof(ProposalDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateFromEstimate([FromBody] ProposalFromEstimateRequest request, CancellationToken ct)
    {
        var result = await _service.CreateFromEstimateAsync(request, ct);
        return result is null ? NotFound() : Created($"/api/v1/proposals/{result.Id}", result);
    }

    [Authorize(Policy = Capabilities.ProposalsWrite)]
    [HttpPut("proposals/{id:guid}")]
    [ProducesResponseType(typeof(ProposalDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] ProposalUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.ProposalsSend)]
    [HttpPost("proposals/{id:guid}/send")]
    [ProducesResponseType(typeof(ProposalDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Send(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ProposalSendRequest? request,
        CancellationToken ct)
    {
        var actorUserId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : (Guid?)null;
        var result = await _service.SendAsync(id, request ?? new ProposalSendRequest(false, null), actorUserId, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.ProposalsWrite)]
    [HttpPost("proposals/{id:guid}/revisions")]
    [ProducesResponseType(typeof(ProposalDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateRevision(
        Guid id,
        [FromBody] ProposalRevisionRequest request,
        CancellationToken ct)
    {
        var result = await _service.CreateRevisionAsync(id, request, ct);
        return result is null ? NotFound() : Created($"/api/v1/proposals/{result.Id}", result);
    }

    [Authorize(Policy = Capabilities.ProposalsRead)]
    [HttpGet("opportunities/{opportunityId:guid}/proposals/versions")]
    [ProducesResponseType(typeof(IReadOnlyList<ProposalVersionSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetVersions(Guid opportunityId, CancellationToken ct)
    {
        return Ok(await _service.GetVersionsAsync(opportunityId, ct));
    }

    [Authorize(Policy = Capabilities.ProposalsDecide)]
    [HttpPost("proposals/{id:guid}/accept")]
    [ProducesResponseType(typeof(ProposalDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Accept(Guid id, CancellationToken ct)
    {
        var result = await _service.AcceptAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.ProposalsDecide)]
    [HttpPost("proposals/{id:guid}/reject")]
    [ProducesResponseType(typeof(ProposalDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reject(Guid id, [FromBody] ProposalRejectRequest request, CancellationToken ct)
    {
        var result = await _service.RejectAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.ProposalsDecide)]
    [HttpPost("proposals/{id:guid}/cancel")]
    [ProducesResponseType(typeof(ProposalDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        Guid id,
        [FromBody] ProposalCancelRequest request,
        CancellationToken ct)
    {
        var result = await _service.CancelAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.ProposalsDelete)]
    [HttpDelete("proposals/{id:guid}")]
    [ProducesResponseType(typeof(ProposalDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProposalHardDeleteRefusalDto), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken ct,
        [FromQuery] string? reason = null,
        [FromQuery] bool permanent = false)
    {
        if (!permanent)
        {
            var removed = await _service.RemoveAsync(id, reason, ct);
            return removed is null ? NotFound() : Ok(removed);
        }

        var refusal = await _service.HardDeleteAsync(id, reason, ct);
        return refusal is null ? NoContent() : Conflict(refusal);
    }

    [Authorize(Policy = Capabilities.ProposalsDelete)]
    [HttpPost("proposals/{id:guid}/restore")]
    [ProducesResponseType(typeof(ProposalDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Restore(Guid id, CancellationToken ct)
    {
        var result = await _service.RestoreAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.ProposalsSend)]
    [HttpPost("proposals/{id:guid}/share-link")]
    [ProducesResponseType(typeof(ProposalShareLinkCreatedDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateShareLink(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ProposalShareLinkCreateRequest? request,
        CancellationToken ct)
    {
        var actorUserId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : (Guid?)null;

        var result = await _shareService.CreateAsync(
            id,
            request ?? new ProposalShareLinkCreateRequest(),
            actorUserId,
            ct);

        return result is null ? NotFound() : Created($"/api/v1/proposals/{id}/share-link", result);
    }

    [Authorize(Policy = Capabilities.ProposalsRead)]
    [HttpGet("proposals/{id:guid}/share-link")]
    [ProducesResponseType(typeof(ProposalShareLinkStatusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetShareLink(Guid id, CancellationToken ct)
    {
        var result = await _shareService.GetStatusAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.ProposalsSend)]
    [HttpDelete("proposals/{id:guid}/share-link")]
    [ProducesResponseType(typeof(ProposalShareLinkStatusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeShareLink(
        Guid id,
        CancellationToken ct,
        [FromQuery] string? reason = null)
    {
        var result = await _shareService.RevokeAsync(id, new ProposalShareLinkRevokeRequest(reason), ct);
        return result is null ? NotFound() : Ok(result);
    }
}
