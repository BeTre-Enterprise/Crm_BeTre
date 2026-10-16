using BeTre.Leads.Domain.Opportunities.Stakeholders;

namespace BeTre.Leads.Domain.CommercialAgreements;

public sealed class CommercialAgreementParty
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid AgreementId { get; private set; }
    public Guid ContactId { get; private set; }
    public string ContactName { get; private set; } = default!;
    public OpportunityStakeholderRole Role { get; private set; }
    public bool IsPrimary { get; private set; }

    private CommercialAgreementParty() { }

    public static CommercialAgreementParty Create(
        Guid contactId,
        string contactName,
        OpportunityStakeholderRole role,
        bool isPrimary) =>
        new()
        {
            ContactId = contactId,
            ContactName = string.IsNullOrWhiteSpace(contactName) ? "(sem nome)" : contactName.Trim(),
            Role = role,
            IsPrimary = isPrimary
        };
}
