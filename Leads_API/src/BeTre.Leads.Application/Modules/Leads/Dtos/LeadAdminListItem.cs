using BeTre.Leads.Domain.Leads;

namespace BeTre.Leads.Application.Modules.Leads.Dtos;

public sealed record LeadAdminListItem(
    Guid Id,
    string Name,
    string Email,
    string? Phone,
    string? Company,
    string? Service,
    string? Source,

    Guid? SourceId,
    LeadStatus Status,

    LeadPriority Priority,

    int Score,

    Guid? OwnerUserId,
    DateTime CreatedAt,
    DateTime? UpdatedAt,

    DateTime? LastInteractionAt = null,

    DateTime? NextActivityAt = null);
