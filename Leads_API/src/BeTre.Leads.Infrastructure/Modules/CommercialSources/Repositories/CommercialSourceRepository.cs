using BeTre.Leads.Application.Modules.CommercialSources.Dtos;
using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.CommercialSources.Interfaces;
using BeTre.Leads.Domain.CommercialSources;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.CommercialSources.Repositories;

internal sealed class CommercialSourceRepository : ICommercialSourceRepository
{
    private readonly LeadsDbContext _ctx;

    public CommercialSourceRepository(LeadsDbContext ctx) => _ctx = ctx;

    public async Task<IReadOnlyCollection<CommercialSourceDto>> ListAsync(bool activeOnly, CancellationToken ct)
    {
        var query = _ctx.CommercialSources.AsNoTracking();

        if (activeOnly)
            query = query.Where(x => x.IsActive);

        return await query
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .Select(x => new CommercialSourceDto(
                x.Id, x.Code, x.Name, x.Description, x.SortOrder, x.IsActive, x.CreatedAt, x.UpdatedAt))
            .ToListAsync(ct);
    }

    public Task<CommercialSource?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.CommercialSources : _ctx.CommercialSources.AsNoTracking();
        return query.FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<bool> CodeExistsAsync(string code, Guid? exceptId, CancellationToken ct) =>
        _ctx.CommercialSources.AnyAsync(x => x.Code == code && (exceptId == null || x.Id != exceptId), ct);

    public Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct) =>
        _ctx.CommercialSources.AnyAsync(x => x.Name == name && (exceptId == null || x.Id != exceptId), ct);

    public Task<bool> ActiveExistsAsync(Guid id, CancellationToken ct) =>
        _ctx.CommercialSources.AnyAsync(x => x.Id == id && x.IsActive, ct);

    public Task AddAsync(CommercialSource source, CancellationToken ct) =>
        _ctx.CommercialSources.AddAsync(source, ct).AsTask();

    public async Task<IReadOnlyCollection<ReferenceUsage>> CountUsagesAsync(Guid id, CancellationToken ct) =>
    [
        new("leads", await _ctx.Leads.IgnoreQueryFilters().CountAsync(x => x.SourceId == id, ct)),
    ];

    public void Remove(CommercialSource source) => _ctx.CommercialSources.Remove(source);
}
