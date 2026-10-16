namespace BeTre.Leads.Application.Audit.Dtos;

public sealed record AuditLogQueryRequest(
    int page = 1,
    int pageSize = 20,
    string? entityType = null,
    string? entityId = null,
    Guid? actorUserId = null,
    DateTime? from = null,
    DateTime? to = null,
    string? action = null,
    string? sortBy = null,
    string? sortDir = null);
