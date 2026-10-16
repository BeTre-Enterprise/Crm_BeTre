namespace BeTre.Leads.Domain.Leads.Scoring;

public static class LeadSourceWeights
{

    public const int DefaultWeight = 8;

    private static readonly IReadOnlyDictionary<string, int> ByCode =
        new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {

            ["indicacao"] = 20,
            ["cliente"] = 20,
            ["parceiro"] = 16,

            ["site"] = 14,
            ["inbound"] = 14,
            ["evento"] = 12,
            ["networking"] = 12,
            ["conectapr"] = 12,

            ["whatsapp"] = 8,
            ["email"] = 8,
            ["linkedin"] = 8,
            ["instagram"] = 6,

            ["outbound"] = 4,

            ["outro"] = 0,
        };

    public static int For(string? sourceCode)
    {
        if (string.IsNullOrWhiteSpace(sourceCode))
            return 0;

        return ByCode.TryGetValue(sourceCode.Trim(), out var weight) ? weight : DefaultWeight;
    }

    public static IReadOnlyCollection<string> KnownCodes => [.. ByCode.Keys];
}
