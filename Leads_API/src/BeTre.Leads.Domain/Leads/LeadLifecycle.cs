using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Leads;

public static class LeadLifecycle
{

    private static readonly IReadOnlyDictionary<LeadStatus, IReadOnlySet<LeadStatus>> Allowed =
        new Dictionary<LeadStatus, IReadOnlySet<LeadStatus>>
        {
            [LeadStatus.Created] = new HashSet<LeadStatus>
            {
                LeadStatus.Emailed,
                LeadStatus.Processed,
                LeadStatus.Discarded,
            },
            [LeadStatus.Emailed] = new HashSet<LeadStatus>
            {
                LeadStatus.Processed,
                LeadStatus.Discarded,
            },

            [LeadStatus.Processed] = new HashSet<LeadStatus>(),
            [LeadStatus.Discarded] = new HashSet<LeadStatus>(),
        };

    public static IReadOnlyCollection<LeadStatus> Terminal { get; } =
        [LeadStatus.Processed, LeadStatus.Discarded];

    public static bool Allows(LeadStatus from, LeadStatus to) =>
        Allowed.TryGetValue(from, out var targets) && targets.Contains(to);

    public static IReadOnlyCollection<LeadStatus> NextFrom(LeadStatus from) =>
        Allowed.TryGetValue(from, out var targets) ? [.. targets] : [];

    public static void EnsureAllowed(LeadStatus from, LeadStatus to)
    {
        if (Allows(from, to))
            return;

        var next = NextFrom(from);
        var options = next.Count == 0
            ? "nenhuma: este é um estado final"
            : string.Join(", ", next.OrderBy(status => status.ToString(), StringComparer.Ordinal));

        throw new DomainException(
            $"Transição de estado inválida: '{from}' não vai para '{to}'. Transições possíveis: {options}.");
    }
}
