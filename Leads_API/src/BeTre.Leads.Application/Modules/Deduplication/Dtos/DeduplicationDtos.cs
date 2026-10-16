using BeTre.Leads.Domain.Deduplication;

namespace BeTre.Leads.Application.Modules.Deduplication.Dtos;

public sealed record DuplicateCandidateDto(
    Guid Id,
    string EntityType,
    string DisplayName,
    IReadOnlyCollection<string> MatchReasons,
    DateTime CreatedAt,
    Guid? OwnerUserId,

    DuplicateConfidence Confidence = DuplicateConfidence.Low,

    DuplicateAction RecommendedAction = DuplicateAction.Proceed);

public sealed record DuplicateCandidatesResponse(
    Guid SourceId,
    string EntityType,
    IReadOnlyCollection<DuplicateCandidateDto> Candidates)
{

    public DuplicateAction RecommendedAction => Candidates.Count == 0
        ? DuplicateAction.Proceed
        : Candidates.Max(candidate => candidate.RecommendedAction);
}

public sealed record LeadPreflightRequest(
    string? email = null,
    string? phone = null,
    string? name = null,
    string? company = null,
    Guid? excludeId = null);

public sealed record CompanyPreflightRequest(
    string? cnpj = null,
    string? name = null,
    string? tradeName = null,
    string? website = null,
    Guid? excludeId = null);

public sealed record ContactPreflightRequest(
    Guid companyId,
    string? email = null,
    string? phone = null,
    string? whatsApp = null,
    string? name = null,
    Guid? excludeId = null);

public sealed record LeadConversionSuggestions(
    Guid LeadId,
    IReadOnlyCollection<DuplicateCandidateDto> Companies,
    IReadOnlyCollection<DuplicateCandidateDto> Contacts);

public sealed record MergeRequest(
    Guid loserId,
    IReadOnlyDictionary<string, string>? fieldStrategy = null,
    string? notes = null,

    string? previewToken = null);

public sealed record MergeFieldPreview(
    string Field,
    string? WinnerValue,
    string? LoserValue,
    string Strategy,
    string? ResultingValue,
    bool WouldChangeWinner);

public sealed record MergePreviewResult(
    string EntityType,
    Guid WinnerId,
    Guid LoserId,
    string WinnerLabel,
    string LoserLabel,
    IReadOnlyCollection<MergeFieldPreview> Fields,

    IReadOnlyDictionary<string, int> Relationships,

    IReadOnlyCollection<string> Blockers,

    string PreviewToken)
{
    public bool CanMerge => Blockers.Count == 0;
}

public sealed record MergeResult(
    string EntityType,
    Guid WinnerId,
    Guid LoserId,
    IReadOnlyCollection<string> UpdatedFields,
    IReadOnlyDictionary<string, int> ReassignedRelationships,
    DateTime MergedAt);
