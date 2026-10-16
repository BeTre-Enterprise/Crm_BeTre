using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Leads.Dtos;
using BeTre.Leads.Application.Modules.Leads.Interfaces;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Leads.Repositories;

public sealed class LeadRepository : ILeadRepository
{
    private readonly LeadsDbContext _ctx;

    public LeadRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task AddAsync(Lead lead, CancellationToken ct)
    {
        if (lead is null) throw new ArgumentNullException(nameof(lead));
        return _ctx.Leads.AddAsync(lead, ct).AsTask();
    }

    public async Task<PagedResult<LeadAdminListItem>> SearchAdminAsync(LeadAdminQueryRequest request, CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);

        var query = _ctx.Leads.AsNoTracking().AsQueryable();

        if (request.status is not null)
            query = query.Where(x => x.Status == request.status);

        if (request.from is not null)
            query = query.Where(x => x.CreatedAt >= request.from);

        if (request.to is not null)
            query = query.Where(x => x.CreatedAt <= request.to);

        if (!string.IsNullOrWhiteSpace(request.source))
            query = query.Where(x => x.Source != null && x.Source.Contains(request.source));

        if (!string.IsNullOrWhiteSpace(request.service))
            query = query.Where(x => x.Service != null && x.Service.Contains(request.service));

        if (!string.IsNullOrWhiteSpace(request.company))
            query = query.Where(x => x.Company != null && x.Company.Contains(request.company));

        if (request.ownerId is not null)
            query = query.Where(x => x.OwnerUserId == request.ownerId);

        if (request.unassigned == true)
            query = query.Where(x => x.OwnerUserId == null);

        if (request.sourceId is not null)
            query = query.Where(x => x.SourceId == request.sourceId);

        if (request.priority is not null)
            query = query.Where(x => x.Priority == request.priority);

        if (request.minScore is not null)
            query = query.Where(x => x.Score >= request.minScore);

        if (request.staleForDays is > 0)
        {
            var cutoff = DateTime.UtcNow.AddDays(-request.staleForDays.Value);

            query = query.Where(x =>
                x.CreatedAt <= cutoff &&
                !_ctx.Activities.Any(a =>
                    a.LeadId == x.Id &&
                    (a.CompletedAt ?? a.OccurredAt ?? a.CreatedAt) > cutoff));
        }

        query = ApplySort(query, request.sortBy, request.sortDir);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new LeadAdminListItem(
                x.Id,
                x.Name,
                x.Email.Value,
                x.Phone,
                x.Company,
                x.Service,
                x.Source,
                x.SourceId,
                x.Status,
                x.Priority,
                x.Score,
                x.OwnerUserId,
                x.CreatedAt,
                x.UpdatedAt,

                _ctx.Activities
                    .Where(a => a.LeadId == x.Id)
                    .Max(a => (DateTime?)(a.CompletedAt ?? a.OccurredAt ?? a.CreatedAt)),

                _ctx.Activities
                    .Where(a => a.LeadId == x.Id && a.Status == ActivityStatus.Open && a.DueAt != null)
                    .Min(a => a.DueAt)))
            .ToListAsync(ct);

        return new PagedResult<LeadAdminListItem>(items, total, page, pageSize);
    }

    public Task<Lead?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.Leads.AsQueryable() : _ctx.Leads.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<bool> UserExistsAsync(Guid userId, CancellationToken ct)
    {
        return _ctx.Users.AnyAsync(x => x.Id == userId && x.IsActive, ct);
    }

    public void Delete(Lead lead)
    {
        lead.SoftDelete();
    }

    public async Task<DateTime?> LastInteractionAtAsync(Guid leadId, CancellationToken ct)
    {
        var moments = await _ctx.Activities
            .AsNoTracking()
            .Where(x => x.LeadId == leadId)
            .Select(x => x.CompletedAt ?? x.OccurredAt ?? x.CreatedAt)
            .ToListAsync(ct);

        return moments.Count == 0 ? null : moments.Max();
    }

    public async Task<IReadOnlyList<LeadAdminListItem>> FindConvertedIntoAsync(
        Guid? companyId,
        Guid? contactId,
        Guid? opportunityId,
        CancellationToken ct)
    {
        if (companyId is null && contactId is null && opportunityId is null)
            return [];

        var query = _ctx.Leads.AsNoTracking().AsQueryable();

        if (companyId is not null)
            query = query.Where(x => x.ConvertedCompanyId == companyId);

        if (contactId is not null)
            query = query.Where(x => x.ConvertedContactId == contactId);

        if (opportunityId is not null)
            query = query.Where(x => x.ConvertedOpportunityId == opportunityId);

        return await query
            .OrderByDescending(x => x.QualifiedAt)
            .Select(x => new LeadAdminListItem(
                x.Id,
                x.Name,
                x.Email.Value,
                x.Phone,
                x.Company,
                x.Service,
                x.Source,
                x.SourceId,
                x.Status,
                x.Priority,
                x.Score,
                x.OwnerUserId,
                x.CreatedAt,
                x.UpdatedAt,

                _ctx.Activities
                    .Where(a => a.LeadId == x.Id)
                    .Max(a => (DateTime?)(a.CompletedAt ?? a.OccurredAt ?? a.CreatedAt)),

                _ctx.Activities
                    .Where(a => a.LeadId == x.Id && a.Status == ActivityStatus.Open && a.DueAt != null)
                    .Min(a => a.DueAt)))
            .ToListAsync(ct);
    }

    public Task<int> CountForRescoreAsync(int currentVersion, CancellationToken ct) =>
        _ctx.Leads.CountAsync(x => x.ScoreVersion != currentVersion, ct);

    public async Task<IReadOnlyList<Lead>> ListForRescoreAsync(
        int currentVersion,
        int limit,
        CancellationToken ct)
    {
        return await _ctx.Leads
            .Where(x => x.ScoreVersion != currentVersion)
            .OrderBy(x => x.CreatedAt)
            .Take(limit)
            .ToListAsync(ct);
    }

    private static IQueryable<Lead> ApplySort(IQueryable<Lead> query, string? sortBy, string? sortDir)
    {
        var desc = !string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        return (sortBy ?? "createdAt").Trim().ToLowerInvariant() switch
        {
            "name" => desc ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name),
            "email" => desc ? query.OrderByDescending(x => x.Email) : query.OrderBy(x => x.Email),
            "company" => desc ? query.OrderByDescending(x => x.Company) : query.OrderBy(x => x.Company),
            "service" => desc ? query.OrderByDescending(x => x.Service) : query.OrderBy(x => x.Service),
            "source" => desc ? query.OrderByDescending(x => x.Source) : query.OrderBy(x => x.Source),
            "status" => desc ? query.OrderByDescending(x => x.Status) : query.OrderBy(x => x.Status),

            "priority" => desc
                ? query.OrderByDescending(x => x.Priority).ThenByDescending(x => x.Score).ThenByDescending(x => x.CreatedAt)
                : query.OrderBy(x => x.Priority).ThenBy(x => x.Score).ThenBy(x => x.CreatedAt),
            "score" => desc
                ? query.OrderByDescending(x => x.Score).ThenByDescending(x => x.CreatedAt)
                : query.OrderBy(x => x.Score).ThenBy(x => x.CreatedAt),
            "updatedat" => desc ? query.OrderByDescending(x => x.UpdatedAt) : query.OrderBy(x => x.UpdatedAt),
            _ => desc ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt)
        };
    }
}
