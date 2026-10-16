using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.Opportunities;

namespace BeTre.Leads.Application.Modules.Leads.Dtos;

public sealed record LeadQualifyRequest(
    Guid? ownerUserId,
    LeadQualifyCompanyRequest company,
    LeadQualifyContactRequest contact,
    LeadQualifyOpportunityRequest opportunity);

public sealed record LeadQualifyCompanyRequest(
    Guid? companyId,
    string? name);

public sealed record LeadQualifyContactRequest(
    Guid? contactId,
    string? name,
    string? email);

public sealed record LeadConvertRequest(
    LeadQualifyCompanyRequest company,
    LeadQualifyContactRequest contact,
    Guid? ownerUserId = null,

    bool createOpportunity = true,

    LeadConvertOpportunityRequest? opportunity = null);

public sealed record LeadConvertOpportunityRequest(
    string title,
    Guid? stageId = null,
    Guid? categoryId = null,
    decimal? expectedValue = null,
    decimal? probability = null,
    DateTime? expectedCloseDate = null,
    OpportunityRevenueRecurrence revenueRecurrence = OpportunityRevenueRecurrence.OneTime,

    Guid? sourceId = null);

public sealed record LeadConversionResult(
    Guid LeadId,
    Guid CompanyId,
    Guid ContactId,
    Guid? OpportunityId,
    bool CompanyCreated,
    bool ContactCreated,
    DateTime ConvertedAt,
    string Status,

    Guid ConvertedByUserId = default,

    Guid? OwnerUserId = null,

    Guid? SourceId = null,

    LeadConversionContext? Context = null);

public sealed record LeadConversionContext(

    string? SourceText,
    string? Service,
    string? Subject,
    string? Message,
    string? UtmSource,
    string? UtmMedium,
    string? UtmCampaign,
    string? UtmTerm,
    string? UtmContent,
    string? PagePath,
    string? PageReferrer,
    int Score,
    LeadPriority Priority,
    DateTime CapturedAt);

public sealed record LeadQualifyOpportunityRequest(
    string title,
    Guid? stageId,
    decimal? expectedValue,
    decimal? probability);

public sealed record LeadQualificationResponse(
    Guid LeadId,
    Guid CompanyId,
    Guid ContactId,
    Guid OpportunityId,
    DateTime QualifiedAt,
    string Status);
