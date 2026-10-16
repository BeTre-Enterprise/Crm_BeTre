using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Companies.Dtos;
using BeTre.Leads.Domain.Companies;

namespace BeTre.Leads.Application.Modules.Companies.Interfaces;

public interface ICompanyRepository
{
    Task AddAsync(Company company, CancellationToken ct);
    Task<PagedResult<CompanyDto>> SearchAsync(CompanyListRequest request, CancellationToken ct);
    Task<Company?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<bool> UserExistsAsync(Guid userId, CancellationToken ct);
    Task<bool> CnpjExistsAsync(string cnpj, Guid? exceptId, CancellationToken ct);
}
