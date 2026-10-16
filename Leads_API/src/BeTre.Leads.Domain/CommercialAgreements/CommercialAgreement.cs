using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.CommercialAgreements;

public sealed class CommercialAgreement
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid ProposalId { get; private set; }

    public Guid ProposalIdentityId { get; private set; }
    public int VersionNumber { get; private set; }

    public Guid OpportunityId { get; private set; }
    public Guid CompanyId { get; private set; }

    public string CompanyName { get; private set; } = default!;

    public Guid? OwnerUserId { get; private set; }
    public string? OwnerName { get; private set; }

    public string Currency { get; private set; } = "BRL";
    public decimal TotalCost { get; private set; }
    public decimal MarkupPercent { get; private set; }
    public decimal GrossPrice { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public string? DiscountDescription { get; private set; }
    public decimal AdjustmentAmount { get; private set; }
    public string? AdjustmentDescription { get; private set; }
    public decimal FinalPrice { get; private set; }

    public DateTime? ValidUntil { get; private set; }

    public string? Notes { get; private set; }

    public DateTime AcceptedAt { get; private set; }
    public CommercialAgreementAcceptanceMethod AcceptanceMethod { get; private set; }

    public string? AcceptanceContext { get; private set; }

    public Guid? LegalDocumentAttachmentId { get; private set; }
    public DateTime? LegalDocumentAttachedAt { get; private set; }

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public ICollection<CommercialAgreementItem> Items { get; private set; } = new List<CommercialAgreementItem>();
    public ICollection<CommercialAgreementParty> Parties { get; private set; } = new List<CommercialAgreementParty>();

    private CommercialAgreement() { }

    public static CommercialAgreement FromAcceptedProposal(
        Proposal proposal,
        Guid proposalIdentityId,
        Guid companyId,
        string companyName,
        Guid? ownerUserId,
        string? ownerName,
        CommercialAgreementAcceptanceMethod method,
        string? acceptanceContext,
        IEnumerable<CommercialAgreementParty> parties)
    {
        ArgumentNullException.ThrowIfNull(proposal);

        if (proposal.Status != ProposalStatus.Accepted)
        {
            throw new DomainException(
                "So uma proposta aceita origina acordo comercial. O acordo e o registro do que "
                + "foi fechado, e nao a intencao de fechar.");
        }

        if (proposal.AcceptedAt is not { } acceptedAt)
            throw new DomainException("Proposta aceita sem data de aceite.");

        var agreement = new CommercialAgreement
        {
            ProposalId = proposal.Id,
            ProposalIdentityId = proposalIdentityId,
            VersionNumber = proposal.Version,
            OpportunityId = proposal.OpportunityId,
            CompanyId = companyId,
            CompanyName = string.IsNullOrWhiteSpace(companyName) ? "(sem nome)" : companyName.Trim(),
            OwnerUserId = ownerUserId,
            OwnerName = string.IsNullOrWhiteSpace(ownerName) ? null : ownerName.Trim(),
            Currency = proposal.Currency,
            TotalCost = proposal.TotalCost,
            MarkupPercent = proposal.MarkupPercent,
            GrossPrice = proposal.GrossPrice,
            DiscountAmount = proposal.DiscountAmount,
            DiscountDescription = proposal.DiscountDescription,
            AdjustmentAmount = proposal.AdjustmentAmount,
            AdjustmentDescription = proposal.AdjustmentDescription,
            FinalPrice = proposal.FinalPrice,
            ValidUntil = proposal.ValidUntil,
            Notes = proposal.Notes,
            AcceptedAt = acceptedAt,
            AcceptanceMethod = method,
            AcceptanceContext = string.IsNullOrWhiteSpace(acceptanceContext)
                ? null
                : acceptanceContext.Trim()
        };

        var order = 0;
        foreach (var item in proposal.Items.OrderBy(x => x.SortOrder).ThenBy(x => x.Id))
            agreement.Items.Add(CommercialAgreementItem.CopyOf(item, order++));

        foreach (var party in parties ?? [])
            agreement.Parties.Add(party);

        return agreement;
    }

    public void AttachLegalDocument(Guid attachmentId, DateTime now)
    {
        if (attachmentId == Guid.Empty)
            throw new DomainException("AttachmentId e obrigatorio.");

        if (LegalDocumentAttachmentId == attachmentId)
            return;

        if (LegalDocumentAttachmentId is { } existing && existing != attachmentId)
        {
            throw new DomainException(
                "Este acordo ja tem um contrato anexado. Substitui-lo apagaria o documento que "
                + "registrou o fechamento; se as condicoes mudaram, abra a versao seguinte da "
                + "proposta.");
        }

        LegalDocumentAttachmentId = attachmentId;
        LegalDocumentAttachedAt = now;
    }

    public decimal RecurringTotalPerCycle =>
        Items.Where(x => x.Nature == ProposalItemNature.Recurring).Sum(x => x.Total);

    public decimal OneTimeTotal =>
        Items.Where(x => x.Nature == ProposalItemNature.OneTime).Sum(x => x.Total);
}
