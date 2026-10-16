using System.Security.Claims;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Crm.Dtos;
using BeTre.Leads.Application.Modules.Crm.Interfaces;
using BeTre.Leads.Application.Modules.WorkQueue.Dtos;
using BeTre.Leads.Application.Modules.WorkQueue.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/crm")]
public sealed class CrmController : ControllerBase
{
    private readonly ICrmDashboardService _service;
    private readonly IWorkQueueService _workQueue;

    public CrmController(ICrmDashboardService service, IWorkQueueService workQueue)
    {
        _service = service;
        _workQueue = workQueue;
    }

    [Authorize(Policy = Capabilities.CrmRead)]
    [HttpGet("overview")]
    [ProducesResponseType(typeof(CrmOverviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Overview([FromQuery] CrmDashboardQueryRequest request, CancellationToken ct)
    {
        if (request.from is not null && request.to is not null && request.from > request.to)
            return BadRequest(new ApiError(StatusCodes.Status400BadRequest, "from must be less than or equal to to.", "invalid_date_range"));

        var result = await _service.GetOverviewAsync(request, ct);
        return Ok(result);
    }

    [Authorize(Policy = Capabilities.CrmRead)]
    [HttpGet("my-work")]
    [ProducesResponseType(typeof(CrmMyWorkDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> MyWork([FromQuery] CrmDashboardQueryRequest request, CancellationToken ct)
    {
        if (request.from is not null && request.to is not null && request.from > request.to)
            return BadRequest(new ApiError(StatusCodes.Status400BadRequest, "from must be less than or equal to to.", "invalid_date_range"));

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var authenticatedUserId))
            return Unauthorized();

        var requestedOwnerId = request.ownerId ?? authenticatedUserId;
        var isAdmin = User.IsInRole(AuthRoles.Admin);

        if (!isAdmin && requestedOwnerId != authenticatedUserId)
            return Forbid();

        var result = await _service.GetMyWorkAsync(requestedOwnerId, request, ct);
        return Ok(result);
    }

    [Authorize(Policy = Capabilities.CrmRead)]
    [HttpGet("work-queue")]
    [ProducesResponseType(typeof(WorkQueueResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> WorkQueue([FromQuery] WorkQueueRequest request, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var authenticatedUserId))
            return Unauthorized();

        var requestedOwnerId = request.ownerId ?? authenticatedUserId;
        var isAdmin = User.IsInRole(AuthRoles.Admin);
        var isManager = User.IsInRole(AuthRoles.GestorComercial);

        if (!isAdmin && !isManager && requestedOwnerId != authenticatedUserId)
            return Forbid();

        var roles = User.FindAll(ClaimTypes.Role).Select(x => x.Value).ToArray();
        var result = await _workQueue.GetAsync(requestedOwnerId, roles, request, ct);
        return Ok(result);
    }
}
