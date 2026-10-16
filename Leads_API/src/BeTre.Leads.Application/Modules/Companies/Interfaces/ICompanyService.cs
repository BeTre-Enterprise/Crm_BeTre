using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Companies.Dtos;

namespace BeTre.Leads.Application.Modules.Companies.Interfaces;

public interface ICompanyService
{
    Task<PagedResult<CompanyDto>> SearchAsync(CompanyListRequest request, CancellationToken ct);
    Task<CompanyDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<CompanyDto> CreateAsync(CompanyUpsertRequest request, CancellationToken ct);
    Task<CompanyDto?> UpdateAsync(Guid id, CompanyUpsertRequest request, CancellationToken ct);
    Task<CompanyDto?> ArchiveAsync(Guid id, CancellationToken ct);
    Task<CompanyDto?> UnarchiveAsync(Guid id, CancellationToken ct);
}
