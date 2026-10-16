using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Domain.Opportunities;

namespace BeTre.Leads.Application.Modules.Opportunities.Dtos;

public sealed record OpportunityStageRequest(
    string name,
    string? description,
    int sortOrder,
    bool isActive = true,

    int? attentionDays = null);

public sealed record OpportunityStageDto(
    Guid Id,
    string Name,
    string? Description,
    int SortOrder,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt,

    int? AttentionDays = null);

public sealed record OpportunityListRequest(
    int page = 1,
    int pageSize = 20,
    OpportunityStatus? status = null,
    Guid? stageId = null,
    Guid? companyId = null,
    Guid? primaryContactId = null,
    Guid? ownerId = null,
    Guid? categoryId = null,
    DateTime? from = null,
    DateTime? to = null,
    string? query = null,

    bool? stalled = null,

    bool? withoutNextActivity = null,

    bool? closeDateOverdue = null,

    int? minDaysInStage = null,

    string? sortBy = null,
    string? sortDir = null);

public sealed record OpportunityUpsertRequest(
    string title,
    Guid companyId,
    Guid? primaryContactId,
    Guid? ownerUserId,
    Guid? categoryId,
    Guid stageId,
    decimal? expectedValue,
    OpportunityRevenueRecurrence revenueRecurrence,
    decimal? probability,
    DateTime? expectedCloseDate,
    byte[]? rowVersion = null);

public sealed record MoveOpportunityStageRequest(Guid stageId, string? reason = null);

public sealed record MarkOpportunityWonRequest(decimal? wonValue);

public sealed record MarkOpportunityLostRequest(Guid lossReasonId, string? reason);

public sealed record OpportunityDto(
    Guid Id,
    string Title,
    Guid CompanyId,
    string? CompanyName,
    Guid? PrimaryContactId,
    string? PrimaryContactName,

    int? StakeholderCount,

    int? DaysInStage,

    bool? IsStalled,

    bool? HasNoNextStep,
    Guid? OwnerUserId,
    Guid? CategoryId,
    string? CategoryName,
    Guid StageId,
    string? StageName,
    OpportunityStatus Status,
    decimal? ExpectedValue,
    OpportunityRevenueRecurrence RevenueRecurrence,
    decimal? Probability,
    DateTime? ExpectedCloseDate,
    DateTime? WonAt,
    DateTime? LostAt,
    string? LostReason,
    Guid? LossReasonId,

    Guid? SourceId,

    Guid? ConvertedFromLeadId,

    DateTime CreatedAt,
    DateTime? UpdatedAt,
    byte[] RowVersion);

public sealed record OpportunityBoardRequest(
    Guid? ownerId = null,
    Guid? categoryId = null,
    Guid? sourceId = null,
    Guid? companyId = null,

    bool mine = false,

    DateTime? closeDateFrom = null,
    DateTime? closeDateTo = null,

    bool? stalled = null,

    bool? withoutNextActivity = null,

    bool? closeDateOverdue = null,

    int? minDaysInStage = null,
    string? query = null,

    int columnLimit = 25,

    string? sortBy = null,
    string? sortDir = null);

public sealed record OpportunityBoardDto(
    IReadOnlyCollection<OpportunityBoardColumnDto> Columns,

    OpportunityBoardSummaryDto Summary);

public sealed record OpportunityBoardColumnDto(
    Guid StageId,
    string StageName,
    string? StageDescription,
    int SortOrder,
    OpportunityBoardMetricsDto Metrics,

    IReadOnlyCollection<OpportunityBoardItemDto> Items,

    int TotalCount);

public sealed record OpportunityBoardMetricsDto(
    int Count,
    decimal ExpectedValueTotal,
    decimal? AverageProbability,

    decimal WeightedValueTotal,

    decimal MrrTotal,

    decimal ArrTotal,

    decimal TcvTotal,

    int IndeterminateTcvCount,

    int StalledCount,

    int WithoutNextStepCount);

public sealed record OpportunityBoardBreakdownDto(
    Guid? Id,
    string? Name,
    int Count,
    decimal ExpectedValueTotal,
    decimal WeightedValueTotal);

public sealed record OpportunityBoardSummaryDto(
    int TotalCount,
    decimal ExpectedValueTotal,
    decimal WeightedValueTotal,
    decimal MrrTotal,
    decimal ArrTotal,
    decimal TcvTotal,
    int IndeterminateTcvCount,
    int StalledCount,
    int WithoutNextStepCount,
    IReadOnlyCollection<OpportunityBoardBreakdownDto> ByOwner,
    IReadOnlyCollection<OpportunityBoardBreakdownDto> ByCategory);

public sealed record OpportunityBoardItemDto(
    Guid Id,
    string Title,
    Guid StageId,
    Guid CompanyId,
    string? CompanyName,
    Guid? OwnerUserId,
    string? OwnerName,
    Guid? CategoryId,
    string? CategoryName,
    OpportunityStatus Status,
    decimal? ExpectedValue,
    OpportunityRevenueRecurrence RevenueRecurrence,
    decimal? Probability,
    DateTime? ExpectedCloseDate,
    DateTime? UpdatedAt,

    int DaysInStage = 0,

    bool IsStalled = false,

    bool HasNoNextStep = false);

public sealed record OpportunityStageHistoryDto(
    Guid Id,
    DateTime ChangedAt,
    Guid? ChangedByUserId,
    string? ChangedByName,
    string? ChangedByEmail,
    Guid? FromStageId,
    string? FromStageName,
    Guid ToStageId,
    string ToStageName,
    string? Reason);

public sealed record OpportunityCategoryRequest(
    string name,
    string? description,
    bool isActive = true);

public sealed record OpportunityCategoryDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record ReorderOpportunityStagesRequest(IReadOnlyCollection<Guid> stageIds);
