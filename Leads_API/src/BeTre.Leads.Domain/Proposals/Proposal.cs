using BeTre.Leads.Domain.Shared.Exceptions;
using BeTre.Leads.Domain.Pricing;

namespace BeTre.Leads.Domain.Proposals;

public sealed class Proposal
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid OpportunityId { get; private set; }
    public int Version { get; private set; }
    public ProposalStatus Status { get; private set; } = ProposalStatus.Draft;
    public DateTime? ValidUntil { get; private set; }
    public DateTime? SentAt { get; private set; }
    public DateTime? AcceptedAt { get; private set; }
    public DateTime? RejectedAt { get; private set; }
    public string? RejectedReason { get; private set; }
    public string? Notes { get; private set; }
    public decimal TotalCost { get; private set; }
    public string Currency { get; private set; } = PricingCalculator.DefaultCurrency;
    public decimal MarkupPercent { get; private set; }
    public decimal GrossPrice { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public string? DiscountDescription { get; private set; }
    public decimal AdjustmentAmount { get; private set; }
    public string? AdjustmentDescription { get; private set; }
    public bool ShowItemUnitPrices { get; private set; } = true;
    public bool ShowItemTotals { get; private set; } = true;
    public bool ShowMarkup { get; private set; }
    public bool ShowInternalCosts { get; private set; }

    public DateTime? ReturnedToDraftAt { get; private set; }

    public string? ReturnToDraftReason { get; private set; }

    public Guid? DerivedFromProposalId { get; private set; }

    public string? RevisionReason { get; private set; }
    public decimal FinalPrice { get; private set; }
    public decimal Total { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    public string? DeleteReason { get; private set; }

    public DateTime? CancelledAt { get; private set; }

    public string? CancelReason { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    public ICollection<ProposalItem> Items { get; private set; } = new List<ProposalItem>();
    public ICollection<ProposalSection> Sections { get; private set; } = new List<ProposalSection>();

    private Proposal() { }

    public static Proposal Create(
        Guid opportunityId,
        int version,
        DateTime? validUntil,
        string? notes,
        string? currency,
        decimal? markupPercent,
        decimal? discountAmount,
        string? discountDescription,
        decimal? adjustmentAmount,
        string? adjustmentDescription,
        bool showItemUnitPrices,
        bool showItemTotals,
        bool showMarkup,
        bool showInternalCosts,
        IEnumerable<ProposalItem> items,
        IEnumerable<ProposalSection>? sections = null)
    {
        if (opportunityId == Guid.Empty)
            throw new DomainException("OpportunityId e obrigatorio.");

        if (version <= 0)
            throw new DomainException("Version deve ser maior que zero.");

        var proposal = new Proposal
        {
            Id = Guid.NewGuid(),
            OpportunityId = opportunityId,
            Version = version,
            Status = ProposalStatus.Draft,
            CreatedAt = DateTime.UtcNow
        };

        proposal.ReplaceDraftContent(validUntil, notes, currency, markupPercent, discountAmount,
            discountDescription, adjustmentAmount, adjustmentDescription, showItemUnitPrices,
            showItemTotals, showMarkup, showInternalCosts, items, sections);
        proposal.UpdatedAt = null;
        return proposal;
    }

    public void UpdateDraft(
        DateTime? validUntil,
        string? notes,
        string? currency,
        decimal? markupPercent,
        decimal? discountAmount,
        string? discountDescription,
        decimal? adjustmentAmount,
        string? adjustmentDescription,
        bool showItemUnitPrices,
        bool showItemTotals,
        bool showMarkup,
        bool showInternalCosts,
        IEnumerable<ProposalItem> items,
        IEnumerable<ProposalSection>? sections = null)
    {
        EnsureDraft();
        ReplaceDraftContent(validUntil, notes, currency, markupPercent, discountAmount,
            discountDescription, adjustmentAmount, adjustmentDescription, showItemUnitPrices,
            showItemTotals, showMarkup, showInternalCosts, items, sections);
        Touch();
    }

    public void Send()
    {
        EnsureDraft();
        Status = ProposalStatus.Sent;
        SentAt = DateTime.UtcNow;
        Touch();
    }

    public bool IsExpired(DateTime now) => ProposalExpiry.IsExpired(Status, ValidUntil, now);

    public ProposalStatus EffectiveStatus(DateTime now) =>
        ProposalExpiry.Resolve(Status, ValidUntil, now);

    public void Accept(DateTime now)
    {
        EnsureSent();
        EnsureNotExpired(now, "aceita");

        Status = ProposalStatus.Accepted;
        AcceptedAt = now;
        Touch();
    }

    public void Reject(string reason, DateTime now)
    {
        EnsureSent();
        EnsureNotExpired(now, "recusada");

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("RejectedReason e obrigatorio.");

        Status = ProposalStatus.Rejected;
        RejectedAt = now;
        RejectedReason = reason.Trim();
        Touch();
    }

    private void EnsureNotExpired(DateTime now, string action)
    {
        if (!IsExpired(now))
            return;

        throw new DomainException(
            $"A validade desta proposta venceu em {ValidUntil!.Value:dd/MM/yyyy} e por isso ela "
            + $"nao pode ser {action}. Abra a versao seguinte com validade nova.");
    }

    public static Proposal CreateRevision(Proposal source, int versionNumber, string reason)
    {
        if (source is null)
            throw new ArgumentNullException(nameof(source));

        if (source.Status is not (ProposalStatus.Sent or ProposalStatus.Rejected
            or ProposalStatus.Expired or ProposalStatus.Cancelled))
        {
            throw new DomainException(
                "So uma proposta ja apresentada ao cliente — enviada, recusada, expirada ou "
                + "cancelada — origina uma versao nova. O rascunho continua editavel.");
        }

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Informe o motivo da nova versao.");

        var revision = Create(
            source.OpportunityId,
            versionNumber,
            source.ValidUntil,
            source.Notes,
            source.Currency,
            source.MarkupPercent,
            source.DiscountAmount,
            source.DiscountDescription,
            source.AdjustmentAmount,
            source.AdjustmentDescription,
            source.ShowItemUnitPrices,
            source.ShowItemTotals,
            source.ShowMarkup,
            source.ShowInternalCosts,

            source.Items.OrderBy(item => item.SortOrder).Select(CopyOf),
            source.Sections.OrderBy(section => section.SortOrder)
                .Select(section => ProposalSection.Create(
                    section.Title, section.Content, section.SortOrder, section.IsActive, section.Type)));

        revision.DerivedFromProposalId = source.Id;
        revision.RevisionReason = reason.Trim();
        return revision;
    }

    public void Cancel(string reason, DateTime now)
    {
        if (Status is ProposalStatus.Accepted or ProposalStatus.Rejected)
        {
            throw new DomainException(
                $"Esta proposta ja foi {(Status == ProposalStatus.Accepted ? "aceita" : "recusada")} "
                + "pelo cliente, e cancelar apagaria o registro da resposta dele. Para encerrar o "
                + "negocio, use a propria oportunidade.");
        }

        if (Status == ProposalStatus.Cancelled)
            throw new DomainException("Esta proposta ja esta cancelada.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Informe o motivo do cancelamento.");

        Status = ProposalStatus.Cancelled;
        CancelledAt = now;
        CancelReason = reason.Trim();
        Touch();
    }

    public void SoftDelete(string reason)
    {
        if (IsDeleted)
            return;

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Informe o motivo da remocao.");

        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        DeleteReason = reason.Trim();
        Touch();
    }

    public void Restore()
    {
        if (!IsDeleted)
            return;

        IsDeleted = false;
        DeletedAt = null;
        DeleteReason = null;
        Touch();
    }

    private static ProposalItem CopyOf(ProposalItem item) => item.Nature switch
    {
        ProposalItemNature.Recurring => ProposalItem.CreateRecurring(
            item.ServiceCatalogItemId, item.Title, item.Description, item.Quantity, item.UnitPrice,
            item.RecurrenceFrequency!.Value, item.RecurrenceInterval ?? 1,
            item.RecurrenceStartAt, item.RecurrenceEndAt, item.RecurrenceCycleCount,
            item.ServiceCatalogCode, item.ServiceCatalogName),

        ProposalItemNature.NonFinancial => ProposalItem.CreateNonFinancial(
            item.Title, item.Description, item.Consideration ?? NonFinancialConsideration.Other,
            item.ServiceCatalogItemId, item.ServiceCatalogCode, item.ServiceCatalogName),

        _ => ProposalItem.Create(
            item.ServiceCatalogItemId, item.Title, item.Description, item.Quantity, item.UnitPrice,
            item.ServiceCatalogCode, item.ServiceCatalogName),
    };

    private void ReplaceDraftContent(
        DateTime? validUntil,
        string? notes,
        string? currency,
        decimal? markupPercent,
        decimal? discountAmount,
        string? discountDescription,
        decimal? adjustmentAmount,
        string? adjustmentDescription,
        bool showItemUnitPrices,
        bool showItemTotals,
        bool showMarkup,
        bool showInternalCosts,
        IEnumerable<ProposalItem> items,
        IEnumerable<ProposalSection>? sections)
    {

        Items = items?.ToList() ?? new List<ProposalItem>();
        for (var position = 0; position < Items.Count; position++)
            Items.ElementAt(position).MoveTo(position);
        Sections = sections?.OrderBy(section => section.SortOrder).ToList() ?? new List<ProposalSection>();
        ValidUntil = validUntil;
        Notes = TrimToNull(notes);
        DiscountDescription = TrimToNull(discountDescription);
        AdjustmentDescription = TrimToNull(adjustmentDescription);
        ShowItemUnitPrices = showItemUnitPrices;
        ShowItemTotals = showItemTotals;
        ShowMarkup = showMarkup;
        ShowInternalCosts = showInternalCosts;
        Currency = PricingCalculator.NormalizeCurrency(currency);
        RecalculateTotal(markupPercent, discountAmount, adjustmentAmount);
    }

    private void RecalculateTotal(decimal? markupPercent, decimal? discountAmount, decimal? adjustmentAmount)
    {
        TotalCost = Items.Where(x => x.IsFinancial).Sum(x => x.Total);
        var totals = PricingCalculator.Calculate(TotalCost, markupPercent, discountAmount, adjustmentAmount);
        MarkupPercent = totals.MarkupPercent;
        GrossPrice = totals.GrossPrice;
        DiscountAmount = totals.DiscountAmount;
        AdjustmentAmount = totals.AdjustmentAmount;
        FinalPrice = totals.FinalPrice;
        Total = totals.FinalPrice;
    }

    private void EnsureDraft()
    {
        if (Status != ProposalStatus.Draft)
            throw new DomainException("Somente proposals em Draft podem ser alteradas.");
    }

    private void EnsureSent()
    {
        if (Status != ProposalStatus.Sent)
            throw new DomainException("Somente proposals em Sent podem ser aceitas ou rejeitadas.");
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
