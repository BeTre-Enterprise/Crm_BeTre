using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Opportunities.Dtos;
using BeTre.Leads.Application.Modules.Opportunities.Interfaces;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Opportunities.Terms;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Opportunities.Repositories;

public sealed class OpportunityRepository : IOpportunityRepository
{
    private readonly LeadsDbContext _ctx;

    public OpportunityRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task AddAsync(Opportunity opportunity, CancellationToken ct)
    {
        if (opportunity is null) throw new ArgumentNullException(nameof(opportunity));
        return _ctx.Opportunities.AddAsync(opportunity, ct).AsTask();
    }

    public async Task<PagedResult<OpportunityDto>> SearchAsync(OpportunityListRequest request, CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);

        var opportunities = _ctx.Opportunities.AsNoTracking().AsQueryable();

        if (request.status is not null)
            opportunities = opportunities.Where(x => x.Status == request.status);

        if (request.stageId is not null)
            opportunities = opportunities.Where(x => x.StageId == request.stageId);

        if (request.companyId is not null)
            opportunities = opportunities.Where(x => x.CompanyId == request.companyId);

        if (request.primaryContactId is not null)
            opportunities = opportunities.Where(x => x.PrimaryContactId == request.primaryContactId);

        if (request.ownerId is not null)
            opportunities = opportunities.Where(x => x.OwnerUserId == request.ownerId);

        if (request.categoryId is not null)
            opportunities = opportunities.Where(x => x.CategoryId == request.categoryId);

        if (request.from is not null)
            opportunities = opportunities.Where(x => x.CreatedAt >= request.from);

        if (request.to is not null)
            opportunities = opportunities.Where(x => x.CreatedAt <= request.to);

        var today = DateTime.UtcNow.Date;

        if (request.stalled == true)
        {
            opportunities = opportunities.Where(x =>
                x.Status == OpportunityStatus.Open &&
                _ctx.OpportunityStages.Any(s =>
                    s.Id == x.StageId &&
                    s.AttentionDays != null &&
                    (x.EnteredCurrentStageAt ?? x.CreatedAt) < today.AddDays(-s.AttentionDays.Value)));
        }

        if (request.withoutNextActivity == true)
        {
            opportunities = opportunities.Where(x =>
                x.Status == OpportunityStatus.Open &&
                !_ctx.Activities.Any(a =>
                    a.OpportunityId == x.Id &&
                    a.Status == ActivityStatus.Open &&
                    a.DueAt != null));
        }

        if (request.closeDateOverdue == true)
        {
            opportunities = opportunities.Where(x =>
                x.Status == OpportunityStatus.Open &&
                x.ExpectedCloseDate != null &&
                x.ExpectedCloseDate < today);
        }

        if (request.minDaysInStage is { } minDays)
        {
            var threshold = today.AddDays(-minDays);
            opportunities = opportunities.Where(x => (x.EnteredCurrentStageAt ?? x.CreatedAt) <= threshold);
        }

        if (!string.IsNullOrWhiteSpace(request.query))
        {
            var term = request.query.Trim();
            opportunities = opportunities.Where(x =>
                x.Title.Contains(term) ||
                _ctx.Companies.Any(c => c.Id == x.CompanyId && c.Name.Contains(term)) ||
                _ctx.Contacts.Any(c => x.PrimaryContactId == c.Id && c.Name.Contains(term)));
        }

        var query = QueryRows(opportunities, request.sortBy, request.sortDir);

        var total = await opportunities.CountAsync(ct);
        var rows = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<OpportunityDto>(rows.Select(MapRow).ToList(), total, page, pageSize);
    }

    public async Task<OpportunityBoardDto> GetBoardAsync(
        OpportunityBoardRequest request,
        OwnershipScope scope,
        Guid userId,
        CancellationToken ct)
    {
        var stages = await _ctx.OpportunityStages
            .AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .Select(x => new { x.Id, x.Name, x.Description, x.SortOrder, x.AttentionDays })
            .ToListAsync(ct);

        var filtered = ApplyBoardFilters(request, scope, userId);

        var byStage = await filtered
            .GroupBy(x => x.StageId)
            .Select(g => new
            {
                StageId = g.Key,
                Count = g.Count(),
                ExpectedValueTotal = g.Sum(x => x.ExpectedValue ?? 0m),
                WeightedValueTotal = g.Sum(x => (x.ExpectedValue ?? 0m) * (x.Probability ?? 0m)),
                ProbabilitySum = g.Sum(x => x.Probability ?? 0m),
                ProbabilityCount = g.Count(x => x.Probability != null)
            })
            .ToDictionaryAsync(x => x.StageId, ct);

        var today = DateTime.UtcNow.Date;

        var stalledByStage = await filtered
            .Where(x => x.Status == OpportunityStatus.Open &&
                _ctx.OpportunityStages.Any(st =>
                    st.Id == x.StageId &&
                    st.AttentionDays != null &&
                    (x.EnteredCurrentStageAt ?? x.CreatedAt) < today.AddDays(-st.AttentionDays.Value)))
            .GroupBy(x => x.StageId)
            .Select(g => new { StageId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.StageId, x => x.Count, ct);

        var withoutNextStepByStage = await filtered
            .Where(x => x.Status == OpportunityStatus.Open &&
                !_ctx.Activities.Any(a =>
                    a.OpportunityId == x.Id && a.Status == ActivityStatus.Open && a.DueAt != null))
            .GroupBy(x => x.StageId)
            .Select(g => new { StageId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.StageId, x => x.Count, ct);

        var termSummaries = await SummarizeTermsAsync(filtered, ct);

        var byOwner = await filtered
            .GroupBy(x => x.OwnerUserId)
            .Select(g => new
            {
                Id = g.Key,
                Count = g.Count(),
                ExpectedValueTotal = g.Sum(x => x.ExpectedValue ?? 0m),
                WeightedValueTotal = g.Sum(x => (x.ExpectedValue ?? 0m) * (x.Probability ?? 0m))
            })
            .ToListAsync(ct);

        var byCategory = await filtered
            .GroupBy(x => x.CategoryId)
            .Select(g => new
            {
                Id = g.Key,
                Count = g.Count(),
                ExpectedValueTotal = g.Sum(x => x.ExpectedValue ?? 0m),
                WeightedValueTotal = g.Sum(x => (x.ExpectedValue ?? 0m) * (x.Probability ?? 0m))
            })
            .ToListAsync(ct);

        var ownerNames = await _ctx.Users.AsNoTracking()
            .Where(x => byOwner.Select(o => o.Id).Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name, ct);

        var categoryNames = await _ctx.OpportunityCategories.AsNoTracking()
            .Where(x => byCategory.Select(c => c.Id).Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name, ct);

        var columnLimit = request.columnLimit is > 0 and <= 200 ? request.columnLimit : 25;
        var columns = new List<OpportunityBoardColumnDto>(stages.Count);

        foreach (var stage in stages)
        {
            var stageItems = await BoardItemsAsync(filtered, stage.Id, stage.AttentionDays, request, columnLimit, ct);

            byStage.TryGetValue(stage.Id, out var aggregate);
            var terms = termSummaries.TryGetValue(stage.Id, out var found)
                ? found
                : TermTotals.Empty;

            var metrics = new OpportunityBoardMetricsDto(
                Count: aggregate?.Count ?? 0,
                ExpectedValueTotal: Money(aggregate?.ExpectedValueTotal ?? 0m),
                AverageProbability: aggregate is { ProbabilityCount: > 0 }
                    ? aggregate.ProbabilitySum / aggregate.ProbabilityCount
                    : null,
                WeightedValueTotal: Money(aggregate?.WeightedValueTotal ?? 0m),
                MrrTotal: terms.Mrr,
                ArrTotal: terms.Arr,
                TcvTotal: terms.Tcv,
                IndeterminateTcvCount: terms.IndeterminateCount,
                StalledCount: stalledByStage.TryGetValue(stage.Id, out var stalled) ? stalled : 0,
                WithoutNextStepCount: withoutNextStepByStage.TryGetValue(stage.Id, out var noStep) ? noStep : 0);

            columns.Add(new OpportunityBoardColumnDto(
                stage.Id,
                stage.Name,
                stage.Description,
                stage.SortOrder,
                metrics,
                stageItems,
                metrics.Count));
        }

        var summary = new OpportunityBoardSummaryDto(
            TotalCount: columns.Sum(x => x.Metrics.Count),
            ExpectedValueTotal: Money(columns.Sum(x => x.Metrics.ExpectedValueTotal)),
            WeightedValueTotal: Money(columns.Sum(x => x.Metrics.WeightedValueTotal)),
            MrrTotal: Money(columns.Sum(x => x.Metrics.MrrTotal)),
            ArrTotal: Money(columns.Sum(x => x.Metrics.ArrTotal)),
            TcvTotal: Money(columns.Sum(x => x.Metrics.TcvTotal)),
            IndeterminateTcvCount: columns.Sum(x => x.Metrics.IndeterminateTcvCount),
            StalledCount: columns.Sum(x => x.Metrics.StalledCount),
            WithoutNextStepCount: columns.Sum(x => x.Metrics.WithoutNextStepCount),
            ByOwner: byOwner
                .Select(x => new OpportunityBoardBreakdownDto(
                    x.Id,
                    x.Id is { } ownerId && ownerNames.TryGetValue(ownerId, out var name) ? name : null,
                    x.Count,
                    Money(x.ExpectedValueTotal),
                    Money(x.WeightedValueTotal)))
                .OrderByDescending(x => x.WeightedValueTotal)
                .ToList(),
            ByCategory: byCategory
                .Select(x => new OpportunityBoardBreakdownDto(
                    x.Id,
                    x.Id is { } categoryId && categoryNames.TryGetValue(categoryId, out var name) ? name : null,
                    x.Count,
                    Money(x.ExpectedValueTotal),
                    Money(x.WeightedValueTotal)))
                .OrderByDescending(x => x.WeightedValueTotal)
                .ToList());

        return new OpportunityBoardDto(columns, summary);
    }

    private IQueryable<Opportunity> ApplyBoardFilters(
        OpportunityBoardRequest request,
        OwnershipScope scope,
        Guid userId)
    {

        var opportunities = _ctx.Opportunities.AsNoTracking()
            .Where(x => x.Status == OpportunityStatus.Open);

        if (scope == OwnershipScope.Mine)
            opportunities = opportunities.Where(x => x.OwnerUserId == userId);
        else if (scope != OwnershipScope.All)
            opportunities = opportunities.Where(x => false);

        if (request.mine)
            opportunities = opportunities.Where(x => x.OwnerUserId == userId);

        if (request.ownerId is not null)
            opportunities = opportunities.Where(x => x.OwnerUserId == request.ownerId);

        if (request.categoryId is not null)
            opportunities = opportunities.Where(x => x.CategoryId == request.categoryId);

        if (request.sourceId is not null)
            opportunities = opportunities.Where(x => x.SourceId == request.sourceId);

        if (request.companyId is not null)
            opportunities = opportunities.Where(x => x.CompanyId == request.companyId);

        if (request.closeDateFrom is not null)
            opportunities = opportunities.Where(x => x.ExpectedCloseDate >= request.closeDateFrom);

        if (request.closeDateTo is not null)
            opportunities = opportunities.Where(x => x.ExpectedCloseDate <= request.closeDateTo);

        var today = DateTime.UtcNow.Date;

        if (request.stalled == true)
        {
            opportunities = opportunities.Where(x =>
                _ctx.OpportunityStages.Any(s =>
                    s.Id == x.StageId &&
                    s.AttentionDays != null &&
                    (x.EnteredCurrentStageAt ?? x.CreatedAt) < today.AddDays(-s.AttentionDays.Value)));
        }

        if (request.withoutNextActivity == true)
        {
            opportunities = opportunities.Where(x =>
                !_ctx.Activities.Any(a =>
                    a.OpportunityId == x.Id && a.Status == ActivityStatus.Open && a.DueAt != null));
        }

        if (request.closeDateOverdue == true)
            opportunities = opportunities.Where(x => x.ExpectedCloseDate != null && x.ExpectedCloseDate < today);

        if (request.minDaysInStage is { } minDays)
        {
            var threshold = today.AddDays(-minDays);
            opportunities = opportunities.Where(x => (x.EnteredCurrentStageAt ?? x.CreatedAt) <= threshold);
        }

        if (!string.IsNullOrWhiteSpace(request.query))
        {
            var term = request.query.Trim();
            opportunities = opportunities.Where(x =>
                x.Title.Contains(term) ||
                _ctx.Companies.Any(c => c.Id == x.CompanyId && c.Name.Contains(term)));
        }

        return opportunities;
    }

    private async Task<List<OpportunityBoardItemDto>> BoardItemsAsync(
        IQueryable<Opportunity> filtered,
        Guid stageId,
        int? attentionDays,
        OpportunityBoardRequest request,
        int columnLimit,
        CancellationToken ct)
    {
        var column = filtered.Where(x => x.StageId == stageId);
        var desc = !string.Equals(request.sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        column = (request.sortBy ?? "updatedAt").Trim().ToLowerInvariant() switch
        {
            "closedate" or "expectedclosedate" => desc
                ? column.OrderByDescending(x => x.ExpectedCloseDate)
                : column.OrderBy(x => x.ExpectedCloseDate),
            "value" or "expectedvalue" => desc
                ? column.OrderByDescending(x => x.ExpectedValue)
                : column.OrderBy(x => x.ExpectedValue),

            "aging" or "daysinstage" => desc
                ? column.OrderBy(x => x.EnteredCurrentStageAt ?? x.CreatedAt)
                : column.OrderByDescending(x => x.EnteredCurrentStageAt ?? x.CreatedAt),
            "probability" => desc
                ? column.OrderByDescending(x => x.Probability)
                : column.OrderBy(x => x.Probability),
            _ => desc
                ? column.OrderByDescending(x => x.UpdatedAt).ThenByDescending(x => x.CreatedAt)
                : column.OrderBy(x => x.UpdatedAt).ThenBy(x => x.CreatedAt)
        };

        var rows = await (
            from opportunity in column.Take(columnLimit)
            join company in _ctx.Companies.AsNoTracking() on opportunity.CompanyId equals company.Id
            join user in _ctx.Users.AsNoTracking() on opportunity.OwnerUserId equals user.Id into users
            from user in users.DefaultIfEmpty()
            join category in _ctx.OpportunityCategories.AsNoTracking() on opportunity.CategoryId equals category.Id into categories
            from category in categories.DefaultIfEmpty()
            select new
            {
                Opportunity = opportunity,
                CompanyName = company.Name,
                OwnerName = user == null ? null : user.Name,
                CategoryName = category == null ? null : category.Name,
                HasOpenDatedActivity = _ctx.Activities.Any(a =>
                    a.OpportunityId == opportunity.Id && a.Status == ActivityStatus.Open && a.DueAt != null)
            }).ToListAsync(ct);

        var now = DateTime.UtcNow;

        return rows.Select(x =>
        {
            var daysInStage = OpportunityAging.DaysInStage(
                x.Opportunity.EnteredCurrentStageAt, x.Opportunity.CreatedAt, now);

            return new OpportunityBoardItemDto(
                x.Opportunity.Id,
                x.Opportunity.Title,
                x.Opportunity.StageId,
                x.Opportunity.CompanyId,
                x.CompanyName,
                x.Opportunity.OwnerUserId,
                x.OwnerName,
                x.Opportunity.CategoryId,
                x.CategoryName,
                x.Opportunity.Status,
                x.Opportunity.ExpectedValue,
                x.Opportunity.RevenueRecurrence,
                x.Opportunity.Probability,
                x.Opportunity.ExpectedCloseDate,
                x.Opportunity.UpdatedAt,
                daysInStage,
                OpportunityAging.IsStalled(x.Opportunity.Status, daysInStage, attentionDays),
                OpportunityAging.HasNoNextStep(x.Opportunity.Status, x.HasOpenDatedActivity ? now : null));
        }).ToList();
    }

    private async Task<Dictionary<Guid, TermTotals>> SummarizeTermsAsync(
        IQueryable<Opportunity> filtered,
        CancellationToken ct)
    {
        var rows = await (
            from term in _ctx.OpportunityTerms.AsNoTracking()
            join opportunity in filtered on term.OpportunityId equals opportunity.Id
            select new { opportunity.StageId, opportunity.Probability, Term = term })
            .ToListAsync(ct);

        var totals = new Dictionary<Guid, TermTotals>();

        foreach (var deal in rows.GroupBy(x => new { x.Term.OpportunityId, x.StageId, x.Probability }))
        {
            var summary = OpportunityCommercialMetrics.Summarize(
                deal.Select(x => x.Term).ToList(),
                deal.Key.Probability);

            var current = totals.TryGetValue(deal.Key.StageId, out var found) ? found : TermTotals.Empty;

            totals[deal.Key.StageId] = current with
            {
                Mrr = current.Mrr + summary.Mrr,
                Arr = current.Arr + summary.Arr,
                Tcv = current.Tcv + (summary.Tcv ?? 0m),
                IndeterminateCount = current.IndeterminateCount + (summary.IsTcvIndeterminate ? 1 : 0)
            };
        }

        return totals;
    }

    private readonly record struct TermTotals(decimal Mrr, decimal Arr, decimal Tcv, int IndeterminateCount)
    {
        public static readonly TermTotals Empty = new(0m, 0m, 0m, 0);
    }

    private static decimal Money(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    public async Task<IReadOnlyCollection<OpportunityStageHistoryDto>> GetStageHistoryAsync(Guid opportunityId, CancellationToken ct)
    {
        return await (
            from history in _ctx.OpportunityStageHistory.AsNoTracking()
            join toStage in _ctx.OpportunityStages.AsNoTracking() on history.ToStageId equals toStage.Id
            join fromStage in _ctx.OpportunityStages.AsNoTracking() on history.FromStageId equals fromStage.Id into fromStages
            from fromStage in fromStages.DefaultIfEmpty()
            join user in _ctx.Users.AsNoTracking() on history.ChangedByUserId equals user.Id into users
            from user in users.DefaultIfEmpty()
            where history.OpportunityId == opportunityId
            orderby history.ChangedAt descending
            select new OpportunityStageHistoryDto(
                history.Id,
                history.ChangedAt,
                history.ChangedByUserId,
                user == null ? null : user.Name,
                user == null ? null : user.Email,
                history.FromStageId,
                fromStage == null ? null : fromStage.Name,
                history.ToStageId,
                toStage.Name,
                history.Reason))
            .ToListAsync(ct);
    }

    public Task<Opportunity?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.Opportunities.AsQueryable() : _ctx.Opportunities.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<OpportunityDto?> GetDtoByIdAsync(Guid id, CancellationToken ct)
    {
        var row = await QueryRows(_ctx.Opportunities.AsNoTracking().Where(x => x.Id == id))
            .SingleOrDefaultAsync(ct);

        return row is null ? null : MapRow(row);
    }

    public Task AddStageHistoryAsync(OpportunityStageHistory history, CancellationToken ct)
    {
        if (history is null) throw new ArgumentNullException(nameof(history));
        return _ctx.OpportunityStageHistory.AddAsync(history, ct).AsTask();
    }

    public Task<bool> CompanyExistsAsync(Guid companyId, CancellationToken ct)
    {
        return _ctx.Companies.AnyAsync(x => x.Id == companyId, ct);
    }

    public Task<bool> ContactBelongsToCompanyAsync(Guid contactId, Guid companyId, CancellationToken ct)
    {
        return _ctx.Contacts.AnyAsync(x => x.Id == contactId && x.CompanyId == companyId, ct);
    }

    public Task<bool> UserExistsAsync(Guid userId, CancellationToken ct)
    {
        return _ctx.Users.AnyAsync(x => x.Id == userId && x.IsActive, ct);
    }

    public Task<bool> CategoryExistsAsync(Guid categoryId, CancellationToken ct)
    {
        return _ctx.OpportunityCategories.AnyAsync(x => x.Id == categoryId && x.IsActive, ct);
    }

    private sealed record OpportunityRow(
        Opportunity Opportunity,
        string? CompanyName,
        string? StageName,
        string? PrimaryContactName,
        string? CategoryName,
        int? StageAttentionDays,
        int StakeholderCount,
        bool HasOpenDatedActivity);

    private IQueryable<OpportunityRow> QueryRows(
        IQueryable<Opportunity> opportunities,
        string? sortBy = null,
        string? sortDir = null)
    {
        var query =
            from opportunity in opportunities
            join company in _ctx.Companies.AsNoTracking() on opportunity.CompanyId equals company.Id
            join stage in _ctx.OpportunityStages.AsNoTracking() on opportunity.StageId equals stage.Id
            join contact in _ctx.Contacts.AsNoTracking() on opportunity.PrimaryContactId equals contact.Id into contacts
            from contact in contacts.DefaultIfEmpty()
            join category in _ctx.OpportunityCategories.AsNoTracking() on opportunity.CategoryId equals category.Id into categories
            from category in categories.DefaultIfEmpty()
            select new
            {
                Opportunity = opportunity,
                CompanyName = company.Name,
                StageName = stage.Name,
                PrimaryContactName = contact == null ? null : contact.Name,
                CategoryName = category == null ? null : category.Name,
                StageAttentionDays = stage.AttentionDays
            };

        var desc = !string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        query = (sortBy ?? "createdAt").Trim().ToLowerInvariant() switch
        {
            "title" => desc ? query.OrderByDescending(x => x.Opportunity.Title) : query.OrderBy(x => x.Opportunity.Title),
            "company" or "companyname" => desc ? query.OrderByDescending(x => x.CompanyName) : query.OrderBy(x => x.CompanyName),
            "stage" or "stagename" => desc ? query.OrderByDescending(x => x.StageName) : query.OrderBy(x => x.StageName),
            "status" => desc ? query.OrderByDescending(x => x.Opportunity.Status) : query.OrderBy(x => x.Opportunity.Status),
            "expectedvalue" => desc ? query.OrderByDescending(x => x.Opportunity.ExpectedValue) : query.OrderBy(x => x.Opportunity.ExpectedValue),
            "probability" => desc ? query.OrderByDescending(x => x.Opportunity.Probability) : query.OrderBy(x => x.Opportunity.Probability),
            "expectedclosedate" => desc ? query.OrderByDescending(x => x.Opportunity.ExpectedCloseDate) : query.OrderBy(x => x.Opportunity.ExpectedCloseDate),
            "updatedat" => desc ? query.OrderByDescending(x => x.Opportunity.UpdatedAt) : query.OrderBy(x => x.Opportunity.UpdatedAt),
            _ => desc ? query.OrderByDescending(x => x.Opportunity.CreatedAt) : query.OrderBy(x => x.Opportunity.CreatedAt)
        };

        return query.Select(x => new OpportunityRow(
            x.Opportunity,
            x.CompanyName,
            x.StageName,
            x.PrimaryContactName,
            x.CategoryName,
            x.StageAttentionDays,
            _ctx.OpportunityStakeholders.Count(s => s.OpportunityId == x.Opportunity.Id),
            _ctx.Activities.Any(a =>
                a.OpportunityId == x.Opportunity.Id &&
                a.Status == ActivityStatus.Open &&
                a.DueAt != null)));
    }

    private static OpportunityDto MapRow(OpportunityRow row)
    {
        var now = DateTime.UtcNow;
        var daysInStage = OpportunityAging.DaysInStage(
            row.Opportunity.EnteredCurrentStageAt, row.Opportunity.CreatedAt, now);

        return new OpportunityDto(
            row.Opportunity.Id,
            row.Opportunity.Title,
            row.Opportunity.CompanyId,
            row.CompanyName,
            row.Opportunity.PrimaryContactId,
            row.PrimaryContactName,
            row.StakeholderCount,
            daysInStage,
            OpportunityAging.IsStalled(row.Opportunity.Status, daysInStage, row.StageAttentionDays),

            OpportunityAging.HasNoNextStep(row.Opportunity.Status, row.HasOpenDatedActivity ? now : null),

            row.Opportunity.OwnerUserId,
            row.Opportunity.CategoryId,
            row.CategoryName,
            row.Opportunity.StageId,
            row.StageName,
            row.Opportunity.Status,
            row.Opportunity.ExpectedValue,
            row.Opportunity.RevenueRecurrence,
            row.Opportunity.Probability,
            row.Opportunity.ExpectedCloseDate,
            row.Opportunity.WonAt,
            row.Opportunity.LostAt,
            row.Opportunity.LostReason,
            row.Opportunity.LossReasonId,
            row.Opportunity.SourceId,
            row.Opportunity.ConvertedFromLeadId,
            row.Opportunity.CreatedAt,
            row.Opportunity.UpdatedAt,
            row.Opportunity.RowVersion);
    }
}
