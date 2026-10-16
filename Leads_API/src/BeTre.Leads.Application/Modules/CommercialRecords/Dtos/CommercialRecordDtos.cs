namespace BeTre.Leads.Application.Modules.CommercialRecords.Dtos;

public sealed record NoteListRequest(
    string entityType = "",
    Guid entityId = default,
    int page = 1,
    int pageSize = 20);

public sealed record NoteCreateRequest(
    string entityType,
    Guid entityId,
    string text);

public sealed record NoteDto(
    Guid id,
    string entityType,
    Guid entityId,
    string text,
    Guid createdByUserId,
    string? createdByName,
    string? createdByEmail,
    DateTime createdAt,
    DateTime? updatedAt);

public sealed record AttachmentMetadataListRequest(
    string entityType = "",
    Guid entityId = default,
    int page = 1,
    int pageSize = 20);

public sealed record AttachmentMetadataCreateRequest(
    string entityType,
    Guid entityId,
    string fileName,
    string contentType,
    long sizeBytes,
    string? externalReference,
    string? notes);

public sealed record AttachmentUploadRequest(
    string entityType,
    Guid entityId,
    string fileName,
    string? declaredContentType,
    byte[] content,
    string? externalReference,
    string? notes);

public sealed record AttachmentMetadataDto(
    Guid id,
    string entityType,
    Guid entityId,
    string fileName,
    string contentType,
    long sizeBytes,

    bool hasContent,

    string? checksum,
    string? externalReference,
    Guid uploadedByUserId,
    string? uploadedByName,
    string? uploadedByEmail,
    DateTime createdAt,
    string? notes);

public sealed record AttachmentContent(Stream Content, string FileName, string ContentType);

public sealed record AttachmentPolicyDto(
    long MaxFileSizeBytes,
    IReadOnlyCollection<string> AllowedExtensions,
    IReadOnlyCollection<string> AllowedContentTypes);
