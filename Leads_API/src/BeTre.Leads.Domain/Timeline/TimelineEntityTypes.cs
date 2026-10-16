namespace BeTre.Leads.Domain.Timeline;

public static class TimelineEntityTypes
{
    public const string Lead = "Lead";
    public const string Company = "Company";
    public const string Contact = "Contact";
    public const string Opportunity = "Opportunity";
    public const string Estimate = "Estimate";
    public const string Proposal = "Proposal";

    public static readonly string[] Supported =
    [
        Lead,
        Company,
        Contact,
        Opportunity,
        Estimate,
        Proposal
    ];

    public static bool TryNormalize(string? value, out string normalized)
    {
        normalized = Supported.FirstOrDefault(x => string.Equals(x, value?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? "";
        return normalized.Length > 0;
    }
}
