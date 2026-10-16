using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Proposals.Documents;
using BeTre.Leads.Application.Modules.Proposals.Dtos;
using BeTre.Leads.Application.Modules.Proposals.Interfaces;
using BeTre.Leads.Domain.Estimates;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Proposals.Repositories;

public sealed class ProposalRepository : IProposalRepository
{
    private readonly LeadsDbContext _ctx;

    public ProposalRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task AddAsync(Proposal proposal, CancellationToken ct)
    {
        if (proposal is null) throw new ArgumentNullException(nameof(proposal));
        return _ctx.Proposals.AddAsync(proposal, ct).AsTask();
    }

    public async Task<PagedResult<ProposalDto>> SearchAsync(ProposalListRequest request, CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);

        var proposals = request.includeRemoved
            ? _ctx.Proposals.IgnoreQueryFilters().AsNoTracking().AsQueryable()
            : _ctx.Proposals.AsNoTracking().AsQueryable();

        if (request.opportunityId is not null)
            proposals = proposals.Where(x => x.OpportunityId == request.opportunityId);

        if (request.status is not null)
            proposals = proposals.Where(x => x.Status == request.status);

        var query = ApplySort(proposals, request.sortBy, request.sortDir)
            .Select(x => new ProposalDto(
                x.Id,
                x.OpportunityId,
                x.Version,
                x.Status,
                x.ValidUntil,
                x.SentAt,
                x.AcceptedAt,
                x.RejectedAt,
                x.RejectedReason,
                x.Notes,
                x.TotalCost,
                x.Currency,
                x.MarkupPercent,
                x.GrossPrice,
                x.DiscountAmount,
                x.DiscountDescription,
                x.AdjustmentAmount,
                x.AdjustmentDescription,
                x.ShowItemUnitPrices,
                x.ShowItemTotals,
                x.ShowMarkup,
                x.ShowInternalCosts,
                x.ReturnedToDraftAt,
                x.ReturnToDraftReason,
                x.CancelledAt,
                x.CancelReason,
                x.IsDeleted,
                x.DeletedAt,
                x.DeleteReason,
                x.FinalPrice,
                x.Total,
                x.CreatedAt,
                x.UpdatedAt,
                x.RowVersion));

        var total = await proposals.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<ProposalDto>(items, total, page, pageSize);
    }

    public Task<Proposal?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.Proposals.AsQueryable() : _ctx.Proposals.AsNoTracking();
        return query
            .Include(x => x.Items)
            .Include(x => x.Sections)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<Proposal?> GetByIdIncludingRemovedAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking
            ? _ctx.Proposals.IgnoreQueryFilters().AsQueryable()
            : _ctx.Proposals.IgnoreQueryFilters().AsNoTracking();

        return query
            .Include(x => x.Items)
            .Include(x => x.Sections)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<ProposalHardDeleteFacts?> GetHardDeleteFactsAsync(Guid id, CancellationToken ct)
    {
        var proposal = await _ctx.Proposals.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Status, x.SentAt })
            .SingleOrDefaultAsync(ct);

        if (proposal is null)
            return null;

        var originatedRevision = await _ctx.Proposals.IgnoreQueryFilters().AsNoTracking()
            .AnyAsync(x => x.DerivedFromProposalId == id, ct);

        var documents = await _ctx.AttachmentMetadata.AsNoTracking()
            .CountAsync(
                x => x.EntityType == TimelineEntityTypes.Proposal && x.EntityId == id,
                ct);

        return new ProposalHardDeleteFacts(
            proposal.Status,
            proposal.SentAt,
            originatedRevision,
            documents);
    }

    public async Task<ProposalDocumentParty?> GetDocumentPartyAsync(Guid opportunityId, CancellationToken ct)
    {
        var party = await (
            from opportunity in _ctx.Opportunities.AsNoTracking()
            join company in _ctx.Companies.AsNoTracking() on opportunity.CompanyId equals company.Id into companies
            from company in companies.DefaultIfEmpty()
            join contact in _ctx.Contacts.AsNoTracking() on opportunity.PrimaryContactId equals contact.Id into contacts
            from contact in contacts.DefaultIfEmpty()
            where opportunity.Id == opportunityId
            select new ProposalDocumentParty(
                company != null ? company.Name : null,
                contact != null ? contact.Name : null,
                opportunity.Title))
            .SingleOrDefaultAsync(ct);

        return party;
    }

    public void Remove(Proposal proposal)
    {
        ArgumentNullException.ThrowIfNull(proposal);

        var projection = _ctx.ProposalVersions.Local.FirstOrDefault(x => x.Id == proposal.Id)
            ?? _ctx.ProposalVersions.FirstOrDefault(x => x.Id == proposal.Id);

        if (projection is not null)
            _ctx.ProposalVersions.Remove(projection);

        _ctx.Proposals.Remove(proposal);
    }

    public Task<Opportunity?> GetOpportunityByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.Opportunities.AsQueryable() : _ctx.Opportunities.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<ProposalDetailsDto?> GetDetailsByIdAsync(
        Guid id,
        CancellationToken ct,
        bool includeRemoved = false)
    {
        var source = includeRemoved
            ? _ctx.Proposals.IgnoreQueryFilters().AsNoTracking()
            : _ctx.Proposals.AsNoTracking();

        var proposal = await source.SingleOrDefaultAsync(x => x.Id == id, ct);

        if (proposal is null)
            return null;

        var items = await (
            from item in _ctx.ProposalItems.AsNoTracking()
            join catalog in _ctx.ServiceCatalogItems.AsNoTracking() on item.ServiceCatalogItemId equals catalog.Id into catalogs
            from catalog in catalogs.DefaultIfEmpty()
            where item.ProposalId == id
            orderby item.SortOrder, item.Id

            select new ProposalItemDto(
                item.Id,
                item.ServiceCatalogItemId,
                item.ServiceCatalogName ?? (catalog == null ? null : catalog.Name),
                item.Title,
                item.Description,
                item.Quantity,
                item.UnitPrice,
                item.Total,
                item.Nature.ToString(),
                item.ServiceCatalogCode,
                item.RecurrenceFrequency == null ? null : item.RecurrenceFrequency.ToString(),
                item.RecurrenceInterval,
                item.RecurrenceStartAt,
                item.RecurrenceEndAt,
                item.RecurrenceCycleCount,
                item.Nature == BeTre.Leads.Domain.Proposals.ProposalItemNature.Recurring
                    && item.RecurrenceEndAt == null
                    && item.RecurrenceCycleCount == null,
                item.Consideration == null ? null : item.Consideration.ToString()))
            .ToListAsync(ct);

        var sections = await _ctx.ProposalSections.AsNoTracking()
            .Where(section => section.ProposalId == id)
            .OrderBy(section => section.SortOrder)
            .Select(section => new ProposalSectionDto(
                section.Id,
                section.Title,
                section.Content,
                section.SortOrder,
                section.IsActive,
                section.Type))
            .ToListAsync(ct);

        return new ProposalDetailsDto(
            proposal.Id,
            proposal.OpportunityId,
            proposal.Version,
            proposal.Status,
            proposal.ValidUntil,
            proposal.SentAt,
            proposal.AcceptedAt,
            proposal.RejectedAt,
            proposal.RejectedReason,
            proposal.Notes,
            proposal.TotalCost,
            proposal.Currency,
            proposal.MarkupPercent,
            proposal.GrossPrice,
            proposal.DiscountAmount,
            proposal.DiscountDescription,
            proposal.AdjustmentAmount,
            proposal.AdjustmentDescription,
            proposal.ShowItemUnitPrices,
            proposal.ShowItemTotals,
            proposal.ShowMarkup,
            proposal.ShowInternalCosts,
            proposal.ReturnedToDraftAt,
            proposal.ReturnToDraftReason,
            proposal.CancelledAt,
            proposal.CancelReason,
            proposal.IsDeleted,
            proposal.DeletedAt,
            proposal.DeleteReason,
            proposal.FinalPrice,
            proposal.Total,
            proposal.CreatedAt,
            proposal.UpdatedAt,
            proposal.RowVersion,
            items,
            sections);
    }

    public async Task<IReadOnlyList<ProposalVersionSummaryDto>> GetVersionSummariesAsync(
        Guid opportunityId,
        CancellationToken ct)
    {
        return await _ctx.Proposals.AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId)
            .OrderBy(x => x.Version)
            .Select(x => new ProposalVersionSummaryDto(
                x.Id,
                x.Version,
                x.Status.ToString(),
                x.FinalPrice,
                x.Currency,
                x.ValidUntil,
                x.SentAt,
                x.AcceptedAt,
                x.RejectedAt,
                x.RejectedReason,
                x.CancelledAt,
                x.CancelReason,
                x.DerivedFromProposalId,
                x.RevisionReason,
                x.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<(Guid Id, int Version)?> GetAcceptedVersionAsync(Guid opportunityId, CancellationToken ct)
    {
        var accepted = await _ctx.Proposals.AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId && x.Status == ProposalStatus.Accepted)
            .OrderBy(x => x.Version)
            .Select(x => new { x.Id, x.Version })
            .FirstOrDefaultAsync(ct);

        return accepted is null ? null : (accepted.Id, accepted.Version);
    }

    public async Task<(Guid Id, int Version)?> GetOpenDraftAsync(Guid opportunityId, CancellationToken ct)
    {
        var draft = await _ctx.Proposals.AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId && x.Status == ProposalStatus.Draft)
            .OrderBy(x => x.Version)
            .Select(x => new { x.Id, x.Version })
            .FirstOrDefaultAsync(ct);

        return draft is null ? null : (draft.Id, draft.Version);
    }

    public async Task<int> GetNextVersionAsync(Guid opportunityId, CancellationToken ct)
    {
        var current = await _ctx.Proposals.AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId)
            .Select(x => (int?)x.Version)
            .MaxAsync(ct);

        return (current ?? 0) + 1;
    }

    public Task<bool> OpportunityExistsAsync(Guid opportunityId, CancellationToken ct)
    {
        return _ctx.Opportunities.AnyAsync(x => x.Id == opportunityId, ct);
    }

    public Task<bool> ServiceCatalogItemExistsAsync(Guid id, CancellationToken ct)
    {
        return _ctx.ServiceCatalogItems.AnyAsync(x => x.Id == id, ct);
    }

    public Task<Estimate?> GetEstimateByIdAsync(Guid id, CancellationToken ct)
    {
        return _ctx.Estimates.AsNoTracking()
            .Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public void RemoveChildren(Proposal proposal)
    {
        _ctx.ProposalItems.RemoveRange(proposal.Items);
        _ctx.ProposalSections.RemoveRange(proposal.Sections);
    }

    public void ClearTracking()
    {
        _ctx.ChangeTracker.Clear();
    }

    public void MarkChildrenAdded(Proposal proposal)
    {
        foreach (var item in proposal.Items)
            _ctx.Entry(item).State = EntityState.Added;
        foreach (var section in proposal.Sections)
            _ctx.Entry(section).State = EntityState.Added;
    }

    private static IQueryable<Proposal> ApplySort(IQueryable<Proposal> query, string? sortBy, string? sortDir)
    {
        var desc = !string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        return (sortBy ?? "createdAt").Trim().ToLowerInvariant() switch
        {
            "version" => desc ? query.OrderByDescending(x => x.Version) : query.OrderBy(x => x.Version),
            "status" => desc ? query.OrderByDescending(x => x.Status) : query.OrderBy(x => x.Status),
            "validuntil" => desc ? query.OrderByDescending(x => x.ValidUntil) : query.OrderBy(x => x.ValidUntil),
            "sentat" => desc ? query.OrderByDescending(x => x.SentAt) : query.OrderBy(x => x.SentAt),
            "acceptedat" => desc ? query.OrderByDescending(x => x.AcceptedAt) : query.OrderBy(x => x.AcceptedAt),
            "rejectedat" => desc ? query.OrderByDescending(x => x.RejectedAt) : query.OrderBy(x => x.RejectedAt),
            "total" => desc ? query.OrderByDescending(x => x.Total) : query.OrderBy(x => x.Total),
            "updatedat" => desc ? query.OrderByDescending(x => x.UpdatedAt) : query.OrderBy(x => x.UpdatedAt),
            _ => desc ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt)
        };
    }
}
