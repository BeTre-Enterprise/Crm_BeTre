using BeTre.Leads.Application.Modules.Communication.Dtos;
using BeTre.Leads.Domain.Communication;

namespace BeTre.Leads.Application.Modules.Communication.Interfaces;

public interface ICommunicationPreferenceService
{
    Task<IReadOnlyCollection<CommunicationPreferenceDto>> ListAsync(Guid contactId, CancellationToken ct);

    Task<IReadOnlyCollection<CommunicationPreferenceChangeDto>> HistoryAsync(Guid contactId, CancellationToken ct);

    Task<CommunicationPreferenceDto?> RecordAsync(
        Guid contactId,
        RecordPreferenceRequest request,
        CancellationToken ct);

    Task<CommunicationDecisionDto?> CanSendAsync(
        Guid contactId,
        CommunicationChannel channel,
        CommunicationPurpose purpose,
        CancellationToken ct);
}
