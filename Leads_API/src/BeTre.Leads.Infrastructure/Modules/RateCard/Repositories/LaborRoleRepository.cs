using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.RateCard.Dtos;
using BeTre.Leads.Application.Modules.RateCard.Interfaces;
using BeTre.Leads.Domain.RateCard;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.RateCard.Repositories;

public sealed class LaborRoleRepository : ILaborRoleRepository
{
    private readonly LeadsDbContext _ctx;

    public LaborRoleRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task AddAsync(LaborRole role, CancellationToken ct)
    {
        if (role is null) throw new ArgumentNullException(nameof(role));
        return _ctx.LaborRoles.AddAsync(role, ct).AsTask();
    }

    public async Task<PagedResult<LaborRoleDto>> SearchAsync(LaborRoleListRequest request, CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);

        var query = _ctx.LaborRoles.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.query))
        {
            var term = request.query.Trim();
            query = query.Where(x =>
                x.Name.Contains(term) ||
                (x.Level != null && x.Level.Contains(term)) ||
                (x.Description != null && x.Description.Contains(term)));
        }

        if (request.isActive is not null)
            query = query.Where(x => x.IsActive == request.isActive);

        query = ApplySort(query, request.sortBy, request.sortDir);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new LaborRoleDto(
                x.Id,
                x.Name,
                x.Level,
                x.Description,
                x.IsActive,
                x.CreatedAt,
                x.UpdatedAt))
            .ToListAsync(ct);

        return new PagedResult<LaborRoleDto>(items, total, page, pageSize);
    }

    public Task<LaborRole?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.LaborRoles.AsQueryable() : _ctx.LaborRoles.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<LaborRoleDto?> GetDtoByIdAsync(Guid id, CancellationToken ct)
    {
        return _ctx.LaborRoles.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new LaborRoleDto(
                x.Id,
                x.Name,
                x.Level,
                x.Description,
                x.IsActive,
                x.CreatedAt,
                x.UpdatedAt))
            .SingleOrDefaultAsync(ct);
    }

    public Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct)
    {
        return _ctx.LaborRoles.AnyAsync(x => x.Name == name && (exceptId == null || x.Id != exceptId), ct);
    }

    public async Task<IReadOnlyCollection<ReferenceUsage>> CountUsagesAsync(Guid id, CancellationToken ct)
    {

        var estimateLines = await _ctx.EstimateLines
            .IgnoreQueryFilters()
            .CountAsync(x => x.LaborRoleId == id, ct);

        var rates = await _ctx.RateCardRates
            .IgnoreQueryFilters()
            .CountAsync(x => x.LaborRoleId == id, ct);

        return
        [
            new ReferenceUsage("linhas de estimativa", estimateLines),
            new ReferenceUsage("faixas de preco/hora", rates),
        ];
    }

    public void Remove(LaborRole role)
    {
        _ctx.LaborRoles.Remove(role);
    }

    private static IQueryable<LaborRole> ApplySort(IQueryable<LaborRole> query, string? sortBy, string? sortDir)
    {
        var desc = !string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        return (sortBy ?? "createdAt").Trim().ToLowerInvariant() switch
        {
            "name" => desc ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name),
            "level" => desc ? query.OrderByDescending(x => x.Level) : query.OrderBy(x => x.Level),
            "isactive" => desc ? query.OrderByDescending(x => x.IsActive) : query.OrderBy(x => x.IsActive),
            "updatedat" => desc ? query.OrderByDescending(x => x.UpdatedAt) : query.OrderBy(x => x.UpdatedAt),
            _ => desc ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt)
        };
    }
}
