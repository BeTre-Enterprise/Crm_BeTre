using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Opportunities;

public sealed class OpportunityStageHistory
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid OpportunityId { get; private set; }
    public Guid? FromStageId { get; private set; }
    public Guid ToStageId { get; private set; }
    public string? Reason { get; private set; }
    public Guid? ChangedByUserId { get; private set; }
    public DateTime ChangedAt { get; private set; } = DateTime.UtcNow;

    private OpportunityStageHistory() { }

    public static OpportunityStageHistory Create(
        Guid opportunityId,
        Guid? fromStageId,
        Guid toStageId,
        string? reason,
        Guid? changedByUserId)
    {
        if (opportunityId == Guid.Empty)
            throw new DomainException("OpportunityId é obrigatório.");

        if (fromStageId == Guid.Empty)
            throw new DomainException("FromStageId inválido.");

        if (toStageId == Guid.Empty)
            throw new DomainException("ToStageId é obrigatório.");

        if (changedByUserId == Guid.Empty)
            throw new DomainException("ChangedByUserId inválido.");

        return new OpportunityStageHistory
        {
            Id = Guid.NewGuid(),
            OpportunityId = opportunityId,
            FromStageId = fromStageId,
            ToStageId = toStageId,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            ChangedByUserId = changedByUserId,
            ChangedAt = DateTime.UtcNow
        };
    }
}
