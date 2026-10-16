using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Communication.Dtos;
using BeTre.Leads.Application.Modules.Communication.Interfaces;
using BeTre.Leads.Domain.Communication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/contacts/{contactId:guid}/communication-preferences")]
public sealed class CommunicationPreferencesController : ControllerBase
{
    private readonly ICommunicationPreferenceService _service;

    public CommunicationPreferencesController(ICommunicationPreferenceService service)
    {
        _service = service;
    }

    [Authorize(Policy = Capabilities.ContactsRead)]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<CommunicationPreferenceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(Guid contactId, CancellationToken ct) =>
        Ok(await _service.ListAsync(contactId, ct));

    [Authorize(Policy = Capabilities.ContactsRead)]
    [HttpGet("history")]
    [ProducesResponseType(typeof(IReadOnlyCollection<CommunicationPreferenceChangeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> History(Guid contactId, CancellationToken ct) =>
        Ok(await _service.HistoryAsync(contactId, ct));

    [Authorize(Policy = Capabilities.ContactsWrite)]
    [HttpPut]
    [ProducesResponseType(typeof(CommunicationPreferenceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Record(
        Guid contactId,
        [FromBody] RecordPreferenceRequest request,
        CancellationToken ct)
    {
        var result = await _service.RecordAsync(contactId, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.ContactsRead)]
    [HttpGet("can-send")]
    [ProducesResponseType(typeof(CommunicationDecisionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CanSend(
        Guid contactId,
        [FromQuery] CommunicationChannel channel,
        [FromQuery] CommunicationPurpose purpose,
        CancellationToken ct)
    {
        var decision = await _service.CanSendAsync(contactId, channel, purpose, ct);
        return decision is null ? NotFound() : Ok(decision);
    }
}
