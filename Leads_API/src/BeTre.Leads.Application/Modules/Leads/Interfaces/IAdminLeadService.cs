using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Leads.Dtos;
using BeTre.Leads.Domain.Leads;

namespace BeTre.Leads.Application.Modules.Leads.Interfaces;

public interface IAdminLeadService
{
    Task<PagedResult<LeadAdminListItem>> SearchAsync(LeadAdminQueryRequest request, CancellationToken ct);
    Task<LeadAdminDetails?> GetByIdAsync(Guid id, bool includeSensitive, bool canReadSensitive, CancellationToken ct);
    Task<LeadAdminDetails> CreateAsync(LeadAdminUpsertRequest request, CancellationToken ct);
    Task<LeadAdminDetails?> UpdateAsync(Guid id, LeadAdminUpsertRequest request, CancellationToken ct);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
    Task<LeadAdminDetails?> AssignOwnerAsync(Guid id, LeadAssignOwnerRequest request, CancellationToken ct);
    Task<LeadAdminDetails?> MarkProcessedAsync(Guid id, CancellationToken ct);
    Task<LeadAdminDetails?> DiscardAsync(Guid id, LeadDiscardRequest request, CancellationToken ct);

    Task<LeadAdminDetails?> SetPriorityAsync(Guid id, LeadPriorityRequest request, CancellationToken ct);

    Task<LeadScoreExplanation?> ExplainScoreAsync(Guid id, CancellationToken ct);

    Task<LeadRescoreResult> RescoreOutdatedAsync(int limit, CancellationToken ct);

    Task<LeadConversionResult?> ConvertAsync(Guid id, Guid actorUserId, LeadConvertRequest request, CancellationToken ct);

    Task<IReadOnlyList<LeadAdminListItem>> FindConvertedIntoAsync(
        Guid? companyId,
        Guid? contactId,
        Guid? opportunityId,
        CancellationToken ct);
    Task<LeadQualificationResponse?> QualifyAsync(Guid id, Guid actorUserId, LeadQualifyRequest request, CancellationToken ct);
}
