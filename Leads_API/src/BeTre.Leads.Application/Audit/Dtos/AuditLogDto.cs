namespace BeTre.Leads.Application.Audit.Dtos;

public sealed record AuditLogDto(
    Guid Id,
    DateTime OccurredAt,
    Guid? ActorUserId,
    string? ActorEmail,
    string Action,
    string EntityType,
    string? EntityId,
    string RequestId,
    string TraceId,
    string? Ip,
    string? UserAgent,
    string? OldValuesJson,
    string? NewValuesJson,
    string? MetadataJson);
