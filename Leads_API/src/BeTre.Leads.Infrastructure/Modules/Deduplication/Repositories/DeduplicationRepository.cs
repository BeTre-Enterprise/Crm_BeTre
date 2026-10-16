using BeTre.Leads.Application.Modules.Deduplication.Dtos;
using BeTre.Leads.Application.Modules.Deduplication.Interfaces;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Companies;
using BeTre.Leads.Domain.Contacts;
using BeTre.Leads.Domain.Deduplication;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Deduplication.Repositories;

public sealed class DeduplicationRepository : IDeduplicationRepository
{
    private readonly LeadsDbContext _ctx;

    private static DuplicateCandidateDto Describe(
        Guid id,
        string entityType,
        string displayName,
        IReadOnlyCollection<string> reasons,
        DateTime createdAt,
        Guid? ownerUserId)
    {
        var confidence = DuplicateSignals.Assess(reasons);

        return new DuplicateCandidateDto(
            id,
            entityType,
            displayName,
            reasons,
            createdAt,
            ownerUserId,
            confidence,
            DuplicateSignals.RecommendedAction(confidence));
    }

    public DeduplicationRepository(LeadsDbContext ctx)
    {
        _ctx = ctx;
    }

    public Task<Lead?> GetLeadAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.Leads.AsQueryable() : _ctx.Leads.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<Company?> GetCompanyAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.Companies.AsQueryable() : _ctx.Companies.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<Contact?> GetContactAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.Contacts.AsQueryable() : _ctx.Contacts.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyCollection<DuplicateCandidateDto>> FindLeadDuplicatesAsync(
        LeadIdentity identity,
        CancellationToken ct)
    {
        var sourceEmail = DuplicateNormalizer.Email(identity.Email);
        var sourcePhone = DuplicateNormalizer.Phone(identity.Phone);
        var sourceName = DuplicateNormalizer.Text(identity.Name);
        var sourceCompany = DuplicateNormalizer.Text(identity.Company);

        if (sourceEmail is null && sourcePhone is null && (sourceName is null || sourceCompany is null))
            return [];

        var excludeId = identity.ExcludeId;

        var candidates = await _ctx.Leads.AsNoTracking()
            .Where(x => excludeId == null || x.Id != excludeId)
            .Where(x =>
                (sourceEmail != null && x.NormalizedEmail == sourceEmail) ||
                (sourcePhone != null && x.NormalizedPhone == sourcePhone) ||
                (sourceName != null && sourceCompany != null
                    && x.NormalizedName == sourceName && x.NormalizedCompany == sourceCompany))
            .ToArrayAsync(ct);

        return candidates
            .Select(candidate =>
            {
                var reasons = new List<string>();

                if (sourceEmail is not null && candidate.NormalizedEmail == sourceEmail)
                    reasons.Add("email");

                if (sourcePhone is not null && candidate.NormalizedPhone == sourcePhone)
                    reasons.Add("phone");

                if (sourceName is not null &&
                    sourceCompany is not null &&
                    candidate.NormalizedName == sourceName &&
                    candidate.NormalizedCompany == sourceCompany)
                {
                    reasons.Add("name_company");
                }

                return (candidate, reasons);
            })
            .Where(x => x.reasons.Count > 0)
            .Select(x => Describe(x.candidate.Id, "Lead", x.candidate.Name, x.reasons, x.candidate.CreatedAt, x.candidate.OwnerUserId))
            .OrderByDescending(x => x.CreatedAt)
            .ToArray();
    }

    public async Task<IReadOnlyCollection<DuplicateCandidateDto>> FindCompanyDuplicatesAsync(
        CompanyIdentity identity,
        CancellationToken ct)
    {
        var sourceCnpj = string.IsNullOrWhiteSpace(identity.Cnpj) ? null : identity.Cnpj;
        var sourceName = DuplicateNormalizer.Text(identity.Name);
        var sourceTradeName = DuplicateNormalizer.Text(identity.TradeName);
        var sourceDomain = DuplicateNormalizer.DomainOf(identity.Website);

        if (sourceCnpj is null && sourceName is null && sourceTradeName is null && sourceDomain is null)
            return [];

        var excludeId = identity.ExcludeId;

        var candidates = await _ctx.Companies.AsNoTracking()
            .Where(x => excludeId == null || x.Id != excludeId)
            .Where(x =>
                (sourceCnpj != null && x.Cnpj == sourceCnpj) ||
                (sourceName != null && (x.NormalizedName == sourceName || x.NormalizedTradeName == sourceName)) ||
                (sourceTradeName != null && (x.NormalizedTradeName == sourceTradeName || x.NormalizedName == sourceTradeName)) ||
                (sourceDomain != null && x.NormalizedDomain == sourceDomain))
            .ToArrayAsync(ct);

        return candidates
            .Select(candidate =>
            {
                var reasons = new List<string>();

                if (sourceCnpj is not null && sourceCnpj == candidate.Cnpj)
                    reasons.Add("cnpj");

                if (sourceName is not null && sourceName == candidate.NormalizedName)
                    reasons.Add("name");

                if (sourceTradeName is not null && sourceTradeName == candidate.NormalizedTradeName)
                    reasons.Add("tradeName");

                if (sourceName is not null && sourceName == candidate.NormalizedTradeName)
                    reasons.Add("name_tradeName");

                if (sourceTradeName is not null && sourceTradeName == candidate.NormalizedName)
                    reasons.Add("tradeName_name");

                if (sourceDomain is not null && sourceDomain == candidate.NormalizedDomain)
                    reasons.Add("domain");

                return (candidate, reasons);
            })
            .Where(x => x.reasons.Count > 0)
            .Select(x => Describe(x.candidate.Id, "Company", x.candidate.Name, x.reasons, x.candidate.CreatedAt, x.candidate.OwnerUserId))
            .OrderByDescending(x => x.CreatedAt)
            .ToArray();
    }

    public async Task<IReadOnlyCollection<DuplicateCandidateDto>> FindContactDuplicatesAsync(
        ContactIdentity identity,
        CancellationToken ct)
    {
        var sourceEmail = DuplicateNormalizer.Email(identity.Email);
        var sourcePhone = DuplicateNormalizer.Phone(identity.Phone);
        var sourceWhatsApp = DuplicateNormalizer.Phone(identity.WhatsApp);
        var sourceName = DuplicateNormalizer.Text(identity.Name);

        if (sourceEmail is null && sourcePhone is null && sourceWhatsApp is null && sourceName is null)
            return [];

        var excludeId = identity.ExcludeId;
        var companyId = identity.CompanyId;

        var candidates = await _ctx.Contacts.AsNoTracking()
            .Where(x => (excludeId == null || x.Id != excludeId) && x.CompanyId == companyId)
            .Where(x =>
                (sourceEmail != null && x.NormalizedEmail == sourceEmail) ||
                (sourcePhone != null && (x.NormalizedPhone == sourcePhone || x.NormalizedWhatsApp == sourcePhone)) ||
                (sourceWhatsApp != null && (x.NormalizedWhatsApp == sourceWhatsApp || x.NormalizedPhone == sourceWhatsApp)) ||
                (sourceName != null && x.NormalizedName == sourceName))
            .ToArrayAsync(ct);

        return candidates
            .Select(candidate =>
            {
                var reasons = new List<string>();

                if (sourceEmail is not null && sourceEmail == candidate.NormalizedEmail)
                    reasons.Add("email_company");

                if (sourcePhone is not null && sourcePhone == candidate.NormalizedPhone)
                    reasons.Add("phone");

                if (sourceWhatsApp is not null && sourceWhatsApp == candidate.NormalizedWhatsApp)
                    reasons.Add("whatsApp");

                if (sourcePhone is not null && sourcePhone == candidate.NormalizedWhatsApp)
                    reasons.Add("phone_whatsApp");

                if (sourceWhatsApp is not null && sourceWhatsApp == candidate.NormalizedPhone)
                    reasons.Add("whatsApp_phone");

                if (sourceName is not null && sourceName == candidate.NormalizedName)
                    reasons.Add("name_company");

                return (candidate, reasons);
            })
            .Where(x => x.reasons.Count > 0)
            .Select(x => Describe(x.candidate.Id, "Contact", x.candidate.Name, x.reasons, x.candidate.CreatedAt, x.candidate.OwnerUserId))
            .OrderByDescending(x => x.CreatedAt)
            .ToArray();
    }

    public async Task<IReadOnlyDictionary<string, int>> CountLeadRelationshipsAsync(Guid loserId, CancellationToken ct) =>
        new Dictionary<string, int>
        {
            ["activities"] = await _ctx.Activities.CountAsync(x => x.LeadId == loserId, ct),
        };

    public async Task<IReadOnlyDictionary<string, int>> CountCompanyRelationshipsAsync(Guid loserId, CancellationToken ct) =>
        new Dictionary<string, int>
        {
            ["contacts"] = await _ctx.Contacts.CountAsync(x => x.CompanyId == loserId, ct),
            ["opportunities"] = await _ctx.Opportunities.CountAsync(x => x.CompanyId == loserId, ct),
            ["activities"] = await _ctx.Activities.CountAsync(x => x.CompanyId == loserId, ct),
        };

    public async Task<IReadOnlyDictionary<string, int>> CountContactRelationshipsAsync(Guid loserId, CancellationToken ct) =>
        new Dictionary<string, int>
        {
            ["opportunities"] = await _ctx.Opportunities.CountAsync(x => x.PrimaryContactId == loserId, ct),
            ["activities"] = await _ctx.Activities.CountAsync(x => x.ContactId == loserId, ct),
        };

    public async Task<IReadOnlyDictionary<string, int>> ReassignLeadRelationshipsAsync(Guid loserId, Guid winnerId, CancellationToken ct)
    {
        var activities = await _ctx.Activities.Where(x => x.LeadId == loserId).ToArrayAsync(ct);
        foreach (var activity in activities)
        {
            activity.ReassignLinks(
                activity.CompanyId,
                activity.ContactId,
                activity.OpportunityId,
                winnerId);
        }

        return new Dictionary<string, int> { ["activities"] = activities.Length };
    }

    public async Task<IReadOnlyDictionary<string, int>> ReassignCompanyRelationshipsAsync(Guid loserId, Guid winnerId, CancellationToken ct)
    {
        var contacts = await _ctx.Contacts.Where(x => x.CompanyId == loserId).ToArrayAsync(ct);
        foreach (var contact in contacts)
        {
            contact.Update(
                winnerId,
                contact.Name,
                contact.Email,
                contact.Phone,
                contact.WhatsApp,
                contact.Title,
                contact.IsPrimary,
                contact.Notes,
                contact.OwnerUserId);
        }

        var opportunities = await _ctx.Opportunities.Where(x => x.CompanyId == loserId).ToArrayAsync(ct);
        foreach (var opportunity in opportunities)
            opportunity.ReassignCompany(winnerId);

        var activities = await _ctx.Activities.Where(x => x.CompanyId == loserId).ToArrayAsync(ct);
        foreach (var activity in activities)
        {
            activity.ReassignLinks(
                winnerId,
                activity.ContactId,
                activity.OpportunityId,
                activity.LeadId);
        }

        return new Dictionary<string, int>
        {
            ["contacts"] = contacts.Length,
            ["opportunities"] = opportunities.Length,
            ["activities"] = activities.Length
        };
    }

    public async Task<IReadOnlyDictionary<string, int>> ReassignContactRelationshipsAsync(Guid loserId, Guid winnerId, CancellationToken ct)
    {
        var opportunities = await _ctx.Opportunities.Where(x => x.PrimaryContactId == loserId).ToArrayAsync(ct);
        foreach (var opportunity in opportunities)
            opportunity.ReassignPrimaryContact(winnerId);

        var activities = await _ctx.Activities.Where(x => x.ContactId == loserId).ToArrayAsync(ct);
        foreach (var activity in activities)
        {
            activity.ReassignLinks(
                activity.CompanyId,
                winnerId,
                activity.OpportunityId,
                activity.LeadId);
        }

        return new Dictionary<string, int>
        {
            ["opportunities"] = opportunities.Length,
            ["activities"] = activities.Length
        };
    }
}
