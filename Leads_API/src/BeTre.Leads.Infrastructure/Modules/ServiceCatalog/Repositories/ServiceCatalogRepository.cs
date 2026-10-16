using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.ServiceCatalog.Dtos;
using BeTre.Leads.Application.Modules.ServiceCatalog.Interfaces;
using BeTre.Leads.Domain.ServiceCatalog;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.ServiceCatalog.Repositories;

public sealed class ServiceCatalogRepository : IServiceCatalogRepository
{
    private readonly LeadsDbContext _ctx;

    public ServiceCatalogRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task AddAsync(ServiceCatalogItem item, CancellationToken ct)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));
        return _ctx.ServiceCatalogItems.AddAsync(item, ct).AsTask();
    }

    public async Task<PagedResult<ServiceCatalogItemDto>> SearchAsync(ServiceCatalogListRequest request, CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);

        var query = _ctx.ServiceCatalogItems.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.query))
        {
            var term = request.query.Trim();
            query = query.Where(x =>
                x.Code.Contains(term) ||
                x.Name.Contains(term) ||
                (x.Description != null && x.Description.Contains(term)) ||
                (x.Tags != null && x.Tags.Contains(term)));
        }

        if (request.category is not null)
            query = query.Where(x => x.Category == request.category);

        if (request.isActive is not null)
            query = query.Where(x => x.IsActive == request.isActive);

        query = ApplySort(query, request.sortBy, request.sortDir);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ServiceCatalogItemDto(
                x.Id,
                x.Code,
                x.Name,
                x.Category,
                x.Description,
                x.DefaultUnit,
                x.IsActive,
                x.Tags,
                x.CreatedAt,
                x.UpdatedAt))
            .ToListAsync(ct);

        return new PagedResult<ServiceCatalogItemDto>(items, total, page, pageSize);
    }

    public Task<ServiceCatalogItem?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.ServiceCatalogItems.AsQueryable() : _ctx.ServiceCatalogItems.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<ServiceCatalogItemDto?> GetDtoByIdAsync(Guid id, CancellationToken ct)
    {
        return _ctx.ServiceCatalogItems.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new ServiceCatalogItemDto(
                x.Id,
                x.Code,
                x.Name,
                x.Category,
                x.Description,
                x.DefaultUnit,
                x.IsActive,
                x.Tags,
                x.CreatedAt,
                x.UpdatedAt))
            .SingleOrDefaultAsync(ct);
    }

    public Task<bool> CodeExistsAsync(string code, Guid? exceptId, CancellationToken ct)
    {
        return _ctx.ServiceCatalogItems.AnyAsync(x => x.Code == code && (exceptId == null || x.Id != exceptId), ct);
    }

    public async Task<IReadOnlyCollection<ReferenceUsage>> CountUsagesAsync(Guid id, CancellationToken ct)
    {

        var proposals = await _ctx.ProposalItems
            .IgnoreQueryFilters()
            .CountAsync(x => x.ServiceCatalogItemId == id, ct);

        return
        [
            new ReferenceUsage("itens de proposta", proposals),
        ];
    }

    public void Remove(ServiceCatalogItem item)
    {
        _ctx.ServiceCatalogItems.Remove(item);
    }

    private static IQueryable<ServiceCatalogItem> ApplySort(IQueryable<ServiceCatalogItem> query, string? sortBy, string? sortDir)
    {
        var desc = !string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        return (sortBy ?? "createdAt").Trim().ToLowerInvariant() switch
        {
            "code" => desc ? query.OrderByDescending(x => x.Code) : query.OrderBy(x => x.Code),
            "name" => desc ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name),
            "category" => desc ? query.OrderByDescending(x => x.Category) : query.OrderBy(x => x.Category),
            "defaultunit" => desc ? query.OrderByDescending(x => x.DefaultUnit) : query.OrderBy(x => x.DefaultUnit),
            "isactive" => desc ? query.OrderByDescending(x => x.IsActive) : query.OrderBy(x => x.IsActive),
            "updatedat" => desc ? query.OrderByDescending(x => x.UpdatedAt) : query.OrderBy(x => x.UpdatedAt),
            _ => desc ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt)
        };
    }
}
