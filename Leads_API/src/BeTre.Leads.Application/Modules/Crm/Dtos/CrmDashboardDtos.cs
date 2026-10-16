namespace BeTre.Leads.Application.Modules.Crm.Dtos;

public sealed record CrmDashboardQueryRequest(
    DateTime? from = null,
    DateTime? to = null,
    Guid? ownerId = null);

public sealed record StatusCountDto(string status, int count);

public sealed record StageCountDto(Guid stageId, string stageName, int count, decimal openValue);

public sealed record AttentionItemDto(string type, string label, int count, string severity);

public sealed record CrmLeadsOverviewDto(
    int total,
    int newInPeriod,
    int processedInPeriod,
    int discardedInPeriod,
    int pendingOpen,
    IReadOnlyCollection<StatusCountDto> byStatus);

public sealed record CrmOpportunitiesOverviewDto(
    int totalOpen,
    decimal openValueTotal,
    int wonInPeriod,
    int lostInPeriod,
    IReadOnlyCollection<StatusCountDto> byStatus,
    IReadOnlyCollection<StageCountDto> byStage);

public sealed record CrmActivitiesOverviewDto(
    int open,
    int completedInPeriod,
    int overdue,
    int dueToday,
    int upcoming);

public sealed record CrmEstimatesOverviewDto(
    int drafts,
    int approvedInPeriod);

public sealed record CrmProposalsOverviewDto(
    int drafts,
    int sent,
    int acceptedInPeriod,
    int rejectedInPeriod,
    int expired);

public sealed record CrmOverviewDto(
    DateTime generatedAtUtc,
    DateTime? from,
    DateTime? to,
    Guid? ownerId,
    CrmLeadsOverviewDto leads,
    CrmOpportunitiesOverviewDto opportunities,
    CrmActivitiesOverviewDto activities,
    CrmEstimatesOverviewDto estimates,
    CrmProposalsOverviewDto proposals);

public sealed record AssignedLeadsSummaryDto(
    int total,
    int pendingActive);

public sealed record AssignedOpportunitiesSummaryDto(
    int open,
    decimal openValue,
    IReadOnlyCollection<StageCountDto> byStage);

public sealed record MyActivitiesSummaryDto(
    int open,
    int overdue,
    int today,
    int upcoming);

public sealed record MyProposalsSummaryDto(
    int drafts,
    int sentAwaitingReturn);

public sealed record MyEstimatesSummaryDto(int drafts);

public sealed record CrmMyWorkDto(
    DateTime generatedAtUtc,
    DateTime? from,
    DateTime? to,
    Guid ownerId,
    AssignedLeadsSummaryDto assignedLeads,
    AssignedOpportunitiesSummaryDto assignedOpportunities,
    MyActivitiesSummaryDto myActivities,
    MyProposalsSummaryDto myProposals,
    MyEstimatesSummaryDto myEstimates,
    IReadOnlyCollection<AttentionItemDto> attention);
