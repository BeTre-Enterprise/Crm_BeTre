using BeTre.Leads.Domain.Shared.Exceptions;
using BeTre.Leads.Domain.Pricing;

namespace BeTre.Leads.Domain.Estimates;

public sealed class Estimate
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid OpportunityId { get; private set; }
    public int Version { get; private set; }
    public EstimateStatus Status { get; private set; } = EstimateStatus.Draft;
    public DateTime? ValidUntil { get; private set; }
    public string? Notes { get; private set; }
    public decimal TotalHours { get; private set; }
    public decimal TotalCost { get; private set; }
    public string Currency { get; private set; } = PricingCalculator.DefaultCurrency;
    public decimal MarkupPercent { get; private set; }
    public decimal GrossPrice { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal AdjustmentAmount { get; private set; }
    public decimal FinalPrice { get; private set; }
    public decimal TotalPrice { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    public ICollection<EstimateLine> Lines { get; private set; } = new List<EstimateLine>();
    public ICollection<EstimateAssumption> Assumptions { get; private set; } = new List<EstimateAssumption>();
    public ICollection<EstimateOutOfScope> OutOfScope { get; private set; } = new List<EstimateOutOfScope>();

    private Estimate() { }

    public static Estimate Create(
        Guid opportunityId,
        int version,
        DateTime? validUntil,
        string? notes,
        string? currency,
        decimal? markupPercent,
        decimal? discountAmount,
        decimal? adjustmentAmount,
        IEnumerable<EstimateLine> lines,
        IEnumerable<EstimateAssumption> assumptions,
        IEnumerable<EstimateOutOfScope> outOfScope)
    {
        if (opportunityId == Guid.Empty)
            throw new DomainException("OpportunityId e obrigatorio.");

        if (version <= 0)
            throw new DomainException("Version deve ser maior que zero.");

        var estimate = new Estimate
        {
            Id = Guid.NewGuid(),
            OpportunityId = opportunityId,
            Version = version,
            Status = EstimateStatus.Draft,
            ValidUntil = validUntil,
            CreatedAt = DateTime.UtcNow
        };

        estimate.ReplaceDraftContent(notes, currency, markupPercent, discountAmount, adjustmentAmount, lines, assumptions, outOfScope);
        estimate.UpdatedAt = null;
        return estimate;
    }

    public void UpdateDraft(
        DateTime? validUntil,
        string? notes,
        string? currency,
        decimal? markupPercent,
        decimal? discountAmount,
        decimal? adjustmentAmount,
        IEnumerable<EstimateLine> lines,
        IEnumerable<EstimateAssumption> assumptions,
        IEnumerable<EstimateOutOfScope> outOfScope)
    {
        EnsureDraft();
        ValidUntil = validUntil;
        ReplaceDraftContent(notes, currency, markupPercent, discountAmount, adjustmentAmount, lines, assumptions, outOfScope);
        Touch();
    }

    public void Approve()
    {
        EnsureDraft();
        Status = EstimateStatus.Approved;
        Touch();
    }

    public void SoftDelete()
    {
        if (IsDeleted)
            return;

        if (Status != EstimateStatus.Draft)
        {
            throw new DomainException(
                "Estimativa aprovada nao pode ser removida: ela explica o preco da proposta que "
                + "saiu dela. Clone-a para montar uma versao nova.");
        }

        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        Touch();
    }

    public static Estimate CloneDraft(Estimate source, int version)
    {
        if (source is null)
            throw new ArgumentNullException(nameof(source));

        return Create(
            source.OpportunityId,
            version,
            source.ValidUntil,
            source.Notes,
            source.Currency,
            source.MarkupPercent,
            source.DiscountAmount,
            source.AdjustmentAmount,

            source.Lines.OrderBy(x => x.SortOrder).Select(x => EstimateLine.Create(
                x.LaborRoleId, x.LaborRoleName, x.LaborRoleLevel, x.Description, x.Hours, x.HourlyRateSnapshot)),
            source.Assumptions.Select(x => EstimateAssumption.Create(x.Text)),
            source.OutOfScope.Select(x => EstimateOutOfScope.Create(x.Text)));
    }

    private void ReplaceDraftContent(
        string? notes,
        string? currency,
        decimal? markupPercent,
        decimal? discountAmount,
        decimal? adjustmentAmount,
        IEnumerable<EstimateLine> lines,
        IEnumerable<EstimateAssumption> assumptions,
        IEnumerable<EstimateOutOfScope> outOfScope)
    {
        Lines = Sequence(lines?.ToList() ?? new List<EstimateLine>());
        Assumptions = assumptions?.ToList() ?? new List<EstimateAssumption>();
        OutOfScope = outOfScope?.ToList() ?? new List<EstimateOutOfScope>();
        Notes = TrimToNull(notes);
        Currency = PricingCalculator.NormalizeCurrency(currency);
        RecalculateTotals(markupPercent, discountAmount, adjustmentAmount);
    }

    public void ReorderLines(IReadOnlyList<Guid> lineIds)
    {
        EnsureDraft();

        if (lineIds is null || lineIds.Count == 0)
            throw new DomainException("Informe a ordem das linhas.");

        if (lineIds.Distinct().Count() != lineIds.Count)
            throw new DomainException("A ordem das linhas tem ids repetidos.");

        var current = Lines.ToDictionary(x => x.Id);

        if (lineIds.Count != current.Count || lineIds.Any(id => !current.ContainsKey(id)))
        {
            throw new DomainException(
                "A ordem precisa conter exatamente as linhas desta estimativa. Recarregue a "
                + "composicao: ela mudou desde que a tela foi aberta.");
        }

        Lines = Sequence(lineIds.Select(id => current[id]).ToList());
        Touch();
    }

    private static List<EstimateLine> Sequence(List<EstimateLine> lines)
    {
        for (var position = 0; position < lines.Count; position++)
            lines[position].MoveTo(position);

        return lines;
    }

    private void RecalculateTotals(decimal? markupPercent, decimal? discountAmount, decimal? adjustmentAmount)
    {
        TotalHours = PricingCalculator.Money(Lines.Sum(x => x.Hours));
        TotalCost = PricingCalculator.Money(Lines.Sum(x => x.LineTotal));
        var totals = PricingCalculator.Calculate(TotalCost, markupPercent, discountAmount, adjustmentAmount);
        MarkupPercent = totals.MarkupPercent;
        GrossPrice = totals.GrossPrice;
        DiscountAmount = totals.DiscountAmount;
        AdjustmentAmount = totals.AdjustmentAmount;
        FinalPrice = totals.FinalPrice;
        TotalPrice = totals.FinalPrice;
    }

    private void EnsureDraft()
    {
        if (Status != EstimateStatus.Draft)
            throw new DomainException("Somente estimates em Draft podem ser alteradas.");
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
