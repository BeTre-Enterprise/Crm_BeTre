using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.CommercialRecords.Dtos;
using BeTre.Leads.Application.Modules.CommercialRecords.Interfaces;
using BeTre.Leads.Domain.CommercialRecords;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.CommercialRecords.Repositories;

public sealed class CommercialRecordRepository : ICommercialRecordRepository
{
    private readonly LeadsDbContext _ctx;

    public CommercialRecordRepository(LeadsDbContext ctx)
    {
        _ctx = ctx;
    }

    public Task AddNoteAsync(Note note, CancellationToken ct)
    {
        return _ctx.Notes.AddAsync(note, ct).AsTask();
    }

    public Task<NoteDto?> GetNoteDtoByIdAsync(Guid id, CancellationToken ct)
    {
        return (
                from note in _ctx.Notes.AsNoTracking()
                where note.Id == id
                join user in _ctx.Users.AsNoTracking() on note.CreatedByUserId equals user.Id into users
                from user in users.DefaultIfEmpty()
                select new NoteDto(
                    note.Id,
                    note.EntityType,
                    note.EntityId,
                    note.Text,
                    note.CreatedByUserId,
                    user == null ? null : user.Name,
                    user == null ? null : user.Email,
                    note.CreatedAt,
                    note.UpdatedAt))
            .SingleOrDefaultAsync(ct);
    }

    public async Task<PagedResult<NoteDto>> SearchNotesAsync(NoteListRequest request, CancellationToken ct)
    {
        var query = _ctx.Notes.AsNoTracking()
            .Where(x => !x.IsDeleted && x.EntityType == request.entityType && x.EntityId == request.entityId);

        var total = await query.CountAsync(ct);
        var items = await (
                from note in query
                join user in _ctx.Users.AsNoTracking() on note.CreatedByUserId equals user.Id into users
                from user in users.DefaultIfEmpty()
                orderby note.CreatedAt descending
                select new NoteDto(
                    note.Id,
                    note.EntityType,
                    note.EntityId,
                    note.Text,
                    note.CreatedByUserId,
                    user == null ? null : user.Name,
                    user == null ? null : user.Email,
                    note.CreatedAt,
                    note.UpdatedAt))
            .Skip((request.page - 1) * request.pageSize)
            .Take(request.pageSize)
            .ToListAsync(ct);

        return new PagedResult<NoteDto>(items, total, request.page, request.pageSize);
    }

    public Task AddAttachmentMetadataAsync(AttachmentMetadata attachment, CancellationToken ct)
    {
        return _ctx.AttachmentMetadata.AddAsync(attachment, ct).AsTask();
    }

    public Task<string?> GetAttachmentStorageKeyAsync(Guid id, CancellationToken ct) =>
        _ctx.AttachmentMetadata
            .AsNoTracking()
            .Where(attachment => attachment.Id == id)
            .Select(attachment => attachment.StorageKey)
            .SingleOrDefaultAsync(ct);

    public Task<AttachmentMetadataDto?> GetAttachmentMetadataDtoByIdAsync(Guid id, CancellationToken ct)
    {
        return (
                from attachment in _ctx.AttachmentMetadata.AsNoTracking()
                where attachment.Id == id
                join user in _ctx.Users.AsNoTracking() on attachment.UploadedByUserId equals user.Id into users
                from user in users.DefaultIfEmpty()
                select new AttachmentMetadataDto(
                    attachment.Id,
                    attachment.EntityType,
                    attachment.EntityId,
                    attachment.FileName,
                    attachment.ContentType,
                    attachment.SizeBytes,
                    attachment.StorageKey != null,
                    attachment.Checksum,
                    attachment.ExternalReference,
                    attachment.UploadedByUserId,
                    user == null ? null : user.Name,
                    user == null ? null : user.Email,
                    attachment.CreatedAt,
                    attachment.Notes))
            .SingleOrDefaultAsync(ct);
    }

    public async Task<PagedResult<AttachmentMetadataDto>> SearchAttachmentMetadataAsync(AttachmentMetadataListRequest request, CancellationToken ct)
    {
        var query = _ctx.AttachmentMetadata.AsNoTracking()
            .Where(x => x.EntityType == request.entityType && x.EntityId == request.entityId);

        var total = await query.CountAsync(ct);
        var items = await (
                from attachment in query
                join user in _ctx.Users.AsNoTracking() on attachment.UploadedByUserId equals user.Id into users
                from user in users.DefaultIfEmpty()
                orderby attachment.CreatedAt descending
                select new AttachmentMetadataDto(
                    attachment.Id,
                    attachment.EntityType,
                    attachment.EntityId,
                    attachment.FileName,
                    attachment.ContentType,
                    attachment.SizeBytes,
                    attachment.StorageKey != null,
                    attachment.Checksum,
                    attachment.ExternalReference,
                    attachment.UploadedByUserId,
                    user == null ? null : user.Name,
                    user == null ? null : user.Email,
                    attachment.CreatedAt,
                    attachment.Notes))
            .Skip((request.page - 1) * request.pageSize)
            .Take(request.pageSize)
            .ToListAsync(ct);

        return new PagedResult<AttachmentMetadataDto>(items, total, request.page, request.pageSize);
    }

    public Task<bool> LinkedEntityExistsAsync(string entityType, Guid entityId, CancellationToken ct)
    {
        return entityType switch
        {
            TimelineEntityTypes.Lead => _ctx.Leads.AnyAsync(x => x.Id == entityId, ct),
            TimelineEntityTypes.Company => _ctx.Companies.AnyAsync(x => x.Id == entityId && !x.IsDeleted, ct),
            TimelineEntityTypes.Contact => _ctx.Contacts.AnyAsync(x => x.Id == entityId && !x.IsDeleted, ct),
            TimelineEntityTypes.Opportunity => _ctx.Opportunities.AnyAsync(x => x.Id == entityId && !x.IsDeleted, ct),
            TimelineEntityTypes.Estimate => _ctx.Estimates.AnyAsync(x => x.Id == entityId && !x.IsDeleted, ct),
            TimelineEntityTypes.Proposal => _ctx.Proposals.AnyAsync(x => x.Id == entityId && !x.IsDeleted, ct),
            _ => Task.FromResult(false)
        };
    }

    public Task<bool> UserExistsAsync(Guid userId, CancellationToken ct)
    {
        return _ctx.Users.AnyAsync(x => x.Id == userId && x.IsActive, ct);
    }
}
