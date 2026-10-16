namespace BeTre.Leads.Domain.Analytics;

public readonly record struct ClosedDeal(DateTime OpenedAt, DateTime ClosedAt, bool Won);

public readonly record struct StageVisit(Guid StageId, DateTime EnteredAt, DateTime? LeftAt);

public static class CommercialMetrics
{

    public static CommercialRate WinRate(IEnumerable<ClosedDeal> closed)
    {
        ArgumentNullException.ThrowIfNull(closed);

        var all = closed as IReadOnlyCollection<ClosedDeal> ?? closed.ToList();
        return new CommercialRate(all.Count(deal => deal.Won), all.Count);
    }

    public static CommercialRate LossRate(IEnumerable<ClosedDeal> closed)
    {
        ArgumentNullException.ThrowIfNull(closed);

        var all = closed as IReadOnlyCollection<ClosedDeal> ?? closed.ToList();
        return new CommercialRate(all.Count(deal => !deal.Won), all.Count);
    }

    public static DurationSummary SalesCycle(IEnumerable<ClosedDeal> closed)
    {
        ArgumentNullException.ThrowIfNull(closed);

        return DurationSummary.FromDays(
            closed
                .Where(deal => deal.Won && deal.ClosedAt >= deal.OpenedAt)
                .Select(deal => (decimal)(deal.ClosedAt - deal.OpenedAt).TotalDays));
    }

    public static IReadOnlyDictionary<Guid, DurationSummary> TimeInStage(
        IEnumerable<StageVisit> visits)
    {
        ArgumentNullException.ThrowIfNull(visits);

        return visits
            .Where(visit => visit.LeftAt is not null && visit.LeftAt >= visit.EnteredAt)
            .GroupBy(visit => visit.StageId)
            .ToDictionary(
                group => group.Key,
                group => DurationSummary.FromDays(
                    group.Select(visit => (decimal)(visit.LeftAt!.Value - visit.EnteredAt).TotalDays)));
    }

    public static decimal? AverageTicket(IEnumerable<decimal?> wonValues)
    {
        ArgumentNullException.ThrowIfNull(wonValues);

        var known = wonValues.Where(value => value is not null).Select(value => value!.Value).ToList();
        if (known.Count == 0) return null;

        return decimal.Round(known.Sum() / known.Count, 2, MidpointRounding.AwayFromZero);
    }

    public static decimal? Trend(decimal? current, decimal? previous)
    {
        if (current is null || previous is null) return null;
        if (previous.Value == 0m) return null;

        return decimal.Round((current.Value - previous.Value) / Math.Abs(previous.Value), 4,
            MidpointRounding.AwayFromZero);
    }
}
