using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.Communication.Dtos;
using BeTre.Leads.Application.Modules.Communication.Interfaces;
using BeTre.Leads.Domain.Communication;
using System.Text.Json;

namespace BeTre.Leads.Application.Modules.Communication;

public sealed class CommunicationPreferenceService : ICommunicationPreferenceService
{
    private readonly ICommunicationPreferenceRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly Func<Guid?> _currentUserId;

    public CommunicationPreferenceService(
        ICommunicationPreferenceRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        Func<Guid?> currentUserId)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _currentUserId = currentUserId;
    }

    public async Task<IReadOnlyCollection<CommunicationPreferenceDto>> ListAsync(
        Guid contactId,
        CancellationToken ct) =>
        (await _repo.ListAsync(contactId, ct)).Select(ToDto).ToList();

    public async Task<IReadOnlyCollection<CommunicationPreferenceChangeDto>> HistoryAsync(
        Guid contactId,
        CancellationToken ct) =>
        (await _repo.HistoryAsync(contactId, ct)).Select(ToDto).ToList();

    public async Task<CommunicationPreferenceDto?> RecordAsync(
        Guid contactId,
        RecordPreferenceRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!await _repo.ContactExistsAsync(contactId, ct)) return null;

        var existing = await _repo.FindAsync(contactId, request.channel, request.purpose, ct);
        var previousState = existing?.State;
        var actor = _currentUserId();

        CommunicationPreference preference;
        bool changed;

        if (existing is null)
        {
            preference = CommunicationPreference.Create(
                contactId,
                request.channel,
                request.purpose,
                request.state,
                request.legalBasis,
                request.evidence,
                actor);

            await _repo.AddAsync(preference, ct);
            changed = true;
        }
        else
        {
            preference = existing;
            changed = preference.Record(request.state, request.legalBasis, request.evidence, actor);
        }

        if (changed)
        {
            await _repo.AddChangeAsync(
                CommunicationPreferenceChange.Record(
                    contactId,
                    request.channel,
                    request.purpose,
                    previousState,
                    request.state,
                    request.legalBasis,
                    request.evidence,
                    request.source,
                    actor),
                ct);

            await _audit.WriteAsync(new AuditWriteRequest(
                Action: AuditActions.CommunicationPreferenceChanged,
                EntityType: "CommunicationPreference",
                EntityId: preference.Id.ToString(),
                MetadataJson: JsonSerializer.Serialize(new
                {
                    contactId,
                    channel = request.channel.ToString(),
                    purpose = request.purpose?.ToString(),
                    previousState = previousState?.ToString(),
                    state = request.state.ToString(),
                    source = request.source,

                    hasEvidence = !string.IsNullOrWhiteSpace(request.evidence)
                })), ct);
        }

        await _uow.CommitAsync(ct);
        return ToDto(preference);
    }

    public async Task<CommunicationDecisionDto?> CanSendAsync(
        Guid contactId,
        CommunicationChannel channel,
        CommunicationPurpose purpose,
        CancellationToken ct)
    {
        if (!await _repo.ContactExistsAsync(contactId, ct)) return null;

        var channelPreference = await _repo.FindAsync(contactId, channel, null, ct);
        var purposePreference = await _repo.FindAsync(contactId, channel, purpose, ct);

        var decision = CommunicationGate.CanSend(
            channelPreference?.State,
            purposePreference?.State ?? CommunicationState.Unknown,
            purpose);

        return new CommunicationDecisionDto(
            contactId,
            channel,
            purpose,
            decision.Allowed,
            decision.Reason);
    }

    private static CommunicationPreferenceDto ToDto(CommunicationPreference preference) =>
        new(
            preference.Id,
            preference.ContactId,
            preference.Channel,
            preference.Purpose,
            preference.State,
            preference.LegalBasis,
            preference.Evidence,
            preference.RecordedAt,
            preference.ChangedAt);

    private static CommunicationPreferenceChangeDto ToDto(CommunicationPreferenceChange change) =>
        new(
            change.Id,
            change.Channel,
            change.Purpose,
            change.PreviousState,
            change.State,
            change.LegalBasis,
            change.Evidence,
            change.Source,
            change.ChangedByUserId,
            change.OccurredAt);
}
