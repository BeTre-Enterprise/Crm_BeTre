using BeTre.Leads.Domain.ServiceCatalog;

namespace BeTre.Leads.Application.Modules.ServiceCatalog.Dtos;

public sealed record ServiceCatalogListRequest(
    int page = 1,
    int pageSize = 20,
    string? query = null,
    ServiceCatalogCategory? category = null,
    bool? isActive = null,
    string? sortBy = null,
    string? sortDir = null);

public sealed record ServiceCatalogUpsertRequest(
    string code,
    string name,
    ServiceCatalogCategory category,
    string? description,
    ServiceCatalogDefaultUnit defaultUnit,
    string? tags);

public sealed record ServiceCatalogItemDto(
    Guid Id,
    string Code,
    string Name,
    ServiceCatalogCategory Category,
    string? Description,
    ServiceCatalogDefaultUnit DefaultUnit,
    bool IsActive,
    string? Tags,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
