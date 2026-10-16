using System.Net.Http.Json;
using BeTre.Leads.Application.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BeTre.Leads.Infrastructure.Captcha;

public sealed class TurnstileCaptchaValidator : ICaptchaValidator
{
    private readonly HttpClient _http;
    private readonly string _secret;
    private readonly ILogger<TurnstileCaptchaValidator> _logger;

    public TurnstileCaptchaValidator(
        HttpClient http,
        IConfiguration cfg,
        ILogger<TurnstileCaptchaValidator> logger)
    {
        _http = http;
        _logger = logger;
        _secret = cfg["CAPTCHA_SECRET"]
                  ?? throw new InvalidOperationException("CAPTCHA_SECRET não configurado.");
        if (string.IsNullOrWhiteSpace(_secret))
            throw new InvalidOperationException("CAPTCHA_SECRET não configurado.");
    }

    public async Task<(bool isValid, decimal? score, string provider)> ValidateAsync(
        string token,
        string? remoteIp,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token))
            return (false, null, "turnstile");

        var form = new Dictionary<string, string?>
        {
            ["secret"] = _secret,
            ["response"] = token,
            ["remoteip"] = remoteIp
        };

        using var content = new FormUrlEncodedContent(form!);

        var resp = await _http.PostAsync(
            "https://challenges.cloudflare.com/turnstile/v0/siteverify",
            content,
            ct);

        if (!resp.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Falha ao validar Turnstile. StatusCode: {StatusCode}",
                resp.StatusCode);

            return (false, null, "turnstile");
        }

        var payload = await resp.Content.ReadFromJsonAsync<TurnstileResponse>(cancellationToken: ct);

        if (payload?.success != true)
        {
            _logger.LogInformation(
                "Turnstile invalido. Errors={Errors}",
                payload?.errorCodes is null ? "" : string.Join(",", payload.errorCodes));
        }

        var isValid = payload?.success == true;
        var score = payload?.score is null ? null : (decimal?)payload.score;

        return (isValid, score, "turnstile");
    }

    private sealed class TurnstileResponse
    {
        public bool success { get; set; }
        public float? score { get; set; }
        public string? hostname { get; set; }
        public IEnumerable<string>? errorCodes { get; set; }
    }
}
