namespace BeTre.Leads.Application.DTOs;

public sealed record LeadCreateRequest(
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
    string? lang,
    string? utmSource,
    string? utmMedium,
    string? utmCampaign,
    string? utmTerm,
    string? utmContent,
    PageDto? page,
    ClientDto? client,
    string captchaToken
);
