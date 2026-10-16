using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.CommercialRecords;

public sealed class Note
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string EntityType { get; private set; } = default!;
    public Guid EntityId { get; private set; }
    public string Text { get; private set; } = default!;
    public Guid CreatedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    private Note() { }

    public static Note Create(string entityType, Guid entityId, string text, Guid createdByUserId)
    {
        if (string.IsNullOrWhiteSpace(entityType))
            throw new DomainException("EntityType e obrigatorio.");

        if (entityId == Guid.Empty)
            throw new DomainException("EntityId e obrigatorio.");

        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Text e obrigatorio.");

        if (createdByUserId == Guid.Empty)
            throw new DomainException("CreatedByUserId e obrigatorio.");

        return new Note
        {
            Id = Guid.NewGuid(),
            EntityType = entityType.Trim(),
            EntityId = entityId,
            Text = text.Trim(),
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void SoftDelete()
    {
        if (IsDeleted)
            return;

        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
    }

}
