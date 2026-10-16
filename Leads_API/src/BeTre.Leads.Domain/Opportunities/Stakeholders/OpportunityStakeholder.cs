using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Opportunities.Stakeholders;

public sealed class OpportunityStakeholder
{
    private const int MaxNotesLength = 400;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid OpportunityId { get; private set; }
    public Guid ContactId { get; private set; }
    public OpportunityStakeholderRole Role { get; private set; }

    public bool IsPrimary { get; private set; }

    public string? Notes { get; private set; }

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private OpportunityStakeholder() { }

    public static OpportunityStakeholder Create(
        Guid opportunityId,
        Guid contactId,
        OpportunityStakeholderRole role,
        bool isPrimary = false,
        string? notes = null)
    {
        if (opportunityId == Guid.Empty)
            throw new DomainException("OpportunityId é obrigatório.");

        if (contactId == Guid.Empty)
            throw new DomainException("ContactId é obrigatório.");

        return new OpportunityStakeholder
        {
            Id = Guid.NewGuid(),
            OpportunityId = opportunityId,
            ContactId = contactId,
            Role = role,
            IsPrimary = isPrimary,
            Notes = TrimToNull(notes),
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Update(OpportunityStakeholderRole role, string? notes)
    {
        Role = role;
        Notes = TrimToNull(notes);
        Touch();
    }

    public void Promote()
    {
        if (IsPrimary)
            return;

        IsPrimary = true;
        Touch();
    }

    public void Demote()
    {
        if (!IsPrimary)
            return;

        IsPrimary = false;
        Touch();
    }

    private static string? TrimToNull(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        return trimmed.Length > MaxNotesLength ? trimmed[..MaxNotesLength] : trimmed;
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
