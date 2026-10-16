namespace BeTre.Leads.Application.Contracts;

public interface ICaptchaValidator
{

    Task<(bool isValid, decimal? score, string provider)> ValidateAsync(
        string token,
        string? remoteIp,
        CancellationToken ct);
}
