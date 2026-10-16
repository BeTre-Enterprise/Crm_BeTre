namespace BeTre.Leads.Domain.Deduplication;

public enum DuplicateConfidence
{

    None = 0,

    Low = 1,

    Medium = 2,

    High = 3,

    Exact = 4
}

public enum DuplicateAction
{

    Proceed = 0,

    Review = 1,

    Block = 2
}

public sealed record DuplicateSignal(string Name, int Weight, bool IsStrong)
{

    public const int UnknownWeight = 10;
}

public static class DuplicateSignals
{

    private const int HighThreshold = 70;
    private const int MediumThreshold = 40;

    private static readonly IReadOnlyDictionary<string, DuplicateSignal> ByName =
        new[]
        {

            new DuplicateSignal("cnpj", 100, IsStrong: true),

            new DuplicateSignal("email_company", 100, IsStrong: true),

            new DuplicateSignal("email", 60, IsStrong: false),
            new DuplicateSignal("domain", 45, IsStrong: false),

            new DuplicateSignal("phone", 40, IsStrong: false),
            new DuplicateSignal("whatsApp", 40, IsStrong: false),
            new DuplicateSignal("phone_whatsApp", 40, IsStrong: false),
            new DuplicateSignal("whatsApp_phone", 40, IsStrong: false),
            new DuplicateSignal("name_company", 40, IsStrong: false),

            new DuplicateSignal("name_tradeName", 40, IsStrong: false),
            new DuplicateSignal("tradeName_name", 40, IsStrong: false),
            new DuplicateSignal("tradeName", 35, IsStrong: false),

            new DuplicateSignal("name", 25, IsStrong: false),
        }
        .ToDictionary(signal => signal.Name, StringComparer.OrdinalIgnoreCase);

    public static DuplicateSignal For(string name) =>
        ByName.TryGetValue(name, out var signal)
            ? signal
            : new DuplicateSignal(name, DuplicateSignal.UnknownWeight, IsStrong: false);

    public static IReadOnlyCollection<string> KnownNames => [.. ByName.Keys];

    public static DuplicateConfidence Assess(IEnumerable<string> matchedSignals)
    {
        var signals = matchedSignals.Select(For).ToArray();
        if (signals.Length == 0)
            return DuplicateConfidence.None;

        if (signals.Any(signal => signal.IsStrong))
            return DuplicateConfidence.Exact;

        var total = signals.Sum(signal => signal.Weight);

        return total switch
        {
            >= HighThreshold => DuplicateConfidence.High,
            >= MediumThreshold => DuplicateConfidence.Medium,
            _ => DuplicateConfidence.Low,
        };
    }

    public static DuplicateAction RecommendedAction(DuplicateConfidence confidence) => confidence switch
    {
        DuplicateConfidence.Exact => DuplicateAction.Block,
        DuplicateConfidence.High or DuplicateConfidence.Medium => DuplicateAction.Review,
        _ => DuplicateAction.Proceed,
    };
}
