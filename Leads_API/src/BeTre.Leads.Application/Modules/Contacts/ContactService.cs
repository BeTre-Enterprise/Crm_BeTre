using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Concurrency;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.Contacts.Dtos;
using BeTre.Leads.Application.Modules.Contacts.Interfaces;
using BeTre.Leads.Application.Modules.Timeline.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Domain.Contacts;
using BeTre.Leads.Domain.Timeline;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.Contacts;

public sealed class ContactService : IContactService
{
    private readonly IContactRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly ITimelineWriter _timeline;
    private readonly IValidator<ContactUpsertRequest> _validator;

    public ContactService(
        IContactRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        ITimelineWriter timeline,
        IValidator<ContactUpsertRequest> validator)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _timeline = timeline;
        _validator = validator;
    }

    public Task<PagedResult<ContactDto>> SearchAsync(ContactListRequest request, CancellationToken ct)
    {
        return _repo.SearchAsync(request, ct);
    }

    public Task<PagedResult<ContactDto>> ListByCompanyAsync(Guid companyId, CancellationToken ct)
    {
        return _repo.SearchAsync(new ContactListRequest(companyId: companyId, sortBy: "isPrimary", sortDir: "desc"), ct);
    }

    public async Task<ContactDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var contact = await _repo.GetByIdAsync(id, tracking: false, ct);
        return contact is null ? null : Map(contact);
    }

    public async Task<ContactDto> CreateAsync(ContactUpsertRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, exceptId: null, ct);

        if (request.isPrimary)
            await _repo.ClearPrimaryAsync(request.companyId, exceptId: null, ct);

        var contact = Contact.Create(
            request.companyId,
            request.name,
            request.email,
            request.additionalEmails,
            request.phone,
            request.whatsApp,
            request.title,
            request.isPrimary,
            request.notes,
            request.ownerUserId);

        await _repo.AddAsync(contact, ct);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ContactCreate,
            EntityType: "Contact",
            EntityId: contact.Id.ToString(),
            NewValuesJson: JsonSerializer.Serialize(Map(contact))), ct);

        await RecordAsync(contact, TimelineEventTypes.ContactCreated, "Contato criado", "created", ct);

        return Map(contact);
    }

    public async Task<ContactDto?> UpdateAsync(Guid id, ContactUpsertRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, exceptId: id, ct);

        var contact = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (contact is null)
            return null;

        ConcurrencyGuard.EnsureMatches(request.rowVersion, contact.RowVersion);

        var oldValues = JsonSerializer.Serialize(Map(contact));

        if (request.isPrimary)
            await _repo.ClearPrimaryAsync(request.companyId, exceptId: id, ct);

        contact.Update(
            request.companyId,
            request.name,
            request.email,
            request.additionalEmails,
            request.phone,
            request.whatsApp,
            request.title,
            request.isPrimary,
            request.notes,
            request.ownerUserId);

        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ContactUpdate,
            EntityType: "Contact",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(Map(contact))), ct);

        return Map(contact);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        var contact = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (contact is null)
            return false;

        var oldValues = JsonSerializer.Serialize(Map(contact));
        _repo.Delete(contact);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ContactDelete,
            EntityType: "Contact",
            EntityId: id.ToString(),
            OldValuesJson: oldValues), ct);

        await RecordAsync(contact, TimelineEventTypes.ContactRemoved, "Contato removido", "removed", ct);

        return true;
    }

    private async Task ValidateAsync(ContactUpsertRequest request, Guid? exceptId, CancellationToken ct)
    {
        await _validator.ValidateAndThrowAsync(request, ct);

        if (!await _repo.CompanyExistsAsync(request.companyId, ct))
            throw new ValidationException("CompanyId não encontrado.");

        if (request.ownerUserId is Guid ownerUserId && !await _repo.UserExistsAsync(ownerUserId, ct))
            throw new ValidationException("OwnerUserId não encontrado.");

        var normalizedEmail = Contact.NormalizeEmail(request.email);
        if (normalizedEmail is not null && await _repo.EmailExistsAsync(request.companyId, normalizedEmail, exceptId, ct))
            throw new ValidationException("Email já cadastrado para esta empresa.");
    }

    private static ContactDto Map(Contact contact)
    {
        return new ContactDto(
            contact.Id,
            contact.CompanyId,
            contact.Name,
            contact.Email,
            contact.GetAdditionalEmails(),
            contact.Phone,
            contact.WhatsApp,
            contact.Title,
            contact.IsPrimary,
            contact.Notes,
            contact.OwnerUserId,
            contact.CreatedAt,
            contact.UpdatedAt,
            contact.RowVersion);
    }

    private Task RecordAsync(Contact contact, string type, string title, string stage, CancellationToken ct)
    {
        return _timeline.RecordAsync(new TimelineAppendRequest(
            TimelineEntityTypes.Contact,
            contact.Id,
            type,
            title,
            Summary: contact.Name,
            CompanyId: contact.CompanyId,
            ContactId: contact.Id,
            SourceEventId: $"contact-{stage}:{contact.Id}"), ct);
    }

}
