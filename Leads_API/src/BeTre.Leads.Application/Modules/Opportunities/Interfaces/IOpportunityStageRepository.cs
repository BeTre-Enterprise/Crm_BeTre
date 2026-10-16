using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.Opportunities.Dtos;
using BeTre.Leads.Domain.Opportunities;

namespace BeTre.Leads.Application.Modules.Opportunities.Interfaces;

public interface IOpportunityStageRepository
{
    Task<IReadOnlyCollection<OpportunityStageDto>> ListAsync(bool activeOnly, CancellationToken ct);
    Task<IReadOnlyCollection<OpportunityStage>> ListEntitiesAsync(bool tracking, CancellationToken ct);
    Task<OpportunityStage?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<OpportunityStage?> GetDefaultActiveAsync(CancellationToken ct);
    Task<bool> ActiveExistsAsync(Guid id, CancellationToken ct);
    Task<bool> SortOrderExistsAsync(int sortOrder, Guid? excludingId, CancellationToken ct);
    Task AddAsync(OpportunityStage stage, CancellationToken ct);

    Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct);

    Task<IReadOnlyCollection<ReferenceUsage>> CountUsagesAsync(Guid id, CancellationToken ct);

    void Remove(OpportunityStage stage);
}
