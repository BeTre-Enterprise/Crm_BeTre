using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Contacts.Dtos;
using BeTre.Leads.Domain.Contacts;

namespace BeTre.Leads.Application.Modules.Contacts.Interfaces;

public interface IContactRepository
{
    Task AddAsync(Contact contact, CancellationToken ct);
    Task<PagedResult<ContactDto>> SearchAsync(ContactListRequest request, CancellationToken ct);
    Task<Contact?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<bool> CompanyExistsAsync(Guid companyId, CancellationToken ct);
    Task<bool> UserExistsAsync(Guid userId, CancellationToken ct);
    Task<bool> EmailExistsAsync(Guid companyId, string email, Guid? exceptId, CancellationToken ct);
    Task ClearPrimaryAsync(Guid companyId, Guid? exceptId, CancellationToken ct);
    void Delete(Contact contact);
}
