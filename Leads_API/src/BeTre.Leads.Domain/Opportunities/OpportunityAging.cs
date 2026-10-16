namespace BeTre.Leads.Domain.Opportunities;

public static class OpportunityAging
{

    public static int DaysBetween(DateTime from, DateTime to)
    {
        var days = (int)(to.Date - from.Date).TotalDays;
        return days < 0 ? 0 : days;
    }

    public static int DaysInStage(DateTime? enteredCurrentStageAt, DateTime createdAt, DateTime now) =>
        DaysBetween(enteredCurrentStageAt ?? createdAt, now);

    public static int? DaysSinceLastActivity(DateTime? lastInteractionAt, DateTime now) =>
        lastInteractionAt is { } moment ? DaysBetween(moment, now) : null;

    public static bool IsStalled(OpportunityStatus status, int daysInStage, int? attentionDays) =>
        status == OpportunityStatus.Open && attentionDays is { } limit && daysInStage > limit;

    public static bool HasNoNextStep(OpportunityStatus status, DateTime? nextActivityAt) =>
        status == OpportunityStatus.Open && nextActivityAt is null;

    public static bool IsCloseDateOverdue(OpportunityStatus status, DateTime? expectedCloseDate, DateTime now) =>
        status == OpportunityStatus.Open && expectedCloseDate is { } date && date.Date < now.Date;
}
