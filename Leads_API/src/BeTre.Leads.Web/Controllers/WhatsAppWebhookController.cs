using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BeTre.Leads.Application.UseCases.WhatsApp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BeTre.Leads.Web.Controllers;

/// <summary>
/// Webhook do WhatsApp (API oficial da Meta). Anonimo por desenho: quem autentica e a assinatura
/// de cada chamada. Com o robo desligado (WHATSAPP_ENABLED != true) responde 404.
/// </summary>
[ApiController]
[Route("api/v1/whatsapp/webhook")]
public sealed class WhatsAppWebhookController : ControllerBase
{
    private const int MaxBodyBytes = 256 * 1024;

    private readonly WhatsAppBotSettings _settings;
    private readonly IWhatsAppInboundHandler _handler;
    private readonly ILogger<WhatsAppWebhookController> _logger;

    public WhatsAppWebhookController(
        WhatsAppBotSettings settings,
        IWhatsAppInboundHandler handler,
        ILogger<WhatsAppWebhookController> logger)
    {
        _settings = settings;
        _handler = handler;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    [EnableRateLimiting("whatsapp-webhook")]
    public IActionResult Verify(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        [FromQuery(Name = "hub.challenge")] string? challenge)
    {
        if (!_settings.Enabled)
            return NotFound();

        if (mode == "subscribe" &&
            !string.IsNullOrEmpty(challenge) &&
            TokenMatches(verifyToken, _settings.VerifyToken))
            return Content(challenge, "text/plain");

        _logger.LogWarning("Verificacao do webhook do WhatsApp recusada");
        return StatusCode(StatusCodes.Status403Forbidden);
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("whatsapp-webhook")]
    [RequestSizeLimit(MaxBodyBytes)]
    public async Task<IActionResult> Receive(CancellationToken ct)
    {
        if (!_settings.Enabled)
            return NotFound();

        byte[] body;
        using (var ms = new MemoryStream())
        {
            await Request.Body.CopyToAsync(ms, ct);
            body = ms.ToArray();
        }

        var signature = Request.Headers["X-Hub-Signature-256"].ToString();
        if (!WhatsAppSignatureValidator.IsValid(body, signature, _settings.AppSecret))
        {
            _logger.LogWarning("Webhook do WhatsApp com assinatura invalida");
            return Unauthorized();
        }

        IReadOnlyList<WhatsAppInboundMessage> messages;
        try
        {
            messages = WhatsAppWebhookParser.Parse(body);
        }
        catch (JsonException)
        {
            return BadRequest();
        }

        var result = await _handler.HandleAsync(messages, ct);

        // 500 faz a Meta reenviar; a idempotencia por id de mensagem evita duplicar o que ja foi feito.
        return result.Failed > 0 ? StatusCode(StatusCodes.Status500InternalServerError) : Ok();
    }

    private static bool TokenMatches(string? received, string expected)
    {
        if (string.IsNullOrEmpty(received) || string.IsNullOrEmpty(expected))
            return false;

        var a = SHA256.HashData(Encoding.UTF8.GetBytes(received));
        var b = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        return CryptographicOperations.FixedTimeEquals(a, b);
    }
}
