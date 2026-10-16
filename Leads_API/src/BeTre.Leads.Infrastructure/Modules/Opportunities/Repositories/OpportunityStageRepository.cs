using BeTre.Leads.Application.Modules.Opportunities.Dtos;
using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.Opportunities.Interfaces;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Opportunities.Repositories;

public sealed class OpportunityStageRepository : IOpportunityStageRepository
{
    private readonly LeadsDbContext _ctx;

    public OpportunityStageRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public async Task<IReadOnlyCollection<OpportunityStageDto>> ListAsync(bool activeOnly, CancellationToken ct)
    {
        var query = _ctx.OpportunityStages.AsNoTracking();

        if (activeOnly)
            query = query.Where(x => x.IsActive);

        return await query
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .Select(x => new OpportunityStageDto(
                x.Id,
                x.Name,
                x.Description,
                x.SortOrder,
                x.IsActive,
                x.CreatedAt,
                x.UpdatedAt,
                x.AttentionDays))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyCollection<OpportunityStage>> ListEntitiesAsync(bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.OpportunityStages.AsQueryable() : _ctx.OpportunityStages.AsNoTracking();
        return await query
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .ToListAsync(ct);
    }

    public Task<OpportunityStage?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.OpportunityStages.AsQueryable() : _ctx.OpportunityStages.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<OpportunityStage?> GetDefaultActiveAsync(CancellationToken ct)
    {
        return _ctx.OpportunityStages
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .FirstOrDefaultAsync(ct);
    }

    public Task<bool> ActiveExistsAsync(Guid id, CancellationToken ct)
    {
        return _ctx.OpportunityStages.AnyAsync(x => x.Id == id && x.IsActive, ct);
    }

    public Task<bool> SortOrderExistsAsync(int sortOrder, Guid? excludingId, CancellationToken ct)
    {
        return _ctx.OpportunityStages.AnyAsync(
            x => x.SortOrder == sortOrder && (!excludingId.HasValue || x.Id != excludingId.Value),
            ct);
    }

    public Task AddAsync(OpportunityStage stage, CancellationToken ct)
    {
        if (stage is null) throw new ArgumentNullException(nameof(stage));
        return _ctx.OpportunityStages.AddAsync(stage, ct).AsTask();
    }

    public Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct)
    {
        return _ctx.OpportunityStages.AnyAsync(
            x => x.Name == name && (exceptId == null || x.Id != exceptId),
            ct);
    }

    public async Task<IReadOnlyCollection<ReferenceUsage>> CountUsagesAsync(Guid id, CancellationToken ct)
    {
        var opportunities = await _ctx.Opportunities
            .IgnoreQueryFilters()
            .CountAsync(x => x.StageId == id, ct);

        var history = await _ctx.OpportunityStageHistory
            .IgnoreQueryFilters()
            .CountAsync(x => x.ToStageId == id || x.FromStageId == id, ct);

        var stageId = id.ToString();
        var timeline = await _ctx.TimelineEvents
            .IgnoreQueryFilters()
            .CountAsync(x => x.MetadataJson != null && x.MetadataJson.Contains(stageId), ct);

        return
        [
            new("oportunidades", opportunities),
            new("historico de movimentacao", history),
            new("eventos da timeline", timeline),
        ];
    }

    public void Remove(OpportunityStage stage) => _ctx.OpportunityStages.Remove(stage);
}
