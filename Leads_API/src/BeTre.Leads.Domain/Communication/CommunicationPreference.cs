using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Communication;

public sealed class CommunicationPreference
{
    public const int MaxEvidenceLength = 500;
    public const int MaxLegalBasisLength = 80;

    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid ContactId { get; private set; }

    public CommunicationChannel Channel { get; private set; }

    public CommunicationPurpose? Purpose { get; private set; }

    public CommunicationState State { get; private set; } = CommunicationState.Unknown;

    public string? LegalBasis { get; private set; }

    public string? Evidence { get; private set; }

    public DateTime RecordedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? ChangedAt { get; private set; }
    public Guid? ChangedByUserId { get; private set; }

    private CommunicationPreference() { }

    public static CommunicationPreference Create(
        Guid contactId,
        CommunicationChannel channel,
        CommunicationPurpose? purpose,
        CommunicationState state,
        string? legalBasis,
        string? evidence,
        Guid? changedByUserId)
    {
        if (contactId == Guid.Empty)
            throw new DomainException("ContactId e obrigatorio.");

        var preference = new CommunicationPreference
        {
            Id = Guid.NewGuid(),
            ContactId = contactId,
            Channel = channel,
            Purpose = purpose,
            RecordedAt = DateTime.UtcNow
        };

        preference.Apply(state, legalBasis, evidence, changedByUserId);
        return preference;
    }

    public bool Record(
        CommunicationState state,
        string? legalBasis,
        string? evidence,
        Guid? changedByUserId)
    {
        if (State == state) return false;

        Apply(state, legalBasis, evidence, changedByUserId);
        ChangedAt = DateTime.UtcNow;
        return true;
    }

    public void AnonymizeEvidence()
    {
        Evidence = null;
        ChangedAt = DateTime.UtcNow;
    }

    private void Apply(
        CommunicationState state,
        string? legalBasis,
        string? evidence,
        Guid? changedByUserId)
    {
        var trimmedEvidence = string.IsNullOrWhiteSpace(evidence) ? null : evidence.Trim();
        var trimmedBasis = string.IsNullOrWhiteSpace(legalBasis) ? null : legalBasis.Trim();

        if (trimmedEvidence is { Length: > MaxEvidenceLength })
            throw new DomainException($"Evidencia deve ter no maximo {MaxEvidenceLength} caracteres.");

        if (trimmedBasis is { Length: > MaxLegalBasisLength })
            throw new DomainException($"Base legal deve ter no maximo {MaxLegalBasisLength} caracteres.");

        if (state == CommunicationState.OptIn && trimmedBasis is null)
            throw new DomainException("Um opt-in precisa declarar a base legal.");

        State = state;
        LegalBasis = trimmedBasis;
        Evidence = trimmedEvidence;
        ChangedByUserId = changedByUserId == Guid.Empty ? null : changedByUserId;
    }
}
