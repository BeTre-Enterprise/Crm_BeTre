using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Estimates.Dtos;
using BeTre.Leads.Application.Modules.Estimates.Interfaces;
using Microsoft.AspNetCore.Authorization;
using BeTre.Leads.Web.Security;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class EstimatesController : ControllerBase
{
    private readonly IEstimateService _service;
    private readonly IResourceOwnershipReader _ownership;

    public EstimatesController(IEstimateService service, IResourceOwnershipReader ownership)
    {
        _service = service;
        _ownership = ownership;
    }

    [Authorize(Policy = Capabilities.EstimatesRead)]
    [HttpGet("estimates")]
    [ProducesResponseType(typeof(PagedResult<EstimateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Search([FromQuery] EstimateListRequest request, CancellationToken ct)
    {
        var result = await _service.SearchAsync(request, ct);
        return Ok(result);
    }

    [Authorize(Policy = Capabilities.EstimatesRead)]
    [HttpGet("estimates/{id:guid}")]
    [ProducesResponseType(typeof(EstimateDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.EstimatesWrite)]
    [HttpPost("opportunities/{opportunityId:guid}/estimates")]
    [ProducesResponseType(typeof(EstimateDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(Guid opportunityId, [FromBody] EstimateUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(opportunityId, request, ct);
        return Created($"/api/v1/estimates/{result.Id}", result);
    }

    [Authorize(Policy = Capabilities.EstimatesWrite)]
    [HttpPut("estimates/{id:guid}")]
    [ProducesResponseType(typeof(EstimateDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] EstimateUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.EstimatesApprove)]
    [HttpPost("estimates/{id:guid}/approve")]
    [ProducesResponseType(typeof(EstimateDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Approve(Guid id, [FromBody] EstimateApproveRequest? request, CancellationToken ct)
    {
        var result = await _service.ApproveAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.EstimatesWrite)]
    [HttpPut("estimates/{id:guid}/lines/order")]
    [ProducesResponseType(typeof(EstimateDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReorderLines(Guid id, [FromBody] EstimateReorderLinesRequest request, CancellationToken ct)
    {
        var result = await _service.ReorderLinesAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.EstimatesWrite)]
    [HttpPost("estimates/{id:guid}/clone")]
    [ProducesResponseType(typeof(EstimateDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Clone(Guid id, CancellationToken ct)
    {
        var result = await _service.CloneAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.EstimatesDelete)]
    [HttpDelete("estimates/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var denied = OwnershipGuard.Check(
            this,
            Capabilities.EstimatesDelete,
            await _ownership.GetEstimateOwnershipAsync(id, ct),
            "estimativas");

        if (denied is not null)
            return denied;

        return await _service.DeleteAsync(id, ct) ? NoContent() : NotFound();
    }
}
