using BeTre.Leads.Application.Common.Time;
using BeTre.Leads.Application.Modules.Analytics.Dtos;
using BeTre.Leads.Application.Modules.Analytics.Interfaces;
using BeTre.Leads.Domain.Analytics;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Opportunities.Terms;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Analytics;

public sealed class CommercialAnalyticsService : ICommercialAnalyticsService
{
    private readonly LeadsDbContext _db;

    public CommercialAnalyticsService(LeadsDbContext db)
    {
        _db = db;
    }

    public async Task<PipelineAnalyticsDto> GetPipelineAsync(
        AnalyticsQueryRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var window = Window.From(request);
        var open = Filtered(request).Where(x => x.Status == OpportunityStatus.Open);

        var openRows = await open
            .Select(x => new
            {
                x.Id,
                x.StageId,
                x.OwnerUserId,
                x.SourceId,
                x.CategoryId,
                x.ExpectedValue,
                x.Probability
            })
            .ToListAsync(ct);

        var termsByOpportunity = await
            (from term in _db.OpportunityTerms.AsNoTracking()
             join opportunity in open on term.OpportunityId equals opportunity.Id
             select term)
            .ToListAsync(ct);

        var grouped = termsByOpportunity
            .GroupBy(term => term.OpportunityId)
            .ToDictionary(group => group.Key, group => (IReadOnlyCollection<OpportunityTerm>)group.ToList());

        decimal mrr = 0m, arr = 0m, tcv = 0m;
        var tcvIndeterminate = 0;
        decimal? weighted = null;

        foreach (var row in openRows)
        {
            var terms = grouped.TryGetValue(row.Id, out var found) ? found : [];
            var summary = OpportunityCommercialMetrics.Summarize(terms, row.Probability);

            mrr += summary.Mrr;
            arr += summary.Arr;

            if (summary.Tcv is { } value) tcv += value;
            else tcvIndeterminate++;

            if (summary.WeightedTcv is { } weightedValue)
                weighted = (weighted ?? 0m) + weightedValue;
            else if (row.Probability is { } probability && row.ExpectedValue is { } expected)
                weighted = (weighted ?? 0m) + Round(expected * probability);
        }

        var stages = await StageThroughputAsync(request, window, openRows
            .GroupBy(row => row.StageId)
            .ToDictionary(
                group => group.Key,
                group => (Count: group.Count(), Value: group.Sum(row => row.ExpectedValue ?? 0m))), ct);

        var from = request.From;
        var to = request.To;

        var wonValues = await Filtered(request)
            .Where(x => x.Status == OpportunityStatus.Won)
            .Where(x => x.WonAt != null)
            .Where(x => from == null || x.WonAt >= from)
            .Where(x => to == null || x.WonAt <= to)
            .Select(x => x.ExpectedValue)
            .ToListAsync(ct);

        return new PipelineAnalyticsDto(
            DateTime.UtcNow,
            request.From,
            request.To,
            window.TimeZoneId,
            openRows.Count,
            Round(openRows.Sum(row => row.ExpectedValue ?? 0m)),
            weighted is null ? null : Round(weighted.Value),
            CommercialMetrics.AverageTicket(wonValues),
            Round(mrr),
            Round(arr),
            tcvIndeterminate == openRows.Count && openRows.Count > 0 ? null : Round(tcv),
            tcvIndeterminate,
            stages,
            await SliceBySourceAsync(openRows.Select(r => (r.SourceId, r.ExpectedValue)), ct),
            await SliceByOwnerAsync(openRows.Select(r => (r.OwnerUserId, r.ExpectedValue)), ct),
            await SliceByCategoryAsync(openRows.Select(r => (r.CategoryId, r.ExpectedValue)), ct));
    }

    public async Task<ConversionAnalyticsDto> GetConversionAsync(
        AnalyticsQueryRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var window = Window.From(request);

        var closed = await Filtered(request)
            .Where(x => x.Status != OpportunityStatus.Open)
            .Select(x => new
            {
                x.CreatedAt,
                x.WonAt,
                x.LostAt,
                x.Status,
                x.ExpectedValue,
                x.LossReasonId
            })
            .ToListAsync(ct);

        var inPeriod = closed
            .Where(x => window.Contains(x.Status == OpportunityStatus.Won ? x.WonAt : x.LostAt))
            .ToList();

        var deals = inPeriod
            .Where(x => (x.Status == OpportunityStatus.Won ? x.WonAt : x.LostAt) is not null)
            .Select(x => new ClosedDeal(
                x.CreatedAt,
                (x.Status == OpportunityStatus.Won ? x.WonAt : x.LostAt)!.Value,
                x.Status == OpportunityStatus.Won))
            .ToList();

        var leadsInPeriod = _db.Leads.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .Where(x => request.From == null || x.CreatedAt >= request.From)
            .Where(x => request.To == null || x.CreatedAt <= request.To);

        var leadsCreatedCount = await leadsInPeriod.CountAsync(ct);

        var converted = await
            (from opportunity in _db.Opportunities.AsNoTracking().Where(x => !x.IsDeleted)
             join lead in leadsInPeriod on opportunity.ConvertedFromLeadId equals lead.Id
             select opportunity.Id)
            .CountAsync(ct);

        return new ConversionAnalyticsDto(
            DateTime.UtcNow,
            request.From,
            request.To,
            window.TimeZoneId,
            deals.Count(deal => deal.Won),
            deals.Count(deal => !deal.Won),
            Round(inPeriod.Where(x => x.Status == OpportunityStatus.Won).Sum(x => x.ExpectedValue ?? 0m)),
            ToDto(CommercialMetrics.WinRate(deals)),
            ToDto(CommercialMetrics.LossRate(deals)),

            ToDto(new CommercialRate(converted, leadsCreatedCount)),
            ToDto(CommercialMetrics.SalesCycle(deals)),
            await LossReasonSlicesAsync(inPeriod.Select(x => x.LossReasonId), ct),
            await DisqualificationSlicesAsync(window, ct),
            await StalledCountAsync(request, ct),
            await ProposalsPendingAsync(ct),
            await ProposalsExpiredAsync(ct));
    }

    private async Task<IReadOnlyCollection<StageThroughputDto>> StageThroughputAsync(
        AnalyticsQueryRequest request,
        Window window,
        IReadOnlyDictionary<Guid, (int Count, decimal Value)> openByStage,
        CancellationToken ct)
    {
        var stages = await _db.OpportunityStages.AsNoTracking()
            .OrderBy(stage => stage.SortOrder)
            .Select(stage => new { stage.Id, stage.Name, stage.SortOrder })
            .ToListAsync(ct);

        var scoped = await Filtered(request)
            .Select(x => new { x.Id, x.CreatedAt })
            .ToListAsync(ct);

        var history = await
            (from entry in _db.OpportunityStageHistory.AsNoTracking()
             join opportunity in Filtered(request) on entry.OpportunityId equals opportunity.Id
             select entry)
            .OrderBy(entry => entry.OpportunityId)
            .ThenBy(entry => entry.ChangedAt)
            .Select(entry => new
            {
                entry.OpportunityId,
                entry.FromStageId,
                entry.ToStageId,
                entry.ChangedAt
            })
            .ToListAsync(ct);

        var visits = new List<StageVisit>();
        var entered = scoped.ToDictionary(x => x.Id, x => x.CreatedAt);

        foreach (var entry in history)
        {
            if (entry.FromStageId is { } from && entered.TryGetValue(entry.OpportunityId, out var since))
                visits.Add(new StageVisit(from, since, entry.ChangedAt));

            entered[entry.OpportunityId] = entry.ChangedAt;
        }

        var timeInStage = CommercialMetrics.TimeInStage(visits);

        var enteredInPeriod = history
            .Where(entry => window.Contains(entry.ChangedAt))
            .GroupBy(entry => entry.ToStageId)
            .ToDictionary(group => group.Key, group => group.Count());

        var advancedInPeriod = history
            .Where(entry => window.Contains(entry.ChangedAt) && entry.FromStageId is not null)
            .GroupBy(entry => entry.FromStageId!.Value)
            .ToDictionary(group => group.Key, group => group.Count());

        return stages
            .Select(stage =>
            {
                var open = openByStage.TryGetValue(stage.Id, out var found) ? found : (0, 0m);
                var arrived = enteredInPeriod.GetValueOrDefault(stage.Id);
                var left = advancedInPeriod.GetValueOrDefault(stage.Id);

                return new StageThroughputDto(
                    stage.Id,
                    stage.Name,
                    stage.SortOrder,
                    open.Item1,
                    Round(open.Item2),
                    arrived,
                    left,
                    ToDto(new CommercialRate(left, arrived)),
                    ToDto(timeInStage.TryGetValue(stage.Id, out var duration)
                        ? duration
                        : DurationSummary.Empty));
            })
            .ToList();
    }

    private IQueryable<Opportunity> Filtered(AnalyticsQueryRequest request) =>
        _db.Opportunities.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .Where(x => request.OwnerId == null || x.OwnerUserId == request.OwnerId)
            .Where(x => request.SourceId == null || x.SourceId == request.SourceId)
            .Where(x => request.CategoryId == null || x.CategoryId == request.CategoryId);

    private async Task<IReadOnlyCollection<DimensionSliceDto>> SliceBySourceAsync(
        IEnumerable<(Guid? Id, decimal? Value)> rows,
        CancellationToken ct)
    {
        var names = await _db.CommercialSources.AsNoTracking()
            .Select(source => new { source.Id, source.Name })
            .ToDictionaryAsync(x => x.Id, x => x.Name, ct);

        return Slice(rows, id => id is { } key && names.TryGetValue(key, out var name) ? name : "Sem origem");
    }

    private async Task<IReadOnlyCollection<DimensionSliceDto>> SliceByOwnerAsync(
        IEnumerable<(Guid? Id, decimal? Value)> rows,
        CancellationToken ct)
    {
        var names = await _db.Users.AsNoTracking()
            .Select(user => new { user.Id, user.Name })
            .ToDictionaryAsync(x => x.Id, x => x.Name, ct);

        return Slice(rows, id => id is { } key && names.TryGetValue(key, out var name) ? name : "Sem responsável");
    }

    private async Task<IReadOnlyCollection<DimensionSliceDto>> SliceByCategoryAsync(
        IEnumerable<(Guid? Id, decimal? Value)> rows,
        CancellationToken ct)
    {
        var names = await _db.OpportunityCategories.AsNoTracking()
            .Select(category => new { category.Id, category.Name })
            .ToDictionaryAsync(x => x.Id, x => x.Name, ct);

        return Slice(rows, id => id is { } key && names.TryGetValue(key, out var name) ? name : "Sem categoria");
    }

    private async Task<IReadOnlyCollection<DimensionSliceDto>> LossReasonSlicesAsync(
        IEnumerable<Guid?> reasonIds,
        CancellationToken ct)
    {
        var names = await _db.OpportunityLossReasons.AsNoTracking()
            .Select(reason => new { reason.Id, reason.Name })
            .ToDictionaryAsync(x => x.Id, x => x.Name, ct);

        return Slice(
            reasonIds.Select(id => (id, (decimal?)null)),
            id => id is { } key && names.TryGetValue(key, out var name) ? name : "Sem motivo registrado");
    }

    private async Task<IReadOnlyCollection<DimensionSliceDto>> DisqualificationSlicesAsync(
        Window window,
        CancellationToken ct)
    {
        var from = window.FromUtc;
        var to = window.ToUtc;

        var rows = await _db.Leads.AsNoTracking()
            .Where(lead => !lead.IsDeleted && lead.DisqualificationReasonId != null)
            .Where(lead => from == null || lead.CreatedAt >= from)
            .Where(lead => to == null || lead.CreatedAt <= to)
            .Select(lead => lead.DisqualificationReasonId)
            .ToListAsync(ct);

        var names = await _db.LeadDisqualificationReasons.AsNoTracking()
            .Select(reason => new { reason.Id, reason.Name })
            .ToDictionaryAsync(x => x.Id, x => x.Name, ct);

        return Slice(
            rows.Select(id => (id, (decimal?)null)),
            id => id is { } key && names.TryGetValue(key, out var name) ? name : "Sem motivo registrado");
    }

    private async Task<int> StalledCountAsync(AnalyticsQueryRequest request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        return await Filtered(request)
            .Where(x => x.Status == OpportunityStatus.Open)
            .Where(x => !_db.Activities.Any(activity =>
                !activity.IsDeleted &&
                activity.OpportunityId == x.Id &&
                activity.DueAt != null &&
                activity.DueAt >= now))
            .CountAsync(ct);
    }

    private Task<int> ProposalsPendingAsync(CancellationToken ct) =>
        _db.Proposals.AsNoTracking()
            .Where(proposal => !proposal.IsDeleted)
            .Where(proposal => proposal.Status == Domain.Proposals.ProposalStatus.Sent)
            .Where(proposal => proposal.ValidUntil == null || proposal.ValidUntil >= DateTime.UtcNow)
            .CountAsync(ct);

    private Task<int> ProposalsExpiredAsync(CancellationToken ct) =>
        _db.Proposals.AsNoTracking()
            .Where(proposal => !proposal.IsDeleted)
            .Where(proposal => proposal.Status == Domain.Proposals.ProposalStatus.Sent)
            .Where(proposal => proposal.ValidUntil != null && proposal.ValidUntil < DateTime.UtcNow)
            .CountAsync(ct);

    private static IReadOnlyCollection<DimensionSliceDto> Slice(
        IEnumerable<(Guid? Id, decimal? Value)> rows,
        Func<Guid?, string> label) =>
        rows
            .GroupBy(row => row.Id)
            .Select(group => new DimensionSliceDto(
                group.Key,
                label(group.Key),
                group.Count(),
                Round(group.Sum(row => row.Value ?? 0m))))
            .OrderByDescending(slice => slice.Count)
            .ThenBy(slice => slice.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static RateDto ToDto(CommercialRate rate) =>
        new(rate.Value, rate.Numerator, rate.Denominator);

    private static DurationDto ToDto(DurationSummary duration) =>
        new(duration.AverageDays, duration.MedianDays, duration.SampleSize);

    private static decimal Round(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private readonly record struct Window(DateTime? FromUtc, DateTime? ToUtc, string TimeZoneId)
    {
        public static Window From(AnalyticsQueryRequest request)
        {
            var zone = CrmTimeZone.Resolve(request.TimeZoneId);
            return new Window(request.From, request.To, zone.Id);
        }

        public bool Contains(DateTime? moment)
        {
            if (FromUtc is null && ToUtc is null) return true;
            if (moment is null) return false;
            if (FromUtc is { } from && moment < from) return false;
            if (ToUtc is { } to && moment > to) return false;
            return true;
        }
    }
}
