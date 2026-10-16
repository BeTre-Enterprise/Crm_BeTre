namespace BeTre.Leads.Domain.Audit;

public sealed class AuditLog
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public DateTime OccurredAt { get; private set; } = DateTime.UtcNow;
    public Guid? ActorUserId { get; private set; }
    public string? ActorEmail { get; private set; }
    public string Action { get; private set; } = default!;
    public string EntityType { get; private set; } = default!;
    public string? EntityId { get; private set; }
    public string RequestId { get; private set; } = default!;
    public string TraceId { get; private set; } = default!;
    public string? Ip { get; private set; }
    public string? UserAgent { get; private set; }
    public string? OldValuesJson { get; private set; }
    public string? NewValuesJson { get; private set; }
    public string? MetadataJson { get; private set; }

    private AuditLog() { }

    public static AuditLog Create(
        string action,
        string entityType,
        string requestId,
        string traceId,
        Guid? actorUserId = null,
        string? actorEmail = null,
        string? entityId = null,
        string? ip = null,
        string? userAgent = null,
        string? oldValuesJson = null,
        string? newValuesJson = null,
        string? metadataJson = null)
    {
        if (string.IsNullOrWhiteSpace(action))
            throw new ArgumentException("Audit action is required.", nameof(action));

        if (string.IsNullOrWhiteSpace(entityType))
            throw new ArgumentException("Audit entity type is required.", nameof(entityType));

        if (string.IsNullOrWhiteSpace(requestId))
            throw new ArgumentException("Audit request id is required.", nameof(requestId));

        if (string.IsNullOrWhiteSpace(traceId))
            throw new ArgumentException("Audit trace id is required.", nameof(traceId));

        return new AuditLog
        {
            Id = Guid.NewGuid(),
            OccurredAt = DateTime.UtcNow,
            ActorUserId = actorUserId,
            ActorEmail = string.IsNullOrWhiteSpace(actorEmail) ? null : actorEmail.Trim().ToLowerInvariant(),
            Action = action.Trim(),
            EntityType = entityType.Trim(),
            EntityId = string.IsNullOrWhiteSpace(entityId) ? null : entityId.Trim(),
            RequestId = requestId.Trim(),
            TraceId = traceId.Trim(),
            Ip = string.IsNullOrWhiteSpace(ip) ? null : ip.Trim(),
            UserAgent = string.IsNullOrWhiteSpace(userAgent) ? null : userAgent.Trim(),
            OldValuesJson = oldValuesJson,
            NewValuesJson = newValuesJson,
            MetadataJson = metadataJson
        };
    }
}
