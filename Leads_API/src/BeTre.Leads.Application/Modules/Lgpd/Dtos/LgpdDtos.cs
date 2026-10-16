namespace BeTre.Leads.Application.Modules.Lgpd.Dtos;

public sealed record DataSubjectExportResponse(
    string emailSearched,
    bool found,
    IReadOnlyCollection<DataSubjectEntityDto> entities,
    DataSubjectExportSummary summary);

public sealed record DataSubjectEntityDto(
    string entityType,
    Guid id,
    IReadOnlyDictionary<string, string?> personalFields,
    IReadOnlyCollection<RelatedEntityDto> relatedEntities,
    DateTime createdAt,
    DateTime? updatedAt);

public sealed record RelatedEntityDto(
    string entityType,
    Guid id,
    string? displayName);

public sealed record DataSubjectExportSummary(
    int leads,
    int contacts,
    int companies,
    int opportunities,
    int activities,

    int importantDates = 0,

    int communicationPreferences = 0);

public sealed record LgpdAnonymizeRequest(
    string email,
    string reason,
    LgpdAnonymizeScope? scope);

public sealed record LgpdAnonymizeScope(
    bool leads = true,
    bool contacts = true,
    bool activities = false);

public sealed record LgpdAnonymizeResponse(
    string emailHash,
    bool anonymized,
    LgpdAnonymizeCounts counts,
    string reason);

public sealed record LgpdAnonymizeCounts(
    int leads,
    int contacts,
    int activities,

    int importantDates = 0,

    int communicationPreferences = 0);

public sealed record LgpdRetentionPolicyDto(
    string entityType,
    string dataType,
    int retentionDays,
    string action,
    bool enabled,
    string source);
