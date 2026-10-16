using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.CommercialAgreements;

public sealed class CommercialAgreementItem
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid AgreementId { get; private set; }

    public Guid ProposalItemId { get; private set; }

    public int SortOrder { get; private set; }
    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }
    public ProposalItemNature Nature { get; private set; }

    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Total { get; private set; }

    public OpportunityRevenueRecurrence? RecurrenceFrequency { get; private set; }
    public int? RecurrenceInterval { get; private set; }
    public DateTime? RecurrenceStartAt { get; private set; }
    public DateTime? RecurrenceEndAt { get; private set; }
    public int? RecurrenceCycleCount { get; private set; }
    public bool IsIndefinite { get; private set; }

    public NonFinancialConsideration? Consideration { get; private set; }

    public string? ServiceCatalogCode { get; private set; }
    public string? ServiceCatalogName { get; private set; }

    private CommercialAgreementItem() { }

    public static CommercialAgreementItem CopyOf(ProposalItem item, int sortOrder)
    {
        ArgumentNullException.ThrowIfNull(item);

        return new CommercialAgreementItem
        {
            ProposalItemId = item.Id,
            SortOrder = sortOrder,
            Title = item.Title,
            Description = item.Description,
            Nature = item.Nature,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            Total = item.Total,
            RecurrenceFrequency = item.RecurrenceFrequency,
            RecurrenceInterval = item.RecurrenceInterval,
            RecurrenceStartAt = item.RecurrenceStartAt,
            RecurrenceEndAt = item.RecurrenceEndAt,
            RecurrenceCycleCount = item.RecurrenceCycleCount,
            IsIndefinite = item.IsIndefinite,
            Consideration = item.Consideration,
            ServiceCatalogCode = item.ServiceCatalogCode,
            ServiceCatalogName = item.ServiceCatalogName
        };
    }

    public bool IsFinancial => Nature != ProposalItemNature.NonFinancial;
}
