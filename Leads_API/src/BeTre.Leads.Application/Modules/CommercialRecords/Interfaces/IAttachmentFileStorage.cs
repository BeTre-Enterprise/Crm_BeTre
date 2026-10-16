namespace BeTre.Leads.Application.Modules.CommercialRecords.Interfaces;

public interface IAttachmentFileStorage
{

    Task<StoredAttachmentFile> SaveAsync(
        string entityType,
        Guid entityId,
        string extension,
        byte[] content,
        CancellationToken ct);

    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct);
}

public sealed record StoredAttachmentFile(string StorageKey, long SizeBytes);
