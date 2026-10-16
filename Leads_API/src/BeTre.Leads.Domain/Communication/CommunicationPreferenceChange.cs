using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Communication;

public sealed class CommunicationPreferenceChange
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ContactId { get; private set; }
    public CommunicationChannel Channel { get; private set; }
    public CommunicationPurpose? Purpose { get; private set; }

    public CommunicationState? PreviousState { get; private set; }

    public CommunicationState State { get; private set; }
    public string? LegalBasis { get; private set; }
    public string? Evidence { get; private set; }

    public string Source { get; private set; } = default!;

    public Guid? ChangedByUserId { get; private set; }
    public DateTime OccurredAt { get; private set; } = DateTime.UtcNow;

    private CommunicationPreferenceChange() { }

    public static CommunicationPreferenceChange Record(
        Guid contactId,
        CommunicationChannel channel,
        CommunicationPurpose? purpose,
        CommunicationState? previousState,
        CommunicationState state,
        string? legalBasis,
        string? evidence,
        string source,
        Guid? changedByUserId)
    {
        if (contactId == Guid.Empty)
            throw new DomainException("ContactId e obrigatorio.");

        if (string.IsNullOrWhiteSpace(source))
            throw new DomainException("A origem da mudanca e obrigatoria.");

        return new CommunicationPreferenceChange
        {
            Id = Guid.NewGuid(),
            ContactId = contactId,
            Channel = channel,
            Purpose = purpose,
            PreviousState = previousState,
            State = state,
            LegalBasis = string.IsNullOrWhiteSpace(legalBasis) ? null : legalBasis.Trim(),
            Evidence = string.IsNullOrWhiteSpace(evidence) ? null : evidence.Trim(),
            Source = source.Trim(),
            ChangedByUserId = changedByUserId == Guid.Empty ? null : changedByUserId,
            OccurredAt = DateTime.UtcNow
        };
    }
}
