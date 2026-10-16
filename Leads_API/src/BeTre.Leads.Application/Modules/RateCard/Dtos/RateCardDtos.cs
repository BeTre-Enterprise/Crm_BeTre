namespace BeTre.Leads.Application.Modules.RateCard.Dtos;

public sealed record LaborRoleListRequest(
    int page = 1,
    int pageSize = 20,
    string? query = null,
    bool? isActive = null,
    string? sortBy = null,
    string? sortDir = null);

public sealed record LaborRoleUpsertRequest(
    string name,
    string? level,
    string? description);

public sealed record LaborRoleDto(
    Guid Id,
    string Name,
    string? Level,
    string? Description,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record RateCardListRequest(
    int page = 1,
    int pageSize = 20,
    Guid? laborRoleId = null,
    string? currency = null,
    DateTime? referenceDate = null,
    string? sortBy = null,
    string? sortDir = null);

public sealed record RateCardUpsertRequest(
    Guid laborRoleId,
    decimal hourlyRate,
    string? currency,
    DateTime validFrom,
    DateTime? validTo,
    string? notes);

public sealed record RateCardCloseRequest(
    DateTime? validTo,
    string? notes);

public sealed record RateCardRateDto(
    Guid Id,
    Guid LaborRoleId,
    string? LaborRoleName,
    decimal HourlyRate,
    string Currency,
    DateTime ValidFrom,
    DateTime? ValidTo,
    string? Notes,
    DateTime CreatedAt);
