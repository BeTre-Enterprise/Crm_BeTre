namespace BeTre.Leads.Domain.Activities;

public static class ActivityRecurrenceRules
{

    public const int MaxSeriesOccurrences = 500;

    public static DateTime? NextOccurrence(
        ActivityRecurrence recurrence,
        int interval,
        DateTime? until,
        DateTime? anchor,
        int currentSequence)
    {
        if (recurrence == ActivityRecurrence.None)
            return null;

        if (currentSequence >= MaxSeriesOccurrences)
            return null;

        if (anchor is not { } from)
            return null;

        var steps = interval <= 0 ? 1 : interval;

        var next = recurrence switch
        {
            ActivityRecurrence.Daily => from.AddDays(steps),
            ActivityRecurrence.Weekly => from.AddDays(7 * steps),
            ActivityRecurrence.Monthly => from.AddMonths(steps),
            _ => from
        };

        return until is { } limit && next > limit ? null : next;
    }
}
