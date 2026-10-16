using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Lgpd.Dtos;
using BeTre.Leads.Application.Modules.Lgpd.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/lgpd")]
public sealed class LgpdController : ControllerBase
{
    private readonly ILgpdService _service;

    public LgpdController(ILgpdService service)
    {
        _service = service;
    }

    [Authorize(Policy = Capabilities.LgpdExport)]
    [HttpGet("data-subjects/export")]
    [ProducesResponseType(typeof(DataSubjectExportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Export([FromQuery] string email, CancellationToken ct)
    {
        var result = await _service.ExportByEmailAsync(email, ct);
        return Ok(result);
    }

    [Authorize(Policy = Capabilities.LgpdAnonymize)]
    [HttpPost("anonymize")]
    [ProducesResponseType(typeof(LgpdAnonymizeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Anonymize(LgpdAnonymizeRequest request, CancellationToken ct)
    {
        var result = await _service.AnonymizeAsync(request, ct);
        return Ok(result);
    }

    [Authorize(Policy = Capabilities.LgpdRead)]
    [HttpGet("retention-policies")]
    [ProducesResponseType(typeof(IReadOnlyCollection<LgpdRetentionPolicyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public IActionResult RetentionPolicies()
    {
        return Ok(_service.GetRetentionPolicies());
    }
}
