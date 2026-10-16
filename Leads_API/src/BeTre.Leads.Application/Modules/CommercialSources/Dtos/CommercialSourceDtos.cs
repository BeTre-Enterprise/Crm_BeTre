namespace BeTre.Leads.Application.Modules.CommercialSources.Dtos;

public sealed record CommercialSourceCreateRequest(
    string code,
    string name,
    string? description,
    int sortOrder = 0);

public sealed record CommercialSourceUpdateRequest(
    string name,
    string? description,
    int sortOrder = 0);

public sealed record CommercialSourceDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    int SortOrder,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
