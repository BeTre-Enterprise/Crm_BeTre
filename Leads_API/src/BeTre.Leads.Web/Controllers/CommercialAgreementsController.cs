using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.CommercialAgreements.Dtos;
using BeTre.Leads.Application.Modules.CommercialAgreements.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class CommercialAgreementsController : ControllerBase
{
    private readonly ICommercialAgreementService _service;

    public CommercialAgreementsController(ICommercialAgreementService service)
    {
        _service = service;
    }

    [Authorize(Policy = Capabilities.ProposalsRead)]
    [HttpGet("commercial-agreements/{id:guid}")]
    [ProducesResponseType(typeof(CommercialAgreementDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.ProposalsRead)]
    [HttpGet("opportunities/{opportunityId:guid}/commercial-agreement")]
    [ProducesResponseType(typeof(CommercialAgreementDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByOpportunity(Guid opportunityId, CancellationToken ct)
    {
        var result = await _service.GetByOpportunityAsync(opportunityId, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.ProposalsWrite)]
    [HttpPut("commercial-agreements/{id:guid}/legal-document")]
    [ProducesResponseType(typeof(CommercialAgreementDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AttachLegalDocument(
        Guid id,
        [FromBody] CommercialAgreementLegalDocumentRequest request,
        CancellationToken ct)
    {
        var result = await _service.AttachLegalDocumentAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }
}
