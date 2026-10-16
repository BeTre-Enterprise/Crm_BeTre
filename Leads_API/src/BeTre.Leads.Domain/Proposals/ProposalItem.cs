using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Pricing;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Proposals;

public sealed class ProposalItem
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ProposalId { get; private set; }
    public Guid? ServiceCatalogItemId { get; private set; }

    public string? ServiceCatalogCode { get; private set; }

    public string? ServiceCatalogName { get; private set; }

    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }

    public ProposalItemNature Nature { get; private set; } = ProposalItemNature.OneTime;

    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    public decimal Total { get; private set; }

    public OpportunityRevenueRecurrence? RecurrenceFrequency { get; private set; }

    public int? RecurrenceInterval { get; private set; }

    public DateTime? RecurrenceStartAt { get; private set; }

    public DateTime? RecurrenceEndAt { get; private set; }

    public int? RecurrenceCycleCount { get; private set; }

    public bool IsIndefinite => Nature == ProposalItemNature.Recurring
        && RecurrenceEndAt is null
        && RecurrenceCycleCount is null;

    public NonFinancialConsideration? Consideration { get; private set; }

    public int SortOrder { get; private set; }

    internal void MoveTo(int position) => SortOrder = position;

    private ProposalItem() { }

    public static ProposalItem Create(
        Guid? serviceCatalogItemId,
        string title,
        string? description,
        decimal quantity,
        decimal unitPrice,
        string? serviceCatalogCode = null,
        string? serviceCatalogName = null)
    {
        var item = NewItem(serviceCatalogItemId, title, description, serviceCatalogCode, serviceCatalogName);
        item.Nature = ProposalItemNature.OneTime;
        item.ApplyFinancial(quantity, unitPrice);
        return item;
    }

    public static ProposalItem CreateRecurring(
        Guid? serviceCatalogItemId,
        string title,
        string? description,
        decimal quantity,
        decimal unitPrice,
        OpportunityRevenueRecurrence frequency,
        int interval,
        DateTime? startAt,
        DateTime? endAt,
        int? cycleCount,
        string? serviceCatalogCode = null,
        string? serviceCatalogName = null)
    {
        if (frequency == OpportunityRevenueRecurrence.OneTime)
        {
            throw new DomainException(
                "Item recorrente precisa de uma frequencia que se repita. Para cobranca unica, "
                + "use item de cobranca unica.");
        }

        if (interval < 1)
            throw new DomainException("O intervalo da recorrencia deve ser pelo menos 1.");

        if (endAt is not null && cycleCount is not null)
        {
            throw new DomainException(
                "Declare o fim da recorrencia por data ou por numero de ciclos, nao os dois: o "
                + "documento ficaria com duas respostas para 'ate quando'.");
        }

        if (cycleCount is not null && cycleCount < 1)
            throw new DomainException("O numero de ciclos deve ser pelo menos 1.");

        if (endAt is not null && startAt is not null && endAt < startAt)
            throw new DomainException("O fim da recorrencia nao pode ser antes do inicio.");

        var item = NewItem(serviceCatalogItemId, title, description, serviceCatalogCode, serviceCatalogName);
        item.Nature = ProposalItemNature.Recurring;
        item.ApplyFinancial(quantity, unitPrice);
        item.RecurrenceFrequency = frequency;
        item.RecurrenceInterval = interval;
        item.RecurrenceStartAt = startAt;
        item.RecurrenceEndAt = endAt;
        item.RecurrenceCycleCount = cycleCount;
        return item;
    }

    public static ProposalItem CreateNonFinancial(
        string title,
        string? description,
        NonFinancialConsideration consideration,
        Guid? serviceCatalogItemId = null,
        string? serviceCatalogCode = null,
        string? serviceCatalogName = null)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException(
                "Descreva a contrapartida do item sem cobranca: sem isso o documento diz o que "
                + "a empresa entrega e nao diz o que ela recebe.");
        }

        var item = NewItem(serviceCatalogItemId, title, description, serviceCatalogCode, serviceCatalogName);
        item.Nature = ProposalItemNature.NonFinancial;
        item.Consideration = consideration;
        item.Quantity = 0m;
        item.UnitPrice = 0m;
        item.Total = 0m;
        return item;
    }

    public bool IsFinancial => Nature != ProposalItemNature.NonFinancial;

    private static ProposalItem NewItem(
        Guid? serviceCatalogItemId,
        string title,
        string? description,
        string? serviceCatalogCode,
        string? serviceCatalogName)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title e obrigatorio.");

        return new ProposalItem
        {
            Id = Guid.NewGuid(),
            ServiceCatalogItemId = serviceCatalogItemId,
            ServiceCatalogCode = TrimToNull(serviceCatalogCode),
            ServiceCatalogName = TrimToNull(serviceCatalogName),
            Title = title.Trim(),
            Description = TrimToNull(description),
        };
    }

    private void ApplyFinancial(decimal quantity, decimal unitPrice)
    {
        if (quantity <= 0)
            throw new DomainException("Quantity deve ser maior que zero.");

        if (unitPrice < 0)
            throw new DomainException("UnitPrice deve ser maior ou igual a zero.");

        Quantity = quantity;
        UnitPrice = unitPrice;

        Total = PricingCalculator.Money(quantity * unitPrice);
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
