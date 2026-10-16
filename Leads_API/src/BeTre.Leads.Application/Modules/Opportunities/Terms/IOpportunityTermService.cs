namespace BeTre.Leads.Application.Modules.Opportunities.Terms;

public interface IOpportunityTermService
{
    Task<IReadOnlyCollection<OpportunityTermDto>?> ListAsync(Guid opportunityId, CancellationToken ct);

    Task<OpportunityCommercialSummaryDto?> SummarizeAsync(Guid opportunityId, CancellationToken ct);
    Task<OpportunityTermDto?> CreateAsync(Guid opportunityId, OpportunityTermUpsertRequest request, CancellationToken ct);
    Task<OpportunityTermDto?> UpdateAsync(Guid opportunityId, Guid termId, OpportunityTermUpsertRequest request, CancellationToken ct);
    Task<bool> DeleteAsync(Guid opportunityId, Guid termId, CancellationToken ct);
}
