using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.Opportunities.Dtos;
using BeTre.Leads.Domain.Opportunities;

namespace BeTre.Leads.Application.Modules.Opportunities.Interfaces;

public interface IOpportunityCategoryRepository
{
    Task<IReadOnlyCollection<OpportunityCategoryDto>> ListAsync(bool activeOnly, CancellationToken ct);
    Task<OpportunityCategory?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<bool> ActiveExistsAsync(Guid id, CancellationToken ct);
    Task AddAsync(OpportunityCategory category, CancellationToken ct);

    Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct);

    Task<IReadOnlyCollection<ReferenceUsage>> CountUsagesAsync(Guid id, CancellationToken ct);

    void Remove(OpportunityCategory category);
}
