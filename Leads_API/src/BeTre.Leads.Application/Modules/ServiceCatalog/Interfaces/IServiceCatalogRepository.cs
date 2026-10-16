using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.ServiceCatalog.Dtos;
using BeTre.Leads.Domain.ServiceCatalog;

namespace BeTre.Leads.Application.Modules.ServiceCatalog.Interfaces;

public interface IServiceCatalogRepository
{
    Task AddAsync(ServiceCatalogItem item, CancellationToken ct);
    Task<PagedResult<ServiceCatalogItemDto>> SearchAsync(ServiceCatalogListRequest request, CancellationToken ct);
    Task<ServiceCatalogItem?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<ServiceCatalogItemDto?> GetDtoByIdAsync(Guid id, CancellationToken ct);
    Task<bool> CodeExistsAsync(string code, Guid? exceptId, CancellationToken ct);

    Task<IReadOnlyCollection<ReferenceUsage>> CountUsagesAsync(Guid id, CancellationToken ct);

    void Remove(ServiceCatalogItem item);
}
