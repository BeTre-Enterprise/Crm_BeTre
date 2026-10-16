using BeTre.Leads.Application.Contracts;
using Microsoft.Extensions.Logging;

namespace BeTre.Leads.Infrastructure.Captcha;

public sealed class DevBypassCaptchaValidator : ICaptchaValidator
{
    private readonly ILogger<DevBypassCaptchaValidator> _logger;

    public DevBypassCaptchaValidator(ILogger<DevBypassCaptchaValidator> logger)
    {
        _logger = logger;
    }

    public Task<(bool isValid, decimal? score, string provider)> ValidateAsync(
        string token,
        string? remoteIp,
        CancellationToken ct)
    {
        _logger.LogWarning(
            "CAPTCHA BYPASS ATIVO (Dev). IP: {Ip}",
            remoteIp);

        return Task.FromResult<(bool isValid, decimal? score, string provider)>(
            (true, 1.0m, "dev-bypass"));
    }
}
