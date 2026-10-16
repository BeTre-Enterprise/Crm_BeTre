using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Opportunities.Terms;

public sealed class OpportunityTerm
{

    public const string DefaultCurrency = "BRL";

    private const int MaxDescriptionLength = 400;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid OpportunityId { get; private set; }

    public string Label { get; private set; } = default!;

    public OpportunityTermNature Nature { get; private set; }

    public decimal? Amount { get; private set; }

    public string? Currency { get; private set; }

    public OpportunityTermFrequency? Frequency { get; private set; }

    public int? IntervalMonths { get; private set; }

    public DateOnly? StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }

    public int? CycleCount { get; private set; }

    public bool IsIndefinite { get; private set; }

    public OpportunityTermCounterpart? Counterpart { get; private set; }

    public string? Description { get; private set; }

    public int SortOrder { get; private set; }

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private OpportunityTerm() { }

    public static OpportunityTerm OneTime(
        Guid opportunityId,
        string label,
        decimal amount,
        string? currency = null,
        DateOnly? startDate = null,
        string? description = null,
        int sortOrder = 0)
    {
        var term = New(opportunityId, sortOrder);
        term.ApplyOneTime(label, amount, currency, startDate, description);
        return term;
    }

    public static OpportunityTerm Recurring(
        Guid opportunityId,
        string label,
        decimal amount,
        OpportunityTermFrequency frequency,
        int? intervalMonths = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        int? cycleCount = null,
        bool isIndefinite = false,
        string? currency = null,
        string? description = null,
        int sortOrder = 0)
    {
        var term = New(opportunityId, sortOrder);
        term.ApplyRecurring(label, amount, frequency, intervalMonths, startDate, endDate, cycleCount, isIndefinite, currency, description);
        return term;
    }

    public static OpportunityTerm NonFinancial(
        Guid opportunityId,
        string label,
        OpportunityTermCounterpart counterpart,
        string description,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        int sortOrder = 0)
    {
        var term = New(opportunityId, sortOrder);
        term.ApplyNonFinancial(label, counterpart, description, startDate, endDate);
        return term;
    }

    public void UpdateAsOneTime(string label, decimal amount, string? currency, DateOnly? startDate, string? description, int sortOrder)
    {
        SortOrder = sortOrder;
        ApplyOneTime(label, amount, currency, startDate, description);
        Touch();
    }

    public void UpdateAsRecurring(
        string label,
        decimal amount,
        OpportunityTermFrequency frequency,
        int? intervalMonths,
        DateOnly? startDate,
        DateOnly? endDate,
        int? cycleCount,
        bool isIndefinite,
        string? currency,
        string? description,
        int sortOrder)
    {
        SortOrder = sortOrder;
        ApplyRecurring(label, amount, frequency, intervalMonths, startDate, endDate, cycleCount, isIndefinite, currency, description);
        Touch();
    }

    public void UpdateAsNonFinancial(
        string label,
        OpportunityTermCounterpart counterpart,
        string description,
        DateOnly? startDate,
        DateOnly? endDate,
        int sortOrder)
    {
        SortOrder = sortOrder;
        ApplyNonFinancial(label, counterpart, description, startDate, endDate);
        Touch();
    }

    public int? PeriodInMonths() => Frequency switch
    {
        OpportunityTermFrequency.Monthly => 1,
        OpportunityTermFrequency.Quarterly => 3,
        OpportunityTermFrequency.SemiAnnual => 6,
        OpportunityTermFrequency.Annual => 12,
        OpportunityTermFrequency.Custom => IntervalMonths,
        _ => null
    };

    private static OpportunityTerm New(Guid opportunityId, int sortOrder)
    {
        if (opportunityId == Guid.Empty)
            throw new DomainException("OpportunityId é obrigatório.");

        if (sortOrder < 0)
            throw new DomainException("SortOrder não pode ser negativo.");

        return new OpportunityTerm
        {
            Id = Guid.NewGuid(),
            OpportunityId = opportunityId,
            SortOrder = sortOrder,
            CreatedAt = DateTime.UtcNow
        };
    }

    private void ApplyOneTime(string label, decimal amount, string? currency, DateOnly? startDate, string? description)
    {
        Label = RequireLabel(label);
        Nature = OpportunityTermNature.OneTime;
        Amount = RequireAmount(amount);
        Currency = NormalizeCurrency(currency);
        Frequency = null;
        IntervalMonths = null;
        StartDate = startDate;
        EndDate = null;
        CycleCount = null;
        IsIndefinite = false;
        Counterpart = null;
        Description = TrimToNull(description, MaxDescriptionLength);
    }

    private void ApplyRecurring(
        string label,
        decimal amount,
        OpportunityTermFrequency frequency,
        int? intervalMonths,
        DateOnly? startDate,
        DateOnly? endDate,
        int? cycleCount,
        bool isIndefinite,
        string? currency,
        string? description)
    {
        if (frequency == OpportunityTermFrequency.Custom)
        {
            if (intervalMonths is null or < 1)
                throw new DomainException("Frequência personalizada exige o intervalo em meses.");
        }
        else if (intervalMonths is not null)
        {

            throw new DomainException("Intervalo em meses só se aplica à frequência personalizada.");
        }

        var boundedByEndDate = endDate is not null;
        var boundedByCycles = cycleCount is not null;

        if (isIndefinite && (boundedByEndDate || boundedByCycles))
            throw new DomainException("Um termo indeterminado não pode ter data de fim nem número de ciclos.");

        if (boundedByEndDate && boundedByCycles)
            throw new DomainException("Informe a duração por data de fim ou por número de ciclos, não pelos dois.");

        if (!isIndefinite && !boundedByEndDate && !boundedByCycles)
            throw new DomainException("Informe a duração do termo recorrente: data de fim, número de ciclos ou prazo indeterminado.");

        if (cycleCount is < 1)
            throw new DomainException("O número de ciclos deve ser maior que zero.");

        if (startDate is not null && endDate is not null && endDate < startDate)
            throw new DomainException("A data de fim não pode ser anterior à data de início.");

        Label = RequireLabel(label);
        Nature = OpportunityTermNature.Recurring;
        Amount = RequireAmount(amount);
        Currency = NormalizeCurrency(currency);
        Frequency = frequency;
        IntervalMonths = frequency == OpportunityTermFrequency.Custom ? intervalMonths : null;
        StartDate = startDate;
        EndDate = endDate;
        CycleCount = cycleCount;
        IsIndefinite = isIndefinite;
        Counterpart = null;
        Description = TrimToNull(description, MaxDescriptionLength);
    }

    private void ApplyNonFinancial(
        string label,
        OpportunityTermCounterpart counterpart,
        string description,
        DateOnly? startDate,
        DateOnly? endDate)
    {
        var detail = TrimToNull(description, MaxDescriptionLength);
        if (detail is null)
            throw new DomainException("Um termo sem cobrança precisa descrever a contrapartida.");

        if (startDate is not null && endDate is not null && endDate < startDate)
            throw new DomainException("A data de fim não pode ser anterior à data de início.");

        Label = RequireLabel(label);
        Nature = OpportunityTermNature.NonFinancial;

        Amount = null;
        Currency = null;
        Frequency = null;
        IntervalMonths = null;
        StartDate = startDate;
        EndDate = endDate;
        CycleCount = null;
        IsIndefinite = false;
        Counterpart = counterpart;
        Description = detail;
    }

    private static string RequireLabel(string label)
    {
        var trimmed = TrimToNull(label, 120);
        return trimmed ?? throw new DomainException("O termo precisa de um nome.");
    }

    private static decimal RequireAmount(decimal amount)
    {
        if (amount <= 0)
            throw new DomainException("Um termo financeiro precisa de valor maior que zero.");

        return decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    private static string NormalizeCurrency(string? currency)
    {
        var trimmed = TrimToNull(currency, 3);
        if (trimmed is null)
            return DefaultCurrency;

        if (trimmed.Length != 3 || !trimmed.All(char.IsAsciiLetter))
            throw new DomainException("Moeda inválida: use o código ISO de três letras.");

        return trimmed.ToUpperInvariant();
    }

    private static string? TrimToNull(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? trimmed[..maxLength] : trimmed;
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
