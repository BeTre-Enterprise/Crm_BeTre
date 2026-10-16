using BeTre.Leads.Application.Modules.WorkQueue.Dtos;

namespace BeTre.Leads.Application.Modules.WorkQueue;

public static class WorkQueueRanking
{

    public const int SeverityWeight = 1000;

    public const int MaxUrgencyDays = 999;

    public const int MaxItemsPerSource = 200;

    public static int Score(WorkQueueSeverity severity, int urgencyDays)
    {
        var urgency = Math.Clamp(urgencyDays, 0, MaxUrgencyDays);
        return ((int)severity * SeverityWeight) + urgency;
    }

    public static IReadOnlyList<WorkQueueItemDto> Order(IEnumerable<WorkQueueItemDto> items)
    {
        return items
            .OrderByDescending(x => x.Rank)
            .ThenBy(x => x.DueAt ?? DateTime.MaxValue)
            .ThenBy(x => x.Id, StringComparer.Ordinal)
            .ToList();
    }

    public static WorkQueueSeverity OverdueActivitySeverity(int overdueDays, bool isUrgent)
    {
        if (isUrgent || overdueDays >= 7)
            return WorkQueueSeverity.Critical;

        return WorkQueueSeverity.High;
    }

    public static WorkQueueSeverity ActivityDueTodaySeverity(bool isHighPriority) =>
        isHighPriority ? WorkQueueSeverity.High : WorkQueueSeverity.Medium;

    public static WorkQueueSeverity UntriagedLeadSeverity(int ageDays) =>
        ageDays >= 3 ? WorkQueueSeverity.High : WorkQueueSeverity.Medium;

    public static WorkQueueSeverity StalledOpportunitySeverity(int daysInStage, int attentionDays) =>
        attentionDays > 0 && daysInStage > attentionDays * 2
            ? WorkQueueSeverity.Critical
            : WorkQueueSeverity.High;

    public const WorkQueueSeverity ExpiredProposalSeverity = WorkQueueSeverity.Critical;

    public const WorkQueueSeverity ExpiringProposalSeverity = WorkQueueSeverity.High;

    public const WorkQueueSeverity NoNextStepSeverity = WorkQueueSeverity.Medium;

    public const WorkQueueSeverity CloseDateOverdueSeverity = WorkQueueSeverity.High;

    public const int ExpiringProposalWindowDays = 3;
}
