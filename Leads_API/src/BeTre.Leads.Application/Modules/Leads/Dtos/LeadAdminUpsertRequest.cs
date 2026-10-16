namespace BeTre.Leads.Application.Modules.Leads.Dtos;

public sealed record LeadAdminUpsertRequest(
    string name,
    string email,
    string message,
    bool consentAccepted,
    string? consentVersion,
    string? phone,
    string? company,
    string? subject,
    string? service,
    string? source,

    Guid? sourceId,
    string? lang,
    string? utmSource,
    string? utmMedium,
    string? utmCampaign,
    string? utmTerm,
    string? utmContent,
    string? pagePath,
    string? pageReferrer,
    Guid? ownerUserId,

    byte[]? rowVersion = null,

    Guid? acknowledgedDuplicateOf = null);
