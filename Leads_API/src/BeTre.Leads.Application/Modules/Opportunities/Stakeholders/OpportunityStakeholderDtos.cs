using BeTre.Leads.Domain.Opportunities.Stakeholders;

namespace BeTre.Leads.Application.Modules.Opportunities.Stakeholders;

public sealed record OpportunityStakeholderDto(
    Guid Id,
    Guid OpportunityId,
    Guid ContactId,
    string ContactName,
    string? ContactTitle,
    string? ContactEmail,
    string? ContactPhone,
    OpportunityStakeholderRole Role,
    bool IsPrimary,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record OpportunityStakeholderUpsertRequest(
    Guid contactId,
    OpportunityStakeholderRole role,
    bool isPrimary = false,
    string? notes = null);
