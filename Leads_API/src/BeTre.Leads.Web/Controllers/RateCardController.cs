using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.RateCard.Dtos;
using BeTre.Leads.Application.Modules.RateCard.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/rate-card")]
public sealed class RateCardController : ControllerBase
{
    private readonly IRateCardService _service;

    public RateCardController(IRateCardService service)
    {
        _service = service;
    }

    [Authorize(Policy = Capabilities.CatalogRead)]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<RateCardRateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Search([FromQuery] RateCardListRequest request, CancellationToken ct)
    {
        var result = await _service.SearchAsync(request, ct);
        return Ok(result);
    }

    [Authorize(Policy = Capabilities.CatalogRead)]
    [HttpGet("current")]
    [ProducesResponseType(typeof(RateCardRateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrent([FromQuery] Guid laborRoleId, [FromQuery] DateTime? referenceDate, [FromQuery] string? currency, CancellationToken ct)
    {
        var result = await _service.GetCurrentAsync(laborRoleId, referenceDate, currency, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CatalogRead)]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RateCardRateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CatalogWrite)]
    [HttpPost]
    [ProducesResponseType(typeof(RateCardRateDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] RateCardUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);
        return Created($"/api/v1/rate-card/{result.Id}", result);
    }

    [Authorize(Policy = Capabilities.CatalogWrite)]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(RateCardRateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] RateCardUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CatalogWrite)]
    [HttpPost("{id:guid}/close")]
    [ProducesResponseType(typeof(RateCardRateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Close(Guid id, [FromBody] RateCardCloseRequest request, CancellationToken ct)
    {
        var result = await _service.CloseAsync(id, request ?? new RateCardCloseRequest(null, null), ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CatalogDelete)]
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
}
