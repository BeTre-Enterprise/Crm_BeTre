namespace BeTre.Leads.Domain.Proposals;

public sealed record ProposalHardDeleteFacts(
    ProposalStatus Status,
    DateTime? SentAt,
    bool OriginatedRevision,
    int ArchivedDocumentCount);

public static class ProposalHardDeletePolicy
{
    public static IReadOnlyList<string> Blockers(ProposalHardDeleteFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var blockers = new List<string>();

        if (facts.Status != ProposalStatus.Draft)
        {
            blockers.Add(
                $"a proposta esta {Describe(facts.Status)}, e so rascunho sai da tabela");
        }

        if (facts.SentAt is { } sentAt)
        {
            blockers.Add(
                $"ela foi enviada ao cliente em {sentAt:dd/MM/yyyy} — o documento saiu da empresa");
        }

        if (facts.OriginatedRevision)
            blockers.Add("uma versao posterior nasceu dela, e ficaria sem origem");

        if (facts.ArchivedDocumentCount > 0)
        {
            blockers.Add(
                $"ha {facts.ArchivedDocumentCount} documento(s) arquivado(s) apontando para ela");
        }

        return blockers;
    }

    public static bool IsSafe(ProposalHardDeleteFacts facts) => Blockers(facts).Count == 0;

    private static string Describe(ProposalStatus status) => status switch
    {
        ProposalStatus.Draft => "em rascunho",
        ProposalStatus.Sent => "enviada",
        ProposalStatus.Accepted => "aceita",
        ProposalStatus.Rejected => "recusada",
        ProposalStatus.Expired => "vencida",
        ProposalStatus.Cancelled => "cancelada",
        _ => status.ToString()
    };
}
