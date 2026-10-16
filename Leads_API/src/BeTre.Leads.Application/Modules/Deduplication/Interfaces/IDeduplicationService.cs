using BeTre.Leads.Application.Modules.Deduplication.Dtos;

namespace BeTre.Leads.Application.Modules.Deduplication.Interfaces;

public interface IDeduplicationService
{
    Task<DuplicateCandidatesResponse?> GetLeadDuplicatesAsync(Guid leadId, CancellationToken ct);
    Task<DuplicateCandidatesResponse?> GetCompanyDuplicatesAsync(Guid companyId, CancellationToken ct);
    Task<DuplicateCandidatesResponse?> GetContactDuplicatesAsync(Guid contactId, CancellationToken ct);
    Task<MergeResult?> MergeLeadAsync(Guid winnerId, MergeRequest request, CancellationToken ct);
    Task<MergeResult?> MergeCompanyAsync(Guid winnerId, MergeRequest request, CancellationToken ct);
    Task<MergeResult?> MergeContactAsync(Guid winnerId, MergeRequest request, CancellationToken ct);

    Task<MergePreviewResult?> PreviewLeadMergeAsync(Guid winnerId, MergeRequest request, CancellationToken ct);

    Task<MergePreviewResult?> PreviewCompanyMergeAsync(Guid winnerId, MergeRequest request, CancellationToken ct);

    Task<MergePreviewResult?> PreviewContactMergeAsync(Guid winnerId, MergeRequest request, CancellationToken ct);

    Task<DuplicateCandidatesResponse> PreflightLeadAsync(LeadPreflightRequest request, CancellationToken ct);

    Task<DuplicateCandidatesResponse> PreflightCompanyAsync(CompanyPreflightRequest request, CancellationToken ct);

    Task<DuplicateCandidatesResponse> PreflightContactAsync(ContactPreflightRequest request, CancellationToken ct);

    Task<LeadConversionSuggestions?> GetLeadConversionSuggestionsAsync(Guid leadId, CancellationToken ct);
}
