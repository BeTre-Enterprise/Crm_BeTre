namespace BeTre.Leads.Domain.Leads;

public sealed record LeadCreateParams(
    string Name,
    string Email,
    string Message,
    bool ConsentAccepted,
    string? ConsentVersion,
    string? Phone,
    string? Company,
    string? Subject,
    string? Service,
    string? Source,
    string? Lang,
    string? UtmSource,
    string? UtmMedium,
    string? UtmCampaign,
    string? UtmTerm,
    string? UtmContent,
    string? PagePath,
    string? PageReferrer,
    string? ClientIp,
    string? ClientUserAgent,
    string CaptchaProvider,
    decimal? CaptchaScore,
    decimal? SpamScore
);
