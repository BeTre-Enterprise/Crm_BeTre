using BeTre.Leads.Application.Modules.Communication.Interfaces;
using BeTre.Leads.Domain.Communication.Automation;
using BeTre.Leads.Domain.ImportantDates;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Communication.Repositories;

public sealed class AutomationRepository : IAutomationRepository
{
    private readonly LeadsDbContext _db;

    public AutomationRepository(LeadsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AutomationRule>> ListRulesAsync(
        bool? onlyActive,
        CancellationToken ct)
    {
        var query = _db.AutomationRules.AsQueryable();

        if (onlyActive is true) query = query.Where(x => x.IsActive);
        if (onlyActive is false) query = query.Where(x => !x.IsActive);

        return await query.OrderBy(x => x.Name).ToListAsync(ct);
    }

    public Task<AutomationRule?> FindRuleAsync(Guid id, CancellationToken ct) =>
        _db.AutomationRules.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddRuleAsync(AutomationRule rule, CancellationToken ct) =>
        await _db.AutomationRules.AddAsync(rule, ct);

    public async Task<IReadOnlyList<AutomationTarget>> FindCandidatesAsync(
        ImportantDateType type,
        int month,
        CancellationToken ct)
    {
        var dates = await _db.ImportantDates
            .AsNoTracking()
            .Where(date => date.IsActive && date.Type == type && date.Month == month)
            .Select(date => new
            {
                date.Id,
                date.ContactId,
                date.CompanyId,
                date.Day,
                date.Month,
                date.Year,
            })
            .ToListAsync(ct);

        if (dates.Count == 0) return Array.Empty<AutomationTarget>();

        var contactIds = dates.Where(d => d.ContactId != null).Select(d => d.ContactId!.Value).ToHashSet();
        var companyIds = dates.Where(d => d.CompanyId != null).Select(d => d.CompanyId!.Value).ToHashSet();

        var contacts = await _db.Contacts
            .AsNoTracking()
            .Where(contact => contactIds.Contains(contact.Id))
            .Select(contact => new
            {
                contact.Id,
                contact.CompanyId,
                contact.Name,
                contact.Email,
                contact.WhatsApp,
            })
            .ToListAsync(ct);

        var primaries = await _db.Contacts
            .AsNoTracking()
            .Where(contact => companyIds.Contains(contact.CompanyId) && contact.IsPrimary)
            .Select(contact => new
            {
                contact.Id,
                contact.CompanyId,
                contact.Name,
                contact.Email,
                contact.WhatsApp,
            })
            .ToListAsync(ct);

        var allCompanyIds = companyIds
            .Concat(contacts.Select(contact => contact.CompanyId))
            .ToHashSet();

        var companyNames = await _db.Companies
            .AsNoTracking()
            .Where(company => allCompanyIds.Contains(company.Id))
            .Select(company => new { company.Id, company.Name })
            .ToDictionaryAsync(company => company.Id, company => company.Name, ct);

        var contactById = contacts.ToDictionary(contact => contact.Id);
        var primaryByCompany = primaries
            .GroupBy(contact => contact.CompanyId)
            .ToDictionary(group => group.Key, group => group.First());

        var targets = new List<AutomationTarget>(dates.Count);

        foreach (var date in dates)
        {
            if (date.ContactId is { } contactId)
            {
                if (!contactById.TryGetValue(contactId, out var contact)) continue;

                targets.Add(new AutomationTarget(
                    date.Id,
                    contact.Id,
                    contact.CompanyId,
                    contact.Name,
                    contact.Email,
                    contact.WhatsApp,
                    companyNames.GetValueOrDefault(contact.CompanyId),
                    date.Day,
                    date.Month,
                    date.Year));

                continue;
            }

            if (date.CompanyId is not { } companyId) continue;

            primaryByCompany.TryGetValue(companyId, out var primary);

            targets.Add(new AutomationTarget(
                date.Id,
                primary?.Id,
                companyId,
                primary?.Name ?? string.Empty,
                primary?.Email,
                primary?.WhatsApp,
                companyNames.GetValueOrDefault(companyId),
                date.Day,
                date.Month,
                date.Year));
        }

        return targets;
    }

    public async Task<AutomationTarget?> FindRecipientAsync(Guid contactId, CancellationToken ct)
    {
        var contact = await _db.Contacts
            .AsNoTracking()
            .Where(x => x.Id == contactId)
            .Select(x => new { x.Id, x.CompanyId, x.Name, x.Email, x.WhatsApp })
            .FirstOrDefaultAsync(ct);

        if (contact is null) return null;

        var companyName = await _db.Companies
            .AsNoTracking()
            .Where(company => company.Id == contact.CompanyId)
            .Select(company => company.Name)
            .FirstOrDefaultAsync(ct);

        return new AutomationTarget(
            Guid.Empty,
            contact.Id,
            contact.CompanyId,
            contact.Name,
            contact.Email,
            contact.WhatsApp,
            companyName,
            1,
            1,
            null);
    }

    public Task<CommunicationDelivery?> FindDeliveryAsync(Guid id, CancellationToken ct) =>
        _db.CommunicationDeliveries.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<CommunicationDelivery>> ListDeliveriesAsync(
        Guid? ruleId,
        DeliveryStatus? status,
        int take,
        CancellationToken ct)
    {
        var query = _db.CommunicationDeliveries.AsNoTracking().AsQueryable();

        if (ruleId is { } rule) query = query.Where(x => x.RuleId == rule);
        if (status is { } state) query = query.Where(x => x.Status == state);

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .Take(take)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlySet<string>> ExistingKeysAsync(
        IReadOnlyCollection<string> keys,
        CancellationToken ct)
    {
        if (keys.Count == 0) return new HashSet<string>(StringComparer.Ordinal);

        var found = await _db.CommunicationDeliveries
            .AsNoTracking()
            .Where(delivery => keys.Contains(delivery.IdempotencyKey))
            .Select(delivery => delivery.IdempotencyKey)
            .ToListAsync(ct);

        return found.ToHashSet(StringComparer.Ordinal);
    }

    public async Task AddDeliveryAsync(CommunicationDelivery delivery, CancellationToken ct) =>
        await _db.CommunicationDeliveries.AddAsync(delivery, ct);

    public async Task<IReadOnlyDictionary<Guid, string>> RuleNamesAsync(
        IReadOnlyCollection<Guid> ruleIds,
        CancellationToken ct)
    {
        if (ruleIds.Count == 0) return new Dictionary<Guid, string>();

        return await _db.AutomationRules
            .AsNoTracking()
            .Where(rule => ruleIds.Contains(rule.Id))
            .ToDictionaryAsync(rule => rule.Id, rule => rule.Name, ct);
    }
}
