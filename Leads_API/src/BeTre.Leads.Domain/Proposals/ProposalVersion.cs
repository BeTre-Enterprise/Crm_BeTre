namespace BeTre.Leads.Domain.Proposals;

public sealed class ProposalVersion
{

    public Guid Id { get; private set; }

    public Guid ProposalId { get; private set; }

    public Guid OpportunityId { get; private set; }
    public int VersionNumber { get; private set; }
    public ProposalStatus Status { get; private set; }

    public DateTime? ValidUntil { get; private set; }
    public DateTime? SentAt { get; private set; }
    public DateTime? AcceptedAt { get; private set; }
    public DateTime? RejectedAt { get; private set; }
    public string? RejectedReason { get; private set; }
    public DateTime? ReturnedToDraftAt { get; private set; }
    public string? ReturnToDraftReason { get; private set; }

    public Guid? DerivedFromProposalId { get; private set; }
    public string? RevisionReason { get; private set; }

    public string? Notes { get; private set; }
    public string Currency { get; private set; } = default!;
    public decimal TotalCost { get; private set; }
    public decimal MarkupPercent { get; private set; }
    public decimal GrossPrice { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public string? DiscountDescription { get; private set; }
    public decimal AdjustmentAmount { get; private set; }
    public string? AdjustmentDescription { get; private set; }
    public decimal FinalPrice { get; private set; }

    public bool ShowItemUnitPrices { get; private set; }
    public bool ShowItemTotals { get; private set; }
    public bool ShowMarkup { get; private set; }
    public bool ShowInternalCosts { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public string? DeleteReason { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public string? CancelReason { get; private set; }

    private ProposalVersion() { }

    public static ProposalVersion ProjectFrom(Proposal proposal, Guid proposalIdentityId)
    {
        ArgumentNullException.ThrowIfNull(proposal);

        return new ProposalVersion
        {
            Id = proposal.Id,
            ProposalId = proposalIdentityId,
            OpportunityId = proposal.OpportunityId,
            VersionNumber = proposal.Version,
            Status = proposal.Status,
            ValidUntil = proposal.ValidUntil,
            SentAt = proposal.SentAt,
            AcceptedAt = proposal.AcceptedAt,
            RejectedAt = proposal.RejectedAt,
            RejectedReason = proposal.RejectedReason,
            ReturnedToDraftAt = proposal.ReturnedToDraftAt,
            ReturnToDraftReason = proposal.ReturnToDraftReason,
            DerivedFromProposalId = proposal.DerivedFromProposalId,
            RevisionReason = proposal.RevisionReason,
            Notes = proposal.Notes,
            Currency = proposal.Currency,
            TotalCost = proposal.TotalCost,
            MarkupPercent = proposal.MarkupPercent,
            GrossPrice = proposal.GrossPrice,
            DiscountAmount = proposal.DiscountAmount,
            DiscountDescription = proposal.DiscountDescription,
            AdjustmentAmount = proposal.AdjustmentAmount,
            AdjustmentDescription = proposal.AdjustmentDescription,
            FinalPrice = proposal.FinalPrice,
            ShowItemUnitPrices = proposal.ShowItemUnitPrices,
            ShowItemTotals = proposal.ShowItemTotals,
            ShowMarkup = proposal.ShowMarkup,
            ShowInternalCosts = proposal.ShowInternalCosts,
            CreatedAt = proposal.CreatedAt,
            UpdatedAt = proposal.UpdatedAt,
            IsDeleted = proposal.IsDeleted,
            DeletedAt = proposal.DeletedAt,
            DeleteReason = proposal.DeleteReason,
            CancelledAt = proposal.CancelledAt,
            CancelReason = proposal.CancelReason,
        };
    }

    public void RefreshFrom(Proposal proposal)
    {
        ArgumentNullException.ThrowIfNull(proposal);

        var projected = ProjectFrom(proposal, ProposalId);

        Status = projected.Status;
        ValidUntil = projected.ValidUntil;
        SentAt = projected.SentAt;
        AcceptedAt = projected.AcceptedAt;
        RejectedAt = projected.RejectedAt;
        RejectedReason = projected.RejectedReason;
        ReturnedToDraftAt = projected.ReturnedToDraftAt;
        ReturnToDraftReason = projected.ReturnToDraftReason;
        DerivedFromProposalId = projected.DerivedFromProposalId;
        RevisionReason = projected.RevisionReason;
        Notes = projected.Notes;
        Currency = projected.Currency;
        TotalCost = projected.TotalCost;
        MarkupPercent = projected.MarkupPercent;
        GrossPrice = projected.GrossPrice;
        DiscountAmount = projected.DiscountAmount;
        DiscountDescription = projected.DiscountDescription;
        AdjustmentAmount = projected.AdjustmentAmount;
        AdjustmentDescription = projected.AdjustmentDescription;
        FinalPrice = projected.FinalPrice;
        ShowItemUnitPrices = projected.ShowItemUnitPrices;
        ShowItemTotals = projected.ShowItemTotals;
        ShowMarkup = projected.ShowMarkup;
        ShowInternalCosts = projected.ShowInternalCosts;
        UpdatedAt = projected.UpdatedAt;
        IsDeleted = projected.IsDeleted;
        DeletedAt = projected.DeletedAt;
        DeleteReason = projected.DeleteReason;
        CancelledAt = projected.CancelledAt;
        CancelReason = projected.CancelReason;
    }
}
