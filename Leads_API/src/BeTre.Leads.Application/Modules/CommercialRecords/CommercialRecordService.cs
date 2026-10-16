using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.CommercialRecords.Dtos;
using BeTre.Leads.Application.Modules.CommercialRecords.Interfaces;
using BeTre.Leads.Application.Modules.Timeline.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Domain.CommercialRecords;
using BeTre.Leads.Domain.Timeline;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.CommercialRecords;

public sealed class CommercialRecordService : ICommercialRecordService
{
    private readonly ICommercialRecordRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly ITimelineWriter _timeline;
    private readonly IValidator<NoteCreateRequest> _noteValidator;
    private readonly IValidator<AttachmentMetadataCreateRequest> _attachmentValidator;
    private readonly IAttachmentFileStorage _attachmentStorage;

    public CommercialRecordService(
        ICommercialRecordRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        ITimelineWriter timeline,
        IValidator<NoteCreateRequest> noteValidator,
        IValidator<AttachmentMetadataCreateRequest> attachmentValidator,
        IAttachmentFileStorage attachmentStorage)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _timeline = timeline;
        _noteValidator = noteValidator;
        _attachmentValidator = attachmentValidator;
        _attachmentStorage = attachmentStorage;
    }

    public async Task<PagedResult<NoteDto>> SearchNotesAsync(NoteListRequest request, CancellationToken ct)
    {
        var normalized = await ValidateLinkedEntityAsync(request.entityType, request.entityId, ct);
        return await _repo.SearchNotesAsync(request with { entityType = normalized, page = NormalizePage(request.page), pageSize = NormalizePageSize(request.pageSize) }, ct);
    }

    public async Task<NoteDto> CreateNoteAsync(Guid actorUserId, NoteCreateRequest request, CancellationToken ct)
    {
        if (actorUserId == Guid.Empty || !await _repo.UserExistsAsync(actorUserId, ct))
            throw new UnauthorizedAccessException("Usuario autenticado invalido.");

        await _noteValidator.ValidateAndThrowAsync(request, ct);
        var entityType = await ValidateLinkedEntityAsync(request.entityType, request.entityId, ct);

        var note = Note.Create(entityType, request.entityId, request.text, actorUserId);
        await _repo.AddNoteAsync(note, ct);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.NoteCreate,
            EntityType: entityType,
            EntityId: request.entityId.ToString(),
            MetadataJson: JsonSerializer.Serialize(new
            {
                noteId = note.Id,
                textLength = note.Text.Length
            })), ct);

        await RecordAsync(entityType, request.entityId, TimelineEventTypes.Note,
            "Nota interna adicionada", null, $"note:{note.Id}", ct);

        return await _repo.GetNoteDtoByIdAsync(note.Id, ct)
            ?? throw new InvalidOperationException("Nota criada nao encontrada.");
    }

    public async Task<PagedResult<AttachmentMetadataDto>> SearchAttachmentMetadataAsync(AttachmentMetadataListRequest request, CancellationToken ct)
    {
        var normalized = await ValidateLinkedEntityAsync(request.entityType, request.entityId, ct);
        return await _repo.SearchAttachmentMetadataAsync(request with { entityType = normalized, page = NormalizePage(request.page), pageSize = NormalizePageSize(request.pageSize) }, ct);
    }

    public Task<AttachmentMetadataDto?> GetAttachmentMetadataAsync(Guid id, CancellationToken ct)
    {
        return id == Guid.Empty
            ? Task.FromResult<AttachmentMetadataDto?>(null)
            : _repo.GetAttachmentMetadataDtoByIdAsync(id, ct);
    }

    public async Task<AttachmentMetadataDto> CreateAttachmentMetadataAsync(Guid actorUserId, AttachmentMetadataCreateRequest request, CancellationToken ct)
    {
        if (actorUserId == Guid.Empty || !await _repo.UserExistsAsync(actorUserId, ct))
            throw new UnauthorizedAccessException("Usuario autenticado invalido.");

        await _attachmentValidator.ValidateAndThrowAsync(request, ct);
        var entityType = await ValidateLinkedEntityAsync(request.entityType, request.entityId, ct);

        var attachment = AttachmentMetadata.Create(
            entityType,
            request.entityId,
            AttachmentPolicy.SafeDisplayName(request.fileName),
            request.contentType,
            request.sizeBytes,
            storageKey: null,
            request.externalReference,
            actorUserId,
            request.notes);

        await _repo.AddAttachmentMetadataAsync(attachment, ct);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.AttachmentMetadataCreate,
            EntityType: entityType,
            EntityId: request.entityId.ToString(),
            MetadataJson: JsonSerializer.Serialize(new
            {
                attachmentId = attachment.Id,
                attachment.FileName,
                attachment.ContentType,
                attachment.SizeBytes,
                hasStorageKey = attachment.StorageKey is not null,
                hasExternalReference = attachment.ExternalReference is not null
            })), ct);

        await RecordAsync(entityType, request.entityId, TimelineEventTypes.Attachment,
            $"Arquivo anexado: {attachment.FileName}", attachment.Id, $"attachment:{attachment.Id}", ct);

        return await _repo.GetAttachmentMetadataDtoByIdAsync(attachment.Id, ct)
            ?? throw new InvalidOperationException("Attachment metadata criado nao encontrado.");
    }

    public async Task<AttachmentMetadataDto> UploadAttachmentAsync(
        Guid actorUserId,
        AttachmentUploadRequest request,
        CancellationToken ct)
    {
        if (actorUserId == Guid.Empty || !await _repo.UserExistsAsync(actorUserId, ct))
            throw new UnauthorizedAccessException("Usuario autenticado invalido.");

        var entityType = await ValidateLinkedEntityAsync(request.entityType, request.entityId, ct);
        var displayName = AttachmentPolicy.SafeDisplayName(request.fileName);

        var verdict = AttachmentPolicy.Evaluate(displayName, request.declaredContentType, request.content);
        if (!verdict.Accepted)
            throw new ValidationException(DescribeRejection(verdict.Reason, displayName));

        var stored = await _attachmentStorage.SaveAsync(
            entityType,
            request.entityId,
            AttachmentPolicy.ExtensionOf(displayName),
            request.content,
            ct);

        var attachment = AttachmentMetadata.Create(
            entityType,
            request.entityId,
            displayName,
            verdict.ContentType,
            stored.SizeBytes,
            stored.StorageKey,
            request.externalReference,
            actorUserId,
            request.notes,
            AttachmentPolicy.Checksum(request.content));

        await _repo.AddAttachmentMetadataAsync(attachment, ct);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.AttachmentUpload,
            EntityType: entityType,
            EntityId: request.entityId.ToString(),
            MetadataJson: JsonSerializer.Serialize(new
            {
                attachmentId = attachment.Id,
                attachment.FileName,
                attachment.ContentType,
                attachment.SizeBytes,
                attachment.Checksum
            })), ct);

        return await _repo.GetAttachmentMetadataDtoByIdAsync(attachment.Id, ct)
            ?? throw new InvalidOperationException("Attachment metadata criado nao encontrado.");
    }

    public async Task<AttachmentContent?> OpenAttachmentForDownloadAsync(Guid id, CancellationToken ct)
    {
        var metadata = await GetAttachmentMetadataAsync(id, ct);
        if (metadata is null)
            return null;

        var storageKey = await _repo.GetAttachmentStorageKeyAsync(id, ct);
        if (string.IsNullOrWhiteSpace(storageKey))
            return null;

        var stream = await _attachmentStorage.OpenReadAsync(storageKey, ct);
        if (stream is null)
            return null;

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.AttachmentDownload,
            EntityType: metadata.entityType,
            EntityId: metadata.entityId.ToString(),
            MetadataJson: JsonSerializer.Serialize(new
            {
                attachmentId = metadata.id,
                metadata.fileName,
                metadata.sizeBytes,
                metadata.checksum
            })), ct);

        return new AttachmentContent(stream, metadata.fileName, metadata.contentType);
    }

    private static string DescribeRejection(AttachmentPolicy.RejectionReason reason, string fileName) => reason switch
    {
        AttachmentPolicy.RejectionReason.Empty =>
            "Arquivo vazio.",
        AttachmentPolicy.RejectionReason.TooLarge =>
            $"Arquivo maior que o limite de {AttachmentPolicy.MaxFileSizeBytes / (1024 * 1024)} MB.",
        AttachmentPolicy.RejectionReason.ExtensionNotAllowed =>
            $"Tipo de arquivo nao permitido: {AttachmentPolicy.ExtensionOf(fileName)}.",
        AttachmentPolicy.RejectionReason.ContentTypeMismatch =>
            "O tipo declarado nao corresponde a extensao do arquivo.",
        AttachmentPolicy.RejectionReason.SignatureMismatch =>
            "O conteudo do arquivo nao corresponde a extensao declarada.",
        _ => "Arquivo invalido.",
    };

    private async Task<string> ValidateLinkedEntityAsync(string entityType, Guid entityId, CancellationToken ct)
    {
        if (!TimelineEntityTypes.TryNormalize(entityType, out var normalized))
            throw new ValidationException($"EntityType deve ser um dos valores suportados: {string.Join(", ", TimelineEntityTypes.Supported)}.");

        if (entityId == Guid.Empty)
            throw new ValidationException("EntityId e obrigatorio.");

        if (!await _repo.LinkedEntityExistsAsync(normalized, entityId, ct))
            throw new ValidationException("Entidade vinculada nao encontrada.");

        return normalized;
    }

    private static int NormalizePage(int page) => page < 1 ? 1 : page;

    private static int NormalizePageSize(int pageSize) => pageSize switch
    {
        < 1 => 20,
        > 100 => 100,
        _ => pageSize
    };

    private Task RecordAsync(
        string entityType,
        Guid entityId,
        string type,
        string title,
        Guid? attachmentId,
        string sourceEventId,
        CancellationToken ct)
    {
        return _timeline.RecordAsync(new TimelineAppendRequest(
            entityType,
            entityId,
            type,
            title,
            LeadId: entityType == TimelineEntityTypes.Lead ? entityId : null,
            CompanyId: entityType == TimelineEntityTypes.Company ? entityId : null,
            ContactId: entityType == TimelineEntityTypes.Contact ? entityId : null,
            OpportunityId: entityType == TimelineEntityTypes.Opportunity ? entityId : null,
            AttachmentId: attachmentId,
            SourceEventId: sourceEventId), ct);
    }

}
