using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Opportunities;

public sealed class OpportunityTimelineEvent
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid OpportunityId { get; private set; }
    public string Type { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public Guid AuthorUserId { get; private set; }
    public string? Channel { get; private set; }
    public Guid? AttachmentId { get; private set; }
    public string? MetadataJson { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    private OpportunityTimelineEvent() { }

    public static OpportunityTimelineEvent Create(
        Guid opportunityId,
        string type,
        string title,
        string? description,
        DateTime? occurredAt,
        Guid authorUserId,
        string? channel,
        Guid? attachmentId,
        string? metadataJson)
    {
        if (opportunityId == Guid.Empty)
            throw new DomainException("OpportunityId e obrigatorio.");
        if (authorUserId == Guid.Empty)
            throw new DomainException("AuthorUserId e obrigatorio.");
        if (string.IsNullOrWhiteSpace(type))
            throw new DomainException("Tipo do evento e obrigatorio.");
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Titulo do evento e obrigatorio.");

        return new OpportunityTimelineEvent
        {
            Id = Guid.NewGuid(),
            OpportunityId = opportunityId,
            Type = type.Trim(),
            Title = title.Trim(),
            Description = TrimToNull(description),
            OccurredAt = occurredAt?.ToUniversalTime() ?? DateTime.UtcNow,
            AuthorUserId = authorUserId,
            Channel = TrimToNull(channel),
            AttachmentId = attachmentId,
            MetadataJson = TrimToNull(metadataJson),
            CreatedAt = DateTime.UtcNow
        };
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
