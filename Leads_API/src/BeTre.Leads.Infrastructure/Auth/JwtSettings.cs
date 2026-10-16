namespace BeTre.Leads.Infrastructure.Auth;

public sealed class JwtSettings
{
    public string Secret { get; set; } = default!;
    public string? Issuer { get; set; }
    public string? Audience { get; set; }
    public int ExpiresMinutes { get; set; } = 15;
    public int RefreshExpiresDays { get; set; } = 7;
}
