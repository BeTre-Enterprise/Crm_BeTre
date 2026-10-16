using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Application.Modules.Timeline.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/timeline")]
public sealed class TimelineController : ControllerBase
{
    private readonly ITimelineService _service;

    public TimelineController(ITimelineService service)
    {
        _service = service;
    }

    [Authorize(Policy = Capabilities.TimelineRead)]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<TimelineItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Search([FromQuery] TimelineQueryRequest request, CancellationToken ct)
    {
        var result = await _service.SearchAsync(request, ct);
        return Ok(result);
    }

    [Authorize(Policy = Capabilities.TimelineWrite)]
    [HttpPost("/api/v1/opportunities/{opportunityId:guid}/timeline-events")]
    [ProducesResponseType(typeof(OpportunityTimelineEventDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateOpportunityEvent(
        Guid opportunityId,
        [FromBody] OpportunityTimelineEventCreateRequest request,
        CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        var result = await _service.CreateOpportunityEventAsync(opportunityId, userId, request, ct);
        return Created($"/api/v1/timeline?entityType=Opportunity&entityId={opportunityId}", result);
    }
}
