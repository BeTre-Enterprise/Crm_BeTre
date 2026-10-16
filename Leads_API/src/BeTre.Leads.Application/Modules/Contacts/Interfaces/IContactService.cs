using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Contacts.Dtos;

namespace BeTre.Leads.Application.Modules.Contacts.Interfaces;

public interface IContactService
{
    Task<PagedResult<ContactDto>> SearchAsync(ContactListRequest request, CancellationToken ct);
    Task<PagedResult<ContactDto>> ListByCompanyAsync(Guid companyId, CancellationToken ct);
    Task<ContactDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<ContactDto> CreateAsync(ContactUpsertRequest request, CancellationToken ct);
    Task<ContactDto?> UpdateAsync(Guid id, ContactUpsertRequest request, CancellationToken ct);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
}
