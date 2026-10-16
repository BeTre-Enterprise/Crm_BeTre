using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Analytics.Dtos;
using BeTre.Leads.Application.Modules.Analytics.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/analytics")]
public sealed class AnalyticsController : ControllerBase
{
    private readonly ICommercialAnalyticsService _service;

    public AnalyticsController(ICommercialAnalyticsService service)
    {
        _service = service;
    }

    [Authorize(Policy = Capabilities.CrmRead)]
    [HttpGet("pipeline")]
    [ProducesResponseType(typeof(PipelineAnalyticsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Pipeline([FromQuery] AnalyticsQueryRequest request, CancellationToken ct)
    {
        if (InvalidRange(request) is { } error) return error;
        return Ok(await _service.GetPipelineAsync(request, ct));
    }

    [Authorize(Policy = Capabilities.CrmRead)]
    [HttpGet("conversion")]
    [ProducesResponseType(typeof(ConversionAnalyticsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Conversion([FromQuery] AnalyticsQueryRequest request, CancellationToken ct)
    {
        if (InvalidRange(request) is { } error) return error;
        return Ok(await _service.GetConversionAsync(request, ct));
    }

    private IActionResult? InvalidRange(AnalyticsQueryRequest request) =>
        request.From is not null && request.To is not null && request.From > request.To
            ? BadRequest(new ApiError(
                StatusCodes.Status400BadRequest,
                "from must be less than or equal to to.",
                "invalid_date_range"))
            : null;
}
