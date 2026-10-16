using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.CommercialRecords;

public sealed class AttachmentMetadata
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string EntityType { get; private set; } = default!;
    public Guid EntityId { get; private set; }
    public string FileName { get; private set; } = default!;
    public string ContentType { get; private set; } = default!;
    public long SizeBytes { get; private set; }
    public string? StorageKey { get; private set; }
    public string? ExternalReference { get; private set; }

    public string? Checksum { get; private set; }

    public Guid UploadedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public string? Notes { get; private set; }

    private AttachmentMetadata() { }

    public static AttachmentMetadata Create(
        string entityType,
        Guid entityId,
        string fileName,
        string contentType,
        long sizeBytes,
        string? storageKey,
        string? externalReference,
        Guid uploadedByUserId,
        string? notes,
        string? checksum = null)
    {
        if (string.IsNullOrWhiteSpace(entityType))
            throw new DomainException("EntityType e obrigatorio.");

        if (entityId == Guid.Empty)
            throw new DomainException("EntityId e obrigatorio.");

        if (string.IsNullOrWhiteSpace(fileName))
            throw new DomainException("FileName e obrigatorio.");

        if (string.IsNullOrWhiteSpace(contentType))
            throw new DomainException("ContentType e obrigatorio.");

        if (sizeBytes < 0)
            throw new DomainException("SizeBytes invalido.");

        if (uploadedByUserId == Guid.Empty)
            throw new DomainException("UploadedByUserId e obrigatorio.");

        return new AttachmentMetadata
        {
            Id = Guid.NewGuid(),
            EntityType = entityType.Trim(),
            EntityId = entityId,
            FileName = fileName.Trim(),
            ContentType = contentType.Trim(),
            SizeBytes = sizeBytes,
            StorageKey = TrimToNull(storageKey),
            Checksum = TrimToNull(checksum)?.ToLowerInvariant(),
            ExternalReference = TrimToNull(externalReference),
            UploadedByUserId = uploadedByUserId,
            CreatedAt = DateTime.UtcNow,
            Notes = TrimToNull(notes)
        };
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
