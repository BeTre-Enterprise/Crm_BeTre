using BeTre.Leads.Application.Modules.CommercialReasons.Dtos;
using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.CommercialReasons.Interfaces;
using BeTre.Leads.Domain.CommercialReasons;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.CommercialReasons.Repositories;

internal sealed class CommercialReasonRepository<T> : ICommercialReasonRepository<T> where T : CommercialReason
{
    private readonly LeadsDbContext _ctx;

    public CommercialReasonRepository(LeadsDbContext ctx) => _ctx = ctx;

    private IQueryable<T> Query => _ctx.Set<T>();

    public async Task<IReadOnlyCollection<CommercialReasonDto>> ListAsync(bool activeOnly, CancellationToken ct)
    {
        var query = Query.AsNoTracking();

        if (activeOnly)
            query = query.Where(x => x.IsActive);

        return await query
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .Select(x => new CommercialReasonDto(
                x.Id, x.Code, x.Name, x.Description, x.SortOrder, x.IsActive, x.CreatedAt, x.UpdatedAt))
            .ToListAsync(ct);
    }

    public Task<T?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? Query : Query.AsNoTracking();
        return query.FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<Guid?> GetIdByCodeAsync(string code, CancellationToken ct)
    {
        var match = await Query.AsNoTracking()
            .Where(x => x.Code == code)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(ct);

        return match;
    }

    public Task<bool> CodeExistsAsync(string code, Guid? exceptId, CancellationToken ct) =>
        Query.AnyAsync(x => x.Code == code && (exceptId == null || x.Id != exceptId), ct);

    public Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct) =>
        Query.AnyAsync(x => x.Name == name && (exceptId == null || x.Id != exceptId), ct);

    public Task<bool> ActiveExistsAsync(Guid id, CancellationToken ct) =>
        Query.AnyAsync(x => x.Id == id && x.IsActive, ct);

    public Task AddAsync(T reason, CancellationToken ct) =>
        _ctx.Set<T>().AddAsync(reason, ct).AsTask();

    public async Task<IReadOnlyCollection<ReferenceUsage>> CountUsagesAsync(Guid id, CancellationToken ct)
    {
        if (typeof(T) == typeof(OpportunityLossReason))
            return [new("oportunidades perdidas", await _ctx.Opportunities.IgnoreQueryFilters().CountAsync(x => x.LossReasonId == id, ct))];

        if (typeof(T) == typeof(LeadDisqualificationReason))
            return [new("leads desqualificados", await _ctx.Leads.IgnoreQueryFilters().CountAsync(x => x.DisqualificationReasonId == id, ct))];

        throw new InvalidOperationException(
            $"Catalogo de motivos '{typeof(T).Name}' nao declarou quem aponta para ele. "
            + "Catalogo novo decide isso antes de ganhar exclusao.");
    }

    public void Remove(T reason) => _ctx.Set<T>().Remove(reason);
}
