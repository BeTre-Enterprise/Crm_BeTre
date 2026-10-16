namespace BeTre.Leads.Domain.Analytics;

public readonly record struct DurationSummary(
    decimal? AverageDays,
    decimal? MedianDays,
    int SampleSize)
{
    public static DurationSummary Empty => new(null, null, 0);

    public static DurationSummary FromDays(IEnumerable<decimal> days)
    {
        ArgumentNullException.ThrowIfNull(days);

        var ordered = days.OrderBy(value => value).ToList();
        if (ordered.Count == 0) return Empty;

        var average = ordered.Sum() / ordered.Count;

        var middle = ordered.Count / 2;
        var median = ordered.Count % 2 == 1
            ? ordered[middle]
            : (ordered[middle - 1] + ordered[middle]) / 2m;

        return new DurationSummary(Round(average), Round(median), ordered.Count);
    }

    private static decimal Round(decimal value) =>
        decimal.Round(value, 1, MidpointRounding.AwayFromZero);
}
