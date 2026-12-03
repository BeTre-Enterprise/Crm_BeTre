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

    public async Task SendTextAsync(string toPhone, string text, CancellationToken ct)
    {
        var url = $"https://graph.facebook.com/{_settings.ApiVersion}/{_settings.PhoneNumberId}/messages";
        var payload = new
        {
            messaging_product = "whatsapp",
            to = toPhone,
            type = "text",
            text = new { preview_url = false, body = text }
        };

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(payload)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.AccessToken);

            try
            {
                using var response = await _http.SendAsync(request, ct);
                if (response.IsSuccessStatusCode)
                    return;

                var status = (int)response.StatusCode;
                var retryable = status >= 500 || status == 429;
                _logger.LogWarning(
                    "WhatsApp: envio recusado com status {Status} (tentativa {Attempt}/{Max})",
                    status, attempt, MaxAttempts);

                if (!retryable || attempt == MaxAttempts)
                    throw new HttpRequestException($"WhatsApp respondeu {status}.");
            }
            catch (HttpRequestException) when (attempt < MaxAttempts)
            {
                _logger.LogWarning("WhatsApp: falha de rede (tentativa {Attempt}/{Max})", attempt, MaxAttempts);
            }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested && attempt < MaxAttempts)
            {
                _logger.LogWarning("WhatsApp: tempo esgotado (tentativa {Attempt}/{Max})", attempt, MaxAttempts);
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), ct);
        }
    }
}

/// <summary>Usado quando o robo esta desligado: nunca envia nada.</summary>
public sealed class DisabledWhatsAppChannel : IWhatsAppChannel
{
    public Task SendTextAsync(string toPhone, string text, CancellationToken ct) => Task.CompletedTask;
}
