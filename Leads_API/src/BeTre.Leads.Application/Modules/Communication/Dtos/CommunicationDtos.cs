using BeTre.Leads.Domain.Communication;

namespace BeTre.Leads.Application.Modules.Communication.Dtos;

public sealed record CommunicationPreferenceDto(
    Guid id,
    Guid contactId,
    CommunicationChannel channel,

    CommunicationPurpose? purpose,
    CommunicationState state,
    string? legalBasis,
    string? evidence,
    DateTime recordedAt,
    DateTime? changedAt);

public sealed record CommunicationPreferenceChangeDto(
    Guid id,
    CommunicationChannel channel,
    CommunicationPurpose? purpose,
    CommunicationState? previousState,
    CommunicationState state,
    string? legalBasis,
    string? evidence,
    string source,
    Guid? changedByUserId,
    DateTime occurredAt);

public sealed record RecordPreferenceRequest(
    CommunicationChannel channel,
    CommunicationPurpose? purpose,
    CommunicationState state,
    string? legalBasis,
    string? evidence,
    string source);

public sealed record CommunicationDecisionDto(
    Guid contactId,
    CommunicationChannel channel,
    CommunicationPurpose purpose,
    bool allowed,
    CommunicationDenialReason reason);
