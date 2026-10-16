namespace BeTre.Leads.Domain.Timeline;

public static class TimelineChannels
{
    public const string WhatsApp = "WhatsApp";
    public const string Email = "Email";
    public const string Phone = "Phone";
    public const string Meeting = "Meeting";
    public const string InPerson = "InPerson";

    public const string PublicLink = "PublicLink";

    public const string Other = "Other";

    public static readonly string[] Supported = [WhatsApp, Email, Phone, Meeting, InPerson, PublicLink, Other];

    public static string? Normalize(string? value)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrEmpty(normalized))
            return null;

        var exact = Supported.FirstOrDefault(x => string.Equals(x, normalized, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
            return exact;

        return normalized.ToLowerInvariant() switch
        {
            "e-mail" => Email,
            "ligacao" or "ligação" => Phone,
            "reuniao" or "reunião" => Meeting,
            "presencial" or "in_person" => InPerson,
            "outro" => Other,
            _ => ""
        };
    }
}
