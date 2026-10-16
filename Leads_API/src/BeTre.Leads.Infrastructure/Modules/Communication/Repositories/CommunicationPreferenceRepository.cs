using BeTre.Leads.Application.Modules.Communication.Interfaces;
using BeTre.Leads.Domain.Communication;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Communication.Repositories;

public sealed class CommunicationPreferenceRepository : ICommunicationPreferenceRepository
{
    private readonly LeadsDbContext _db;

    public CommunicationPreferenceRepository(LeadsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CommunicationPreference>> ListAsync(
        Guid contactId,
        CancellationToken ct) =>
        await _db.CommunicationPreferences
            .Where(x => x.ContactId == contactId)
            .OrderBy(x => x.Channel)
            .ThenBy(x => x.Purpose)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CommunicationPreferenceChange>> HistoryAsync(
        Guid contactId,
        CancellationToken ct) =>
        await _db.CommunicationPreferenceChanges
            .AsNoTracking()
            .Where(x => x.ContactId == contactId)
            .OrderByDescending(x => x.OccurredAt)
            .ToListAsync(ct);

    public Task<CommunicationPreference?> FindAsync(
        Guid contactId,
        CommunicationChannel channel,
        CommunicationPurpose? purpose,
        CancellationToken ct) =>
        _db.CommunicationPreferences.FirstOrDefaultAsync(
            x => x.ContactId == contactId && x.Channel == channel && x.Purpose == purpose,
            ct);

    public Task<bool> ContactExistsAsync(Guid contactId, CancellationToken ct) =>
        _db.Contacts.AsNoTracking().AnyAsync(x => x.Id == contactId, ct);

    public async Task AddAsync(CommunicationPreference preference, CancellationToken ct) =>
        await _db.CommunicationPreferences.AddAsync(preference, ct);

    public async Task AddChangeAsync(CommunicationPreferenceChange change, CancellationToken ct) =>
        await _db.CommunicationPreferenceChanges.AddAsync(change, ct);
}
