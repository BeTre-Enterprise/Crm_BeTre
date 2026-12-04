using System.Net.Http.Headers;
using System.Net.Http.Json;
using BeTre.Leads.Application.Contracts;
using Microsoft.Extensions.Logging;

namespace BeTre.Leads.Infrastructure.Modules.WhatsApp;

public sealed record WhatsAppGraphSettings(string PhoneNumberId, string AccessToken, string ApiVersion);

/// <summary>Adapter da API oficial do WhatsApp (Graph API). Nenhum tipo daqui vaza para a Application.</summary>
public sealed class GraphApiWhatsAppChannel : IWhatsAppChannel
{
    private const int MaxAttempts = 2;
    private const int MaxInteractiveBodyLength = 1024;

    private readonly HttpClient _http;
    private readonly WhatsAppGraphSettings _settings;
    private readonly ILogger<GraphApiWhatsAppChannel> _logger;

    public GraphApiWhatsAppChannel(
        HttpClient http,
        WhatsAppGraphSettings settings,
        ILogger<GraphApiWhatsAppChannel> logger)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task SendTextAsync(string toPhone, string text, CancellationToken ct)
        => PostAsync(new
        {
            messaging_product = "whatsapp",
            to = toPhone,
            type = "text",
            text = new { preview_url = false, body = text }
        }, ct);

    public Task SendButtonsAsync(
        string toPhone,
        string body,
        IReadOnlyList<WhatsAppButton> buttons,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(buttons);
        if (buttons.Count is 0 or > WhatsAppButton.MaxButtons)
            throw new ArgumentException("Informe de 1 a 3 botoes.", nameof(buttons));
        if (body.Length > MaxInteractiveBodyLength)
            throw new ArgumentException("Texto acima de 1024 caracteres.", nameof(body));

        return PostAsync(new
        {
            messaging_product = "whatsapp",
            to = toPhone,
            type = "interactive",
            interactive = new
            {
                type = "button",
                body = new { text = body },
                action = new
                {
                    buttons = buttons.Select(b => new
                    {
                        type = "reply",
                        reply = new
                        {
                            id = b.Id,
                            title = b.Title.Length > WhatsAppButton.MaxTitleLength
                                ? b.Title[..WhatsAppButton.MaxTitleLength]
                                : b.Title
                        }
                    }).ToArray()
                }
            }
        }, ct);
    }

    private async Task PostAsync(object payload, CancellationToken ct)
    {
        var url = $"https://graph.facebook.com/{_settings.ApiVersion}/{_settings.PhoneNumberId}/messages";

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(payload)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.AccessToken);

            int status;
            try
            {
                using var response = await _http.SendAsync(request, ct);
                if (response.IsSuccessStatusCode)
                    return;

                status = (int)response.StatusCode;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning("WhatsApp: falha de rede (tentativa {Attempt}/{Max})", attempt, MaxAttempts);
                if (attempt == MaxAttempts)
                    throw new WhatsAppSendException("Falha de rede ao enviar para o WhatsApp.", ex);

                await Task.Delay(TimeSpan.FromMilliseconds(500), ct);
                continue;
            }
            catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
            {
                _logger.LogWarning("WhatsApp: tempo esgotado (tentativa {Attempt}/{Max})", attempt, MaxAttempts);
                if (attempt == MaxAttempts)
                    throw new WhatsAppSendException("Tempo esgotado ao enviar para o WhatsApp.", ex);

                await Task.Delay(TimeSpan.FromMilliseconds(500), ct);
                continue;
            }

            // So vale repetir erro passageiro da Meta. Token vencido (401) ou destinatario invalido (400)
            // falham igual na segunda vez.
            var retryable = status >= 500 || status == 429;
            _logger.LogWarning(
                "WhatsApp: envio recusado com status {Status} (tentativa {Attempt}/{Max})",
                status, attempt, MaxAttempts);

            if (!retryable || attempt == MaxAttempts)
                throw new WhatsAppSendException(status, $"WhatsApp respondeu {status}.");

            await Task.Delay(TimeSpan.FromMilliseconds(500), ct);
        }
    }
}

/// <summary>Usado quando o robo esta desligado: nunca envia nada.</summary>
public sealed class DisabledWhatsAppChannel : IWhatsAppChannel
{
    public Task SendTextAsync(string toPhone, string text, CancellationToken ct) => Task.CompletedTask;

    public Task SendButtonsAsync(
        string toPhone,
        string body,
        IReadOnlyList<WhatsAppButton> buttons,
        CancellationToken ct) => Task.CompletedTask;
}
