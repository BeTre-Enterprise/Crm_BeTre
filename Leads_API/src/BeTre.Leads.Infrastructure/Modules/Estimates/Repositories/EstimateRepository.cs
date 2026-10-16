using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Estimates.Dtos;
using BeTre.Leads.Application.Modules.Estimates.Interfaces;
using BeTre.Leads.Domain.Estimates;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Estimates.Repositories;

public sealed class EstimateRepository : IEstimateRepository
{
    private readonly LeadsDbContext _ctx;

    public EstimateRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task AddAsync(Estimate estimate, CancellationToken ct)
    {
        if (estimate is null) throw new ArgumentNullException(nameof(estimate));
        return _ctx.Estimates.AddAsync(estimate, ct).AsTask();
    }

    public async Task<PagedResult<EstimateDto>> SearchAsync(EstimateListRequest request, CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);

        var estimates = _ctx.Estimates.AsNoTracking().AsQueryable();

        if (request.opportunityId is not null)
            estimates = estimates.Where(x => x.OpportunityId == request.opportunityId);

        if (request.status is not null)
            estimates = estimates.Where(x => x.Status == request.status);

        var query = ApplySort(estimates, request.sortBy, request.sortDir)
            .Select(x => new EstimateDto(
                x.Id,
                x.OpportunityId,
                x.Version,
                x.Status,
                x.ValidUntil,
                x.Notes,
                x.TotalHours,
                x.TotalCost,
                x.Currency,
                x.MarkupPercent,
                x.GrossPrice,
                x.DiscountAmount,
                x.AdjustmentAmount,
                x.FinalPrice,
                x.TotalPrice,
                x.CreatedAt,
                x.UpdatedAt,
                x.RowVersion));

        var total = await estimates.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<EstimateDto>(items, total, page, pageSize);
    }

    public Task<Estimate?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.Estimates.AsQueryable() : _ctx.Estimates.AsNoTracking();
        return query
            .Include(x => x.Lines)
            .Include(x => x.Assumptions)
            .Include(x => x.OutOfScope)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<EstimateDetailsDto?> GetDetailsByIdAsync(Guid id, CancellationToken ct)
    {
        var estimate = await _ctx.Estimates.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, ct);

        if (estimate is null)
            return null;

        var lines = await (
            from line in _ctx.EstimateLines.AsNoTracking()
            join role in _ctx.LaborRoles.AsNoTracking() on line.LaborRoleId equals role.Id into roles
            from role in roles.DefaultIfEmpty()
            where line.EstimateId == id
            orderby line.SortOrder, line.Id
            select new EstimateLineDto(
                line.Id,
                line.LaborRoleId,
                line.LaborRoleName ?? (role != null ? role.Name : null),
                line.LaborRoleLevel ?? (role != null ? role.Level : null),
                line.Description,
                line.Hours,
                line.HourlyRateSnapshot,
                line.LineTotal))
            .ToListAsync(ct);

        var assumptions = await _ctx.EstimateAssumptions.AsNoTracking()
            .Where(x => x.EstimateId == id)
            .OrderBy(x => x.Id)
            .Select(x => new EstimateAssumptionDto(x.Id, x.Text))
            .ToListAsync(ct);

        var outOfScope = await _ctx.EstimateOutOfScope.AsNoTracking()
            .Where(x => x.EstimateId == id)
            .OrderBy(x => x.Id)
            .Select(x => new EstimateOutOfScopeDto(x.Id, x.Text))
            .ToListAsync(ct);

        return new EstimateDetailsDto(
            estimate.Id,
            estimate.OpportunityId,
            estimate.Version,
            estimate.Status,
            estimate.ValidUntil,
            estimate.Notes,
            estimate.TotalHours,
            estimate.TotalCost,
            estimate.Currency,
            estimate.MarkupPercent,
            estimate.GrossPrice,
            estimate.DiscountAmount,
            estimate.AdjustmentAmount,
            estimate.FinalPrice,
            estimate.TotalPrice,
            estimate.CreatedAt,
            estimate.UpdatedAt,
            estimate.RowVersion,
            lines,
            assumptions,
            outOfScope);
    }

    public async Task<int> GetNextVersionAsync(Guid opportunityId, CancellationToken ct)
    {
        var current = await _ctx.Estimates.AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId)
            .Select(x => (int?)x.Version)
            .MaxAsync(ct);

        return (current ?? 0) + 1;
    }

    public Task<bool> OpportunityExistsAsync(Guid opportunityId, CancellationToken ct)
    {
        return _ctx.Opportunities.AnyAsync(x => x.Id == opportunityId, ct);
    }

    public async Task<(Guid? CompanyId, Guid? ContactId)> GetOpportunityContextAsync(Guid opportunityId, CancellationToken ct)
    {
        var context = await _ctx.Opportunities
            .AsNoTracking()
            .Where(x => x.Id == opportunityId)
            .Select(x => new { x.CompanyId, ContactId = x.PrimaryContactId })
            .SingleOrDefaultAsync(ct);

        return (context?.CompanyId, context?.ContactId);
    }

    public async Task<IReadOnlyCollection<Guid>> GetUnavailableLaborRoleIdsAsync(
        IReadOnlyCollection<Guid> laborRoleIds,
        CancellationToken ct)
    {
        if (laborRoleIds.Count == 0)
            return [];

        var wanted = laborRoleIds.Distinct().ToArray();

        var available = await _ctx.LaborRoles.AsNoTracking()
            .Where(x => wanted.Contains(x.Id) && x.IsActive)
            .Select(x => x.Id)
            .ToListAsync(ct);

        return wanted.Except(available).ToArray();
    }

    public void RemoveChildren(Estimate estimate)
    {
        _ctx.EstimateLines.RemoveRange(estimate.Lines);
        _ctx.EstimateAssumptions.RemoveRange(estimate.Assumptions);
        _ctx.EstimateOutOfScope.RemoveRange(estimate.OutOfScope);
    }

    public void ClearTracking()
    {
        _ctx.ChangeTracker.Clear();
    }

    public void MarkChildrenAdded(Estimate estimate)
    {
        foreach (var line in estimate.Lines)
            _ctx.Entry(line).State = EntityState.Added;

        foreach (var assumption in estimate.Assumptions)
            _ctx.Entry(assumption).State = EntityState.Added;

        foreach (var item in estimate.OutOfScope)
            _ctx.Entry(item).State = EntityState.Added;
    }

    private static IQueryable<Estimate> ApplySort(IQueryable<Estimate> query, string? sortBy, string? sortDir)
    {
        var desc = !string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        return (sortBy ?? "createdAt").Trim().ToLowerInvariant() switch
        {
            "version" => desc ? query.OrderByDescending(x => x.Version) : query.OrderBy(x => x.Version),
            "status" => desc ? query.OrderByDescending(x => x.Status) : query.OrderBy(x => x.Status),
            "totalhours" => desc ? query.OrderByDescending(x => x.TotalHours) : query.OrderBy(x => x.TotalHours),
            "totalcost" => desc ? query.OrderByDescending(x => x.TotalCost) : query.OrderBy(x => x.TotalCost),
            "totalprice" => desc ? query.OrderByDescending(x => x.TotalPrice) : query.OrderBy(x => x.TotalPrice),
            "updatedat" => desc ? query.OrderByDescending(x => x.UpdatedAt) : query.OrderBy(x => x.UpdatedAt),
            _ => desc ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt)
        };
    }
}
