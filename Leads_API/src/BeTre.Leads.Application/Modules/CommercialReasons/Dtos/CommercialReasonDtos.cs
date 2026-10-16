namespace BeTre.Leads.Application.Modules.CommercialReasons.Dtos;

public sealed record CommercialReasonCreateRequest(
    string code,
    string name,
    string? description,
    int sortOrder = 0);

public sealed record CommercialReasonUpdateRequest(
    string name,
    string? description,
    int sortOrder = 0);

public sealed record CommercialReasonDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    int SortOrder,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
