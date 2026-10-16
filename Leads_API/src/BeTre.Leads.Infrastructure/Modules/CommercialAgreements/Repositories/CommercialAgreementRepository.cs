using BeTre.Leads.Application.Modules.CommercialAgreements.Dtos;
using BeTre.Leads.Application.Modules.CommercialAgreements.Interfaces;
using BeTre.Leads.Domain.CommercialAgreements;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.CommercialAgreements.Repositories;

public sealed class CommercialAgreementRepository : ICommercialAgreementRepository
{
    private readonly LeadsDbContext _ctx;

    public CommercialAgreementRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task AddAsync(CommercialAgreement agreement, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(agreement);
        return _ctx.CommercialAgreements.AddAsync(agreement, ct).AsTask();
    }

    public Task<bool> ExistsForProposalAsync(Guid proposalId, CancellationToken ct) =>
        _ctx.CommercialAgreements.AsNoTracking().AnyAsync(x => x.ProposalId == proposalId, ct);

    public Task<CommercialAgreement?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking
            ? _ctx.CommercialAgreements.AsQueryable()
            : _ctx.CommercialAgreements.AsNoTracking();

        return query
            .Include(x => x.Items)
            .Include(x => x.Parties)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<CommercialAgreementDto?> GetDetailsByIdAsync(Guid id, CancellationToken ct)
    {
        var agreement = await GetByIdAsync(id, tracking: false, ct);
        return agreement is null ? null : Map(agreement);
    }

    public async Task<CommercialAgreementDto?> GetByOpportunityAsync(Guid opportunityId, CancellationToken ct)
    {

        var agreement = await _ctx.CommercialAgreements.AsNoTracking()
            .Include(x => x.Items)
            .Include(x => x.Parties)
            .Where(x => x.OpportunityId == opportunityId)
            .OrderByDescending(x => x.AcceptedAt)
            .FirstOrDefaultAsync(ct);

        return agreement is null ? null : Map(agreement);
    }

    public async Task<(Guid CompanyId, string CompanyName, Guid? OwnerUserId, string? OwnerName)?>
        GetClosingContextAsync(Guid opportunityId, CancellationToken ct)
    {
        var context = await (
            from opportunity in _ctx.Opportunities.AsNoTracking()
            join company in _ctx.Companies.AsNoTracking() on opportunity.CompanyId equals company.Id into companies
            from company in companies.DefaultIfEmpty()
            join owner in _ctx.Users.AsNoTracking() on opportunity.OwnerUserId equals owner.Id into owners
            from owner in owners.DefaultIfEmpty()
            where opportunity.Id == opportunityId
            select new
            {
                opportunity.CompanyId,
                CompanyName = company != null ? company.Name : null,
                opportunity.OwnerUserId,
                OwnerName = owner != null ? owner.Name : null
            })
            .SingleOrDefaultAsync(ct);

        return context is null
            ? null
            : (context.CompanyId, context.CompanyName ?? "(sem nome)", context.OwnerUserId, context.OwnerName);
    }

    public async Task<IReadOnlyList<CommercialAgreementParty>> GetPartiesAsync(
        Guid opportunityId,
        CancellationToken ct)
    {
        var stakeholders = await (
            from stakeholder in _ctx.OpportunityStakeholders.AsNoTracking()
            join contact in _ctx.Contacts.AsNoTracking() on stakeholder.ContactId equals contact.Id into contacts
            from contact in contacts.DefaultIfEmpty()
            where stakeholder.OpportunityId == opportunityId
            orderby stakeholder.IsPrimary descending, stakeholder.CreatedAt
            select new
            {
                stakeholder.ContactId,
                ContactName = contact != null ? contact.Name : null,
                stakeholder.Role,
                stakeholder.IsPrimary
            })
            .ToListAsync(ct);

        return stakeholders
            .Select(x => CommercialAgreementParty.Create(
                x.ContactId,
                x.ContactName ?? "(sem nome)",
                x.Role,
                x.IsPrimary))
            .ToList();
    }

    public async Task<Guid> GetProposalIdentityAsync(Guid opportunityId, Guid proposalId, CancellationToken ct)
    {
        var first = await _ctx.Proposals.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId)
            .OrderBy(x => x.Version)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(ct);

        return first ?? proposalId;
    }

    public Task<bool> AttachmentBelongsToAgreementAsync(
        Guid attachmentId,
        CommercialAgreement agreement,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(agreement);

        return _ctx.AttachmentMetadata.AsNoTracking().AnyAsync(
            x => x.Id == attachmentId
                && ((x.EntityType == TimelineEntityTypes.Opportunity && x.EntityId == agreement.OpportunityId)
                    || (x.EntityType == TimelineEntityTypes.Proposal && x.EntityId == agreement.ProposalId)),
            ct);
    }

    private static CommercialAgreementDto Map(CommercialAgreement agreement) =>
        new(
            agreement.Id,
            agreement.ProposalId,
            agreement.ProposalIdentityId,
            agreement.VersionNumber,
            agreement.OpportunityId,
            agreement.CompanyId,
            agreement.CompanyName,
            agreement.OwnerUserId,
            agreement.OwnerName,
            agreement.Currency,
            agreement.TotalCost,
            agreement.MarkupPercent,
            agreement.GrossPrice,
            agreement.DiscountAmount,
            agreement.DiscountDescription,
            agreement.AdjustmentAmount,
            agreement.AdjustmentDescription,
            agreement.FinalPrice,
            agreement.OneTimeTotal,
            agreement.RecurringTotalPerCycle,
            agreement.ValidUntil,
            agreement.Notes,
            agreement.AcceptedAt,
            agreement.AcceptanceMethod.ToString(),
            agreement.AcceptanceContext,
            agreement.LegalDocumentAttachmentId,
            agreement.LegalDocumentAttachedAt,
            agreement.CreatedAt,
            agreement.Items
                .OrderBy(x => x.SortOrder)
                .Select(x => new CommercialAgreementItemDto(
                    x.Id,
                    x.ProposalItemId,
                    x.SortOrder,
                    x.Title,
                    x.Description,
                    x.Nature.ToString(),
                    x.Quantity,
                    x.UnitPrice,
                    x.Total,
                    x.RecurrenceFrequency?.ToString(),
                    x.RecurrenceInterval,
                    x.RecurrenceStartAt,
                    x.RecurrenceEndAt,
                    x.RecurrenceCycleCount,
                    x.IsIndefinite,
                    x.Consideration?.ToString(),
                    x.ServiceCatalogCode,
                    x.ServiceCatalogName))
                .ToList(),
            agreement.Parties
                .OrderByDescending(x => x.IsPrimary)
                .ThenBy(x => x.ContactName)
                .Select(x => new CommercialAgreementPartyDto(
                    x.ContactId,
                    x.ContactName,
                    x.Role.ToString(),
                    x.IsPrimary))
                .ToList());
}
