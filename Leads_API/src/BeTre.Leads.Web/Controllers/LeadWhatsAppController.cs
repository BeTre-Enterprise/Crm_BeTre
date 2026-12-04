using System.Security.Claims;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.UseCases.WhatsApp;
using BeTre.Leads.Web.Common;
using BeTre.Leads.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

public sealed record LeadWhatsAppSendRequest(string? Text);

/// <summary>Conversa do WhatsApp do lead: historico e resposta da equipe pelo numero da BeTre.</summary>
[ApiController]
[Route("api/v1/admin/leads/{id:guid}/whatsapp")]
public sealed class LeadWhatsAppController : ControllerBase
{
    private readonly IWhatsAppReplyService _service;

    public LeadWhatsAppController(IWhatsAppReplyService service)
    {
        _service = service;
    }

    [Authorize(Policy = Capabilities.LeadsRead)]
    [HttpGet]
    [ProducesResponseType(typeof(WhatsAppLeadStatus), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => Ok(await _service.GetStatusAsync(id, ct));

    [Authorize(Policy = Capabilities.LeadsWrite)]
    [HttpPost("messages")]
    [ProducesResponseType(typeof(WhatsAppMessageView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Send(Guid id, [FromBody] LeadWhatsAppSendRequest request, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Forbid();

        var result = await _service.SendAsync(id, request?.Text, userId, ct);
        if (result.Error == WhatsAppReplyError.None)
            return Ok(result.Message);

        var (status, code) = result.Error switch
        {
            WhatsAppReplyError.InvalidText => (StatusCodes.Status400BadRequest, "whatsapp_invalid_text"),
            WhatsAppReplyError.NotFound => (StatusCodes.Status404NotFound, "whatsapp_not_found"),
            WhatsAppReplyError.BotDisabled => (StatusCodes.Status409Conflict, "whatsapp_disabled"),
            WhatsAppReplyError.OptedOut => (StatusCodes.Status409Conflict, "whatsapp_opted_out"),
            WhatsAppReplyError.WindowClosed => (StatusCodes.Status409Conflict, "whatsapp_window_closed"),
            _ => (StatusCodes.Status502BadGateway, "whatsapp_send_failed")
        };

        return StatusCode(status, new ApiError(
            status: status,
            message: result.Detail ?? "Não foi possível enviar.",
            code: code,
            requestId: HttpContext.GetRequestId(),
            traceId: HttpContext.TraceIdentifier));
    }
}
