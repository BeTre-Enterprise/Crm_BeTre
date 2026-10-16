namespace BeTre.Leads.Application.Audit.Dtos;

public sealed record AuditWriteRequest(
    string Action,
    string EntityType,
    string? EntityId = null,
    string? OldValuesJson = null,
    string? NewValuesJson = null,
    string? MetadataJson = null,
    Guid? ActorUserId = null,
    string? ActorEmail = null);
