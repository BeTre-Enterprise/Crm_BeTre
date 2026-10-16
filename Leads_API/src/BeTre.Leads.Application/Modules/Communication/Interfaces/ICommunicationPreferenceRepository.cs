using BeTre.Leads.Domain.Communication;

namespace BeTre.Leads.Application.Modules.Communication.Interfaces;

public interface ICommunicationPreferenceRepository
{
    Task<IReadOnlyList<CommunicationPreference>> ListAsync(Guid contactId, CancellationToken ct);

    Task<IReadOnlyList<CommunicationPreferenceChange>> HistoryAsync(Guid contactId, CancellationToken ct);

    Task<CommunicationPreference?> FindAsync(
        Guid contactId,
        CommunicationChannel channel,
        CommunicationPurpose? purpose,
        CancellationToken ct);

    Task<bool> ContactExistsAsync(Guid contactId, CancellationToken ct);

    Task AddAsync(CommunicationPreference preference, CancellationToken ct);

    Task AddChangeAsync(CommunicationPreferenceChange change, CancellationToken ct);
}
