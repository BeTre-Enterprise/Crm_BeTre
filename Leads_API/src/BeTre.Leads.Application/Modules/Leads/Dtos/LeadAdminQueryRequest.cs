using BeTre.Leads.Domain.Leads;

namespace BeTre.Leads.Application.Modules.Leads.Dtos;

public sealed record LeadAdminQueryRequest(
    int page = 1,
    int pageSize = 20,
    LeadStatus? status = null,
    DateTime? from = null,
    DateTime? to = null,
    string? source = null,
    string? service = null,
    string? company = null,
    Guid? ownerId = null,

    bool? unassigned = null,

    Guid? sourceId = null,

    LeadPriority? priority = null,

    int? minScore = null,

    int? staleForDays = null,

    string? sortBy = null,
    string? sortDir = null);
