namespace BeTre.Leads.Domain.Proposals;

public static class ProposalExpiry
{

    public static bool IsExpired(ProposalStatus status, DateTime? validUntil, DateTime now) =>
        status == ProposalStatus.Sent && validUntil is { } limit && limit < now;

    public static ProposalStatus Resolve(ProposalStatus status, DateTime? validUntil, DateTime now) =>
        IsExpired(status, validUntil, now) ? ProposalStatus.Expired : status;
}
