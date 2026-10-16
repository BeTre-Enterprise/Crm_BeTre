using BeTre.Leads.Domain.Estimates;

namespace BeTre.Leads.Application.Modules.Estimates.Dtos;

public sealed record EstimateListRequest(
    int page = 1,
    int pageSize = 20,
    Guid? opportunityId = null,
    EstimateStatus? status = null,
    string? sortBy = null,
    string? sortDir = null);

public sealed record EstimateLineRequest(
    Guid laborRoleId,
    string? description,
    decimal hours);

public sealed record EstimateUpsertRequest(
    DateTime? validUntil,
    string? notes,
    IReadOnlyCollection<EstimateLineRequest>? lines,
    IReadOnlyCollection<string>? assumptions,
    IReadOnlyCollection<string>? outOfScope,
    string? currency = null,
    decimal? markupPercent = null,
    decimal? discountAmount = null,
    decimal? adjustmentAmount = null,
    byte[]? rowVersion = null);

public sealed record EstimateApproveRequest(byte[]? rowVersion = null);

public sealed record EstimateReorderLinesRequest(
    IReadOnlyList<Guid>? lineIds,
    byte[]? rowVersion);

public sealed record EstimateLineDto(
    Guid Id,
    Guid LaborRoleId,
    string? LaborRoleName,
    string? LaborRoleLevel,
    string? Description,
    decimal Hours,
    decimal HourlyRateSnapshot,
    decimal LineTotal);

public sealed record EstimateAssumptionDto(Guid Id, string Text);

public sealed record EstimateOutOfScopeDto(Guid Id, string Text);

public sealed record EstimateDto(
    Guid Id,
    Guid OpportunityId,
    int Version,
    EstimateStatus Status,
    DateTime? ValidUntil,
    string? Notes,
    decimal TotalHours,
    decimal TotalCost,
    string Currency,
    decimal MarkupPercent,
    decimal GrossPrice,
    decimal DiscountAmount,
    decimal AdjustmentAmount,
    decimal FinalPrice,
    decimal TotalPrice,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    byte[] RowVersion);

public sealed record EstimateDetailsDto(
    Guid Id,
    Guid OpportunityId,
    int Version,
    EstimateStatus Status,
    DateTime? ValidUntil,
    string? Notes,
    decimal TotalHours,
    decimal TotalCost,
    string Currency,
    decimal MarkupPercent,
    decimal GrossPrice,
    decimal DiscountAmount,
    decimal AdjustmentAmount,
    decimal FinalPrice,
    decimal TotalPrice,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    byte[] RowVersion,
    IReadOnlyCollection<EstimateLineDto> Lines,
    IReadOnlyCollection<EstimateAssumptionDto> Assumptions,
    IReadOnlyCollection<EstimateOutOfScopeDto> OutOfScope);
