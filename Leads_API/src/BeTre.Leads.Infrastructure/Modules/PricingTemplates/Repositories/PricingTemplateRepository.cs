using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.PricingTemplates.Dtos;
using BeTre.Leads.Application.Modules.PricingTemplates.Interfaces;
using BeTre.Leads.Domain.Pricing;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.PricingTemplates.Repositories;

public sealed class PricingTemplateRepository : IPricingTemplateRepository
{
    private readonly LeadsDbContext _ctx;

    public PricingTemplateRepository(LeadsDbContext ctx) => _ctx = ctx;

    public Task AddAsync(PricingTemplate template, CancellationToken ct) => _ctx.PricingTemplates.AddAsync(template, ct).AsTask();

    public async Task<PagedResult<PricingTemplateDto>> SearchAsync(PricingTemplateListRequest request, CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);
        var query = _ctx.PricingTemplates.AsNoTracking().AsQueryable();

        if (request.isActive is not null)
            query = query.Where(x => x.IsActive == request.isActive);

        if (!string.IsNullOrWhiteSpace(request.query))
        {
            var term = request.query.Trim();
            query = query.Where(x => x.Name.Contains(term) || (x.Description != null && x.Description.Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new PricingTemplateDto(x.Id, x.Name, x.Description, x.Currency, x.DefaultMarkupPercent, x.DefaultDiscountAmount, x.DefaultAdjustmentAmount, x.IsActive, x.CreatedAt, x.UpdatedAt))
            .ToListAsync(ct);

        return new PagedResult<PricingTemplateDto>(items, total, page, pageSize);
    }

    public Task<PricingTemplate?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.PricingTemplates.AsQueryable() : _ctx.PricingTemplates.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<PricingTemplateDto?> GetDtoByIdAsync(Guid id, CancellationToken ct)
    {
        return _ctx.PricingTemplates.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new PricingTemplateDto(x.Id, x.Name, x.Description, x.Currency, x.DefaultMarkupPercent, x.DefaultDiscountAmount, x.DefaultAdjustmentAmount, x.IsActive, x.CreatedAt, x.UpdatedAt))
            .SingleOrDefaultAsync(ct);
    }
}
