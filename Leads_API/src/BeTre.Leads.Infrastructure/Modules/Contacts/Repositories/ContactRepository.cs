using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Contacts.Dtos;
using BeTre.Leads.Application.Modules.Contacts.Interfaces;
using BeTre.Leads.Domain.Contacts;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Contacts.Repositories;

public sealed class ContactRepository : IContactRepository
{
    private readonly LeadsDbContext _ctx;

    public ContactRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task AddAsync(Contact contact, CancellationToken ct)
    {
        if (contact is null) throw new ArgumentNullException(nameof(contact));
        return _ctx.Contacts.AddAsync(contact, ct).AsTask();
    }

    public async Task<PagedResult<ContactDto>> SearchAsync(ContactListRequest request, CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);

        var query = _ctx.Contacts.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.query))
        {
            var term = request.query.Trim();
            query = query.Where(x =>
                x.Name.Contains(term) ||
                (x.Email != null && x.Email.Contains(term)) ||
                (x.Phone != null && x.Phone.Contains(term)) ||
                (x.WhatsApp != null && x.WhatsApp.Contains(term)) ||
                (x.Title != null && x.Title.Contains(term)));
        }

        if (request.companyId is not null)
            query = query.Where(x => x.CompanyId == request.companyId);

        if (request.ownerId is not null)
            query = query.Where(x => x.OwnerUserId == request.ownerId);

        query = ApplySort(query, request.sortBy, request.sortDir);

        var total = await query.CountAsync(ct);
        var contacts = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        var items = contacts
            .Select(x => new ContactDto(
                x.Id,
                x.CompanyId,
                x.Name,
                x.Email,
                x.GetAdditionalEmails(),
                x.Phone,
                x.WhatsApp,
                x.Title,
                x.IsPrimary,
                x.Notes,
                x.OwnerUserId,
                x.CreatedAt,
                x.UpdatedAt,
                x.RowVersion))
            .ToList();

        return new PagedResult<ContactDto>(items, total, page, pageSize);
    }

    public Task<Contact?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.Contacts.AsQueryable() : _ctx.Contacts.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<bool> CompanyExistsAsync(Guid companyId, CancellationToken ct)
    {
        return _ctx.Companies.AnyAsync(x => x.Id == companyId, ct);
    }

    public Task<bool> UserExistsAsync(Guid userId, CancellationToken ct)
    {
        return _ctx.Users.AnyAsync(x => x.Id == userId && x.IsActive, ct);
    }

    public Task<bool> EmailExistsAsync(Guid companyId, string email, Guid? exceptId, CancellationToken ct)
    {
        return _ctx.Contacts.AnyAsync(x =>
            x.CompanyId == companyId &&
            x.Email == email &&
            (exceptId == null || x.Id != exceptId), ct);
    }

    public async Task ClearPrimaryAsync(Guid companyId, Guid? exceptId, CancellationToken ct)
    {
        var contacts = await _ctx.Contacts
            .Where(x => x.CompanyId == companyId && x.IsPrimary && (exceptId == null || x.Id != exceptId))
            .ToListAsync(ct);

        foreach (var contact in contacts)
            contact.RemovePrimary();
    }

    public void Delete(Contact contact)
    {
        contact.SoftDelete();
    }

    private static IQueryable<Contact> ApplySort(IQueryable<Contact> query, string? sortBy, string? sortDir)
    {
        var desc = !string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        return (sortBy ?? "createdAt").Trim().ToLowerInvariant() switch
        {
            "name" => desc ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name),
            "email" => desc ? query.OrderByDescending(x => x.Email) : query.OrderBy(x => x.Email),
            "phone" => desc ? query.OrderByDescending(x => x.Phone) : query.OrderBy(x => x.Phone),
            "whatsapp" => desc ? query.OrderByDescending(x => x.WhatsApp) : query.OrderBy(x => x.WhatsApp),
            "title" => desc ? query.OrderByDescending(x => x.Title) : query.OrderBy(x => x.Title),
            "companyid" => desc ? query.OrderByDescending(x => x.CompanyId) : query.OrderBy(x => x.CompanyId),
            "owneruserid" => desc ? query.OrderByDescending(x => x.OwnerUserId) : query.OrderBy(x => x.OwnerUserId),
            "isprimary" => desc ? query.OrderByDescending(x => x.IsPrimary) : query.OrderBy(x => x.IsPrimary),
            "updatedat" => desc ? query.OrderByDescending(x => x.UpdatedAt) : query.OrderBy(x => x.UpdatedAt),
            _ => desc ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt)
        };
    }
}
