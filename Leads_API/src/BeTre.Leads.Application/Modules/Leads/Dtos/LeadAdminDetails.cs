using System.Text.Json.Serialization;
using BeTre.Leads.Domain.Leads;

namespace BeTre.Leads.Application.Modules.Leads.Dtos;

public sealed record LeadAdminDetails
(
    Guid Id,
    string Name,
    string Email,
    string Message,
    bool ConsentAccepted,
    string? ConsentVersion,
    DateTime? ConsentTimestamp,
    string? Phone,
    string? Company,
    string? Subject,
    string? Service,
    string? Source,

    Guid? SourceId,
    string? Lang,
    string? UtmSource,
    string? UtmMedium,
    string? UtmCampaign,
    string? UtmTerm,
    string? UtmContent,
    string? PagePath,
    string? PageReferrer,
    string? CaptchaProvider,
    decimal? CaptchaScore,
    decimal? SpamScore,
    LeadStatus Status,

    LeadPriority Priority,

    int Score,

    int ScoreVersion,

    DateTime? ScoreUpdatedAt,

    string? DiscardReason,
    Guid? OwnerUserId,
    DateTime? QualifiedAt,
    Guid? QualifiedByUserId,
    Guid? ConvertedCompanyId,
    Guid? ConvertedContactId,
    Guid? ConvertedOpportunityId,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ClientIp = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? ClientUserAgent = null,

    byte[]? RowVersion = null);
