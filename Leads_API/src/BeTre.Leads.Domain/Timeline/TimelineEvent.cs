using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Timeline;

public sealed class TimelineEvent
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public string SubjectType { get; private set; } = default!;
    public Guid SubjectId { get; private set; }

    public Guid? LeadId { get; private set; }
    public Guid? CompanyId { get; private set; }
    public Guid? ContactId { get; private set; }
    public Guid? OpportunityId { get; private set; }

    public string Type { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public string? Summary { get; private set; }
    public string? Channel { get; private set; }
    public DateTime OccurredAt { get; private set; }

    public Guid? ActorUserId { get; private set; }

    public Guid? AttachmentId { get; private set; }
    public string? MetadataJson { get; private set; }

    public bool IsSensitive { get; private set; }

    public string? SourceEventId { get; private set; }

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    private TimelineEvent() { }

    public static TimelineEvent Create(
        string subjectType,
        Guid subjectId,
        string type,
        string title,
        string? summary = null,
        DateTime? occurredAt = null,
        Guid? actorUserId = null,
        string? channel = null,
        Guid? leadId = null,
        Guid? companyId = null,
        Guid? contactId = null,
        Guid? opportunityId = null,
        Guid? attachmentId = null,
        string? metadataJson = null,
        bool isSensitive = false,
        string? sourceEventId = null)
    {
        if (!TimelineEntityTypes.TryNormalize(subjectType, out var normalizedSubject))
            throw new DomainException($"Tipo de entidade invalido para a timeline: {subjectType}.");

        if (subjectId == Guid.Empty)
            throw new DomainException("O evento precisa dizer de qual registro ele fala.");

        if (!TimelineEventTypes.IsSupported(type))
            throw new DomainException($"Tipo de evento fora do catalogo da timeline: {type}.");

        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Titulo do evento e obrigatorio.");

        var normalizedChannel = TimelineChannels.Normalize(channel);
        if (normalizedChannel is "")
            throw new DomainException($"Canal invalido para a timeline: {channel}.");

        var moment = (occurredAt ?? DateTime.UtcNow).ToUniversalTime();

        if (moment > DateTime.UtcNow.AddMinutes(5))
            throw new DomainException("A timeline registra o que aconteceu; use uma atividade para o que ainda vai acontecer.");

        return new TimelineEvent
        {
            Id = Guid.NewGuid(),
            SubjectType = normalizedSubject,
            SubjectId = subjectId,
            Type = type,
            Title = title.Trim(),
            Summary = TrimToNull(summary),
            Channel = normalizedChannel,
            OccurredAt = moment,
            ActorUserId = actorUserId == Guid.Empty ? null : actorUserId,
            LeadId = Normalize(leadId),
            CompanyId = Normalize(companyId),
            ContactId = Normalize(contactId),
            OpportunityId = Normalize(opportunityId),
            AttachmentId = Normalize(attachmentId),
            MetadataJson = TrimToNull(metadataJson),
            IsSensitive = isSensitive,
            SourceEventId = TrimToNull(sourceEventId),
            CreatedAt = DateTime.UtcNow
        };
    }

    private static Guid? Normalize(Guid? value) => value == Guid.Empty ? null : value;

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
