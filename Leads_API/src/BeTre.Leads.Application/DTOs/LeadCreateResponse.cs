using BeTre.Leads.Domain.Leads;

namespace BeTre.Leads.Application.DTOs;

public readonly record struct LeadCreateResponse(
    Guid Id,
    LeadStatus Status,
    DateTime ReceivedAt);
