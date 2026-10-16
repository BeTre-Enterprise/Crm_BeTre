using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.CommercialRecords.Dtos;
using BeTre.Leads.Domain.CommercialRecords;

namespace BeTre.Leads.Application.Modules.CommercialRecords.Interfaces;

public interface ICommercialRecordRepository
{
    Task AddNoteAsync(Note note, CancellationToken ct);
    Task<NoteDto?> GetNoteDtoByIdAsync(Guid id, CancellationToken ct);
    Task<PagedResult<NoteDto>> SearchNotesAsync(NoteListRequest request, CancellationToken ct);
    Task AddAttachmentMetadataAsync(AttachmentMetadata attachment, CancellationToken ct);
    Task<AttachmentMetadataDto?> GetAttachmentMetadataDtoByIdAsync(Guid id, CancellationToken ct);

    Task<string?> GetAttachmentStorageKeyAsync(Guid id, CancellationToken ct);
    Task<PagedResult<AttachmentMetadataDto>> SearchAttachmentMetadataAsync(AttachmentMetadataListRequest request, CancellationToken ct);
    Task<bool> LinkedEntityExistsAsync(string entityType, Guid entityId, CancellationToken ct);
    Task<bool> UserExistsAsync(Guid userId, CancellationToken ct);
}
