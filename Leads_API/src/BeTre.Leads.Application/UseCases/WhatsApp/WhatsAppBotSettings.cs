namespace BeTre.Leads.Application.UseCases.WhatsApp;

/// <summary>Configuracao do robo, resolvida na composition root (ADR-0010).</summary>
public sealed record WhatsAppBotSettings(
    bool Enabled,
    string PhoneNumberId,
    string VerifyToken,
    string AppSecret,
    string PrivacyNoticeUrl,
    string ConsentVersion)
{
    public static WhatsAppBotSettings Disabled { get; } =
        new(false, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
}
