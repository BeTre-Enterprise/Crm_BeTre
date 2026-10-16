using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Leads.Dtos;
using BeTre.Leads.Domain.Leads;

namespace BeTre.Leads.Application.Modules.Leads.Interfaces;

public interface ILeadRepository
{

    Task AddAsync(Lead lead, CancellationToken ct);

    Task<PagedResult<LeadAdminListItem>> SearchAdminAsync(LeadAdminQueryRequest request, CancellationToken ct);

    Task<Lead?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);

    Task<bool> UserExistsAsync(Guid userId, CancellationToken ct);

    void Delete(Lead lead);

    Task<DateTime?> LastInteractionAtAsync(Guid leadId, CancellationToken ct);

    Task<IReadOnlyList<Lead>> ListForRescoreAsync(int currentVersion, int limit, CancellationToken ct);

    Task<int> CountForRescoreAsync(int currentVersion, CancellationToken ct);

    Task<IReadOnlyList<LeadAdminListItem>> FindConvertedIntoAsync(
        Guid? companyId,
        Guid? contactId,
        Guid? opportunityId,
        CancellationToken ct);
}
