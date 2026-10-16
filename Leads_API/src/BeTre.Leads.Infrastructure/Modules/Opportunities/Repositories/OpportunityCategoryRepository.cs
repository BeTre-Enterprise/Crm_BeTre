using BeTre.Leads.Application.Modules.Opportunities.Dtos;
using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.Opportunities.Interfaces;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Opportunities.Repositories;

public sealed class OpportunityCategoryRepository : IOpportunityCategoryRepository
{
    private readonly LeadsDbContext _ctx;

    public OpportunityCategoryRepository(LeadsDbContext ctx) => _ctx = ctx;

    public async Task<IReadOnlyCollection<OpportunityCategoryDto>> ListAsync(bool activeOnly, CancellationToken ct)
    {
        var query = _ctx.OpportunityCategories.AsNoTracking();
        if (activeOnly) query = query.Where(x => x.IsActive);
        return await query.OrderBy(x => x.Name).Select(x => new OpportunityCategoryDto(
            x.Id, x.Name, x.Description, x.IsActive, x.CreatedAt, x.UpdatedAt)).ToListAsync(ct);
    }

    public Task<OpportunityCategory?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.OpportunityCategories.AsQueryable() : _ctx.OpportunityCategories.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<bool> ActiveExistsAsync(Guid id, CancellationToken ct) =>
        _ctx.OpportunityCategories.AnyAsync(x => x.Id == id && x.IsActive, ct);

    public Task AddAsync(OpportunityCategory category, CancellationToken ct) =>
        _ctx.OpportunityCategories.AddAsync(category, ct).AsTask();

    public Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct) =>
        _ctx.OpportunityCategories.AnyAsync(x => x.Name == name && (exceptId == null || x.Id != exceptId), ct);

    public async Task<IReadOnlyCollection<ReferenceUsage>> CountUsagesAsync(Guid id, CancellationToken ct) =>
    [
        new("oportunidades", await _ctx.Opportunities.IgnoreQueryFilters().CountAsync(x => x.CategoryId == id, ct)),
    ];

    public void Remove(OpportunityCategory category) => _ctx.OpportunityCategories.Remove(category);
}
