using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.ServiceCatalog.Dtos;

namespace BeTre.Leads.Application.Modules.ServiceCatalog.Interfaces;

public interface IServiceCatalogService
{
    Task<PagedResult<ServiceCatalogItemDto>> SearchAsync(ServiceCatalogListRequest request, CancellationToken ct);
    Task<ServiceCatalogItemDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<ServiceCatalogItemDto> CreateAsync(ServiceCatalogUpsertRequest request, CancellationToken ct);
    Task<ServiceCatalogItemDto?> UpdateAsync(Guid id, ServiceCatalogUpsertRequest request, CancellationToken ct);
    Task<ServiceCatalogItemDto?> DeactivateAsync(Guid id, CancellationToken ct);
    Task<ServiceCatalogItemDto?> ActivateAsync(Guid id, CancellationToken ct);

    Task<bool> DeleteAsync(Guid id, string? reason, CancellationToken ct);
}
