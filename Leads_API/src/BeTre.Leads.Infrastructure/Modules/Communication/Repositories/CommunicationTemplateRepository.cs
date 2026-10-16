using BeTre.Leads.Application.Modules.Communication.Interfaces;
using BeTre.Leads.Domain.Communication.Templates;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Communication.Repositories;

public sealed class CommunicationTemplateRepository : ICommunicationTemplateRepository
{
    private readonly LeadsDbContext _db;

    public CommunicationTemplateRepository(LeadsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CommunicationTemplate>> ListAsync(
        bool? onlyActive,
        CancellationToken ct)
    {

        var query = _db.CommunicationTemplates.Include(x => x.Revisions).AsQueryable();

        if (onlyActive is true) query = query.Where(x => x.IsActive);
        if (onlyActive is false) query = query.Where(x => !x.IsActive);

        return await query
            .OrderBy(x => x.Channel)
            .ThenBy(x => x.Name)
            .ToListAsync(ct);
    }

    public Task<CommunicationTemplate?> FindAsync(Guid id, CancellationToken ct) =>
        _db.CommunicationTemplates
            .Include(x => x.Revisions)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<CommunicationTemplate?> FindByCodeAsync(string code, CancellationToken ct) =>
        _db.CommunicationTemplates
            .Include(x => x.Revisions)
            .FirstOrDefaultAsync(x => x.Code == code, ct);

    public Task<bool> CodeExistsAsync(string code, CancellationToken ct) =>
        _db.CommunicationTemplates.AnyAsync(x => x.Code == code, ct);

    public async Task AddAsync(CommunicationTemplate template, CancellationToken ct) =>
        await _db.CommunicationTemplates.AddAsync(template, ct);

    public async Task AddRevisionAsync(CommunicationTemplateRevision revision, CancellationToken ct) =>
        await _db.CommunicationTemplateRevisions.AddAsync(revision, ct);
}
