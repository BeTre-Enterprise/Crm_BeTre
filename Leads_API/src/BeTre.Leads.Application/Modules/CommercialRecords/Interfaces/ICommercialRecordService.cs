using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.CommercialRecords.Dtos;

namespace BeTre.Leads.Application.Modules.CommercialRecords.Interfaces;

public interface ICommercialRecordService
{
    Task<PagedResult<NoteDto>> SearchNotesAsync(NoteListRequest request, CancellationToken ct);
    Task<NoteDto> CreateNoteAsync(Guid actorUserId, NoteCreateRequest request, CancellationToken ct);
    Task<PagedResult<AttachmentMetadataDto>> SearchAttachmentMetadataAsync(AttachmentMetadataListRequest request, CancellationToken ct);
    Task<AttachmentMetadataDto?> GetAttachmentMetadataAsync(Guid id, CancellationToken ct);
    Task<AttachmentMetadataDto> CreateAttachmentMetadataAsync(Guid actorUserId, AttachmentMetadataCreateRequest request, CancellationToken ct);
    Task<AttachmentMetadataDto> UploadAttachmentAsync(Guid actorUserId, AttachmentUploadRequest request, CancellationToken ct);
    Task<AttachmentContent?> OpenAttachmentForDownloadAsync(Guid id, CancellationToken ct);
}
