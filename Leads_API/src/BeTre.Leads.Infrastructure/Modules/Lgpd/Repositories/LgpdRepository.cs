using System.Globalization;
using BeTre.Leads.Application.Modules.Lgpd.Dtos;
using BeTre.Leads.Application.Modules.Lgpd.Interfaces;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Contacts;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using DomainEmail = BeTre.Leads.Domain.Shared.ValueObjects.Email;

namespace BeTre.Leads.Infrastructure.Modules.Lgpd.Repositories;

public sealed class LgpdRepository : ILgpdRepository
{
    private readonly LeadsDbContext _ctx;
    private readonly IConfiguration _configuration;

    public LgpdRepository(LeadsDbContext ctx, IConfiguration configuration)
    {
        _ctx = ctx;
        _configuration = configuration;
    }

    public async Task<DataSubjectExportResponse> ExportByEmailAsync(string normalizedEmail, CancellationToken ct)
    {
        var leads = await FilterLeadsByEmail(_ctx.Leads
            .IgnoreQueryFilters()
            .AsNoTracking(), normalizedEmail)
            .ToListAsync(ct);

        var contacts = await _ctx.Contacts
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Email == normalizedEmail)
            .ToListAsync(ct);

        var companyIds = contacts.Select(x => x.CompanyId)
            .Concat(leads.Where(x => x.ConvertedCompanyId.HasValue).Select(x => x.ConvertedCompanyId!.Value))
            .Distinct()
            .ToArray();

        var contactIds = contacts.Select(x => x.Id)
            .Concat(leads.Where(x => x.ConvertedContactId.HasValue).Select(x => x.ConvertedContactId!.Value))
            .Distinct()
            .ToArray();

        var leadIds = leads.Select(x => x.Id).Distinct().ToArray();
        var convertedOpportunityIds = leads
            .Where(x => x.ConvertedOpportunityId.HasValue)
            .Select(x => x.ConvertedOpportunityId!.Value)
            .Distinct()
            .ToArray();

        var companies = await _ctx.Companies
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => companyIds.Contains(x.Id))
            .Select(x => new RelatedEntityDto("Company", x.Id, x.Name))
            .ToListAsync(ct);

        var opportunities = await _ctx.Opportunities
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => companyIds.Contains(x.CompanyId) ||
                (x.PrimaryContactId != null && contactIds.Contains(x.PrimaryContactId.Value)) ||
                convertedOpportunityIds.Contains(x.Id))
            .Select(x => new RelatedEntityDto("Opportunity", x.Id, x.Title))
            .ToListAsync(ct);

        var activities = await _ctx.Activities
            .AsNoTracking()
            .Where(x => (x.LeadId != null && leadIds.Contains(x.LeadId.Value)) ||
                (x.ContactId != null && contactIds.Contains(x.ContactId.Value)))
            .Select(x => new ActivityExportRow(
                x.Id,
                x.Subject,
                x.Body,
                x.LeadId,
                x.ContactId,
                x.CreatedAt,
                x.UpdatedAt))
            .ToListAsync(ct);

        var importantDates = await _ctx.ImportantDates
            .AsNoTracking()
            .Where(x => x.ContactId != null && contactIds.Contains(x.ContactId.Value))
            .ToListAsync(ct);

        var preferences = await _ctx.CommunicationPreferences
            .AsNoTracking()
            .Where(x => contactIds.Contains(x.ContactId))
            .ToListAsync(ct);

        var entities = new List<DataSubjectEntityDto>();
        entities.AddRange(leads.Select(x => MapLead(x, companies, opportunities)));
        entities.AddRange(contacts.Select(x => MapContact(x, companies, opportunities)));
        entities.AddRange(activities.Select(MapActivity));
        entities.AddRange(importantDates.Select(MapImportantDate));
        entities.AddRange(preferences.Select(MapCommunicationPreference));

        var summary = new DataSubjectExportSummary(
            leads.Count,
            contacts.Count,
            companies.Count,
            opportunities.Count,
            activities.Count,
            importantDates.Count,
            preferences.Count);

        return new DataSubjectExportResponse(normalizedEmail, entities.Count > 0, entities, summary);
    }

    public async Task<LgpdAnonymizeCounts> AnonymizeByEmailAsync(string normalizedEmail, LgpdAnonymizeScope scope, CancellationToken ct)
    {
        List<Lead> leads = scope.leads
            ? await FilterLeadsByEmail(_ctx.Leads.IgnoreQueryFilters(), normalizedEmail).ToListAsync(ct)
            : new List<Lead>();

        List<Contact> contacts = scope.contacts
            ? await _ctx.Contacts.IgnoreQueryFilters().Where(x => x.Email == normalizedEmail).ToListAsync(ct)
            : new List<Contact>();

        var leadIds = leads.Select(x => x.Id).ToArray();
        var contactIds = contacts.Select(x => x.Id).ToArray();

        List<Activity> activities = scope.activities
            ? await _ctx.Activities
                .Where(x => (x.LeadId != null && leadIds.Contains(x.LeadId.Value)) ||
                    (x.ContactId != null && contactIds.Contains(x.ContactId.Value)))
                .ToListAsync(ct)
            : new List<Activity>();

        foreach (var lead in leads)
            lead.AnonymizePersonalData();

        foreach (var contact in contacts)
            contact.AnonymizePersonalData();

        foreach (var activity in activities)
            activity.AnonymizeText();

        List<Domain.ImportantDates.ImportantDate> importantDates = scope.contacts
            ? await _ctx.ImportantDates
                .Where(x => x.ContactId != null && contactIds.Contains(x.ContactId.Value))
                .ToListAsync(ct)
            : new List<Domain.ImportantDates.ImportantDate>();

        foreach (var date in importantDates)
            date.Anonymize();

        List<Domain.Communication.CommunicationPreference> preferences = scope.contacts
            ? await _ctx.CommunicationPreferences
                .Where(x => contactIds.Contains(x.ContactId))
                .ToListAsync(ct)
            : new List<Domain.Communication.CommunicationPreference>();

        foreach (var preference in preferences)
            preference.AnonymizeEvidence();

        return new LgpdAnonymizeCounts(
            leads.Count,
            contacts.Count,
            activities.Count,
            importantDates.Count,
            preferences.Count);
    }

    public IReadOnlyCollection<LgpdRetentionPolicyDto> GetRetentionPolicies()
    {
        return
        [
            new LgpdRetentionPolicyDto(
                "Lead",
                "ClientIpClientUserAgent",
                ReadRetentionDays("LGPD_RETENTION_LEAD_CLIENT_METADATA_DAYS", "LEAD_SENSITIVE_RETENTION_DAYS", 90),
                "PurgeStructuredSensitiveFields",
                !IsFalse("LEAD_SENSITIVE_PURGE_ENABLED"),
                HasValue("LGPD_RETENTION_LEAD_CLIENT_METADATA_DAYS")
                    ? "LGPD_RETENTION_LEAD_CLIENT_METADATA_DAYS"
                    : "LEAD_SENSITIVE_RETENTION_DAYS"),
            new LgpdRetentionPolicyDto(
                "Contact",
                "PersonalContactData",
                ReadRetentionDays("LGPD_RETENTION_CONTACT_PERSONAL_DAYS", null, 0),
                "ManualAnonymization",
                HasValue("LGPD_RETENTION_CONTACT_PERSONAL_DAYS"),
                "LGPD_RETENTION_CONTACT_PERSONAL_DAYS"),

            new LgpdRetentionPolicyDto(
                "ImportantDate",
                "PersonalDate",
                ReadRetentionDays("LGPD_RETENTION_CONTACT_PERSONAL_DAYS", null, 0),
                "AnonymizedWithContact",
                HasValue("LGPD_RETENTION_CONTACT_PERSONAL_DAYS"),
                "LGPD_RETENTION_CONTACT_PERSONAL_DAYS"),

            new LgpdRetentionPolicyDto(
                "CommunicationPreference",
                "ConsentEvidence",
                0,
                "EvidenceAnonymizedWithContactStatePreserved",
                true,
                "policy"),
            new LgpdRetentionPolicyDto(
                "Activity",
                "FreeText",
                ReadRetentionDays("LGPD_RETENTION_ACTIVITY_TEXT_DAYS", null, 0),
                "ManualAnonymizationWhenScoped",
                HasValue("LGPD_RETENTION_ACTIVITY_TEXT_DAYS"),
                "LGPD_RETENTION_ACTIVITY_TEXT_DAYS")
        ];
    }

    private static DataSubjectEntityDto MapLead(
        Lead lead,
        IReadOnlyCollection<RelatedEntityDto> companies,
        IReadOnlyCollection<RelatedEntityDto> opportunities)
    {
        var related = new List<RelatedEntityDto>();

        if (lead.ConvertedCompanyId is not null)
            related.AddRange(companies.Where(x => x.id == lead.ConvertedCompanyId.Value));

        if (lead.ConvertedOpportunityId is not null)
            related.AddRange(opportunities.Where(x => x.id == lead.ConvertedOpportunityId.Value));

        return new DataSubjectEntityDto(
            "Lead",
            lead.Id,
            new Dictionary<string, string?>
            {
                ["name"] = lead.Name,
                ["email"] = lead.Email.Value,
                ["phone"] = lead.Phone,
                ["clientIp"] = lead.ClientIp,
                ["clientUserAgent"] = lead.ClientUserAgent
            },
            related,
            lead.CreatedAt,
            lead.UpdatedAt);
    }

    private static DataSubjectEntityDto MapContact(
        Contact contact,
        IReadOnlyCollection<RelatedEntityDto> companies,
        IReadOnlyCollection<RelatedEntityDto> opportunities)
    {
        var related = companies.Where(x => x.id == contact.CompanyId)
            .Concat(opportunities)
            .GroupBy(x => new { x.entityType, x.id })
            .Select(x => x.First())
            .ToArray();

        return new DataSubjectEntityDto(
            "Contact",
            contact.Id,
            new Dictionary<string, string?>
            {
                ["name"] = contact.Name,
                ["email"] = contact.Email,
                ["phone"] = contact.Phone,
                ["whatsApp"] = contact.WhatsApp
            },
            related,
            contact.CreatedAt,
            contact.UpdatedAt);
    }

    private static DataSubjectEntityDto MapImportantDate(Domain.ImportantDates.ImportantDate date)
    {
        var related = new List<RelatedEntityDto>();
        if (date.ContactId is not null)
            related.Add(new RelatedEntityDto("Contact", date.ContactId.Value, null));

        return new DataSubjectEntityDto(
            "ImportantDate",
            date.Id,
            new Dictionary<string, string?>
            {
                ["type"] = date.Type.ToString(),
                ["day"] = date.Day.ToString(CultureInfo.InvariantCulture),
                ["month"] = date.Month.ToString(CultureInfo.InvariantCulture),
                ["year"] = date.Year?.ToString(CultureInfo.InvariantCulture),
                ["label"] = date.Label,
                ["source"] = date.Source
            },
            related,
            date.CreatedAt,
            date.UpdatedAt);
    }

    private static DataSubjectEntityDto MapCommunicationPreference(
        Domain.Communication.CommunicationPreference preference) =>
        new(
            "CommunicationPreference",
            preference.Id,
            new Dictionary<string, string?>
            {
                ["channel"] = preference.Channel.ToString(),
                ["purpose"] = preference.Purpose?.ToString() ?? "TodoOCanal",
                ["state"] = preference.State.ToString(),
                ["legalBasis"] = preference.LegalBasis,
                ["evidence"] = preference.Evidence
            },
            [new RelatedEntityDto("Contact", preference.ContactId, null)],
            preference.RecordedAt,
            preference.ChangedAt);

    private static DataSubjectEntityDto MapActivity(ActivityExportRow activity)
    {
        var related = new List<RelatedEntityDto>();
        if (activity.LeadId is not null)
            related.Add(new RelatedEntityDto("Lead", activity.LeadId.Value, null));
        if (activity.ContactId is not null)
            related.Add(new RelatedEntityDto("Contact", activity.ContactId.Value, null));

        return new DataSubjectEntityDto(
            "Activity",
            activity.Id,
            new Dictionary<string, string?>
            {
                ["subject"] = activity.Subject,
                ["body"] = activity.Body
            },
            related,
            activity.CreatedAt,
            activity.UpdatedAt);
    }

    private sealed record ActivityExportRow(
        Guid Id,
        string Subject,
        string? Body,
        Guid? LeadId,
        Guid? ContactId,
        DateTime CreatedAt,
        DateTime? UpdatedAt);

    private int ReadRetentionDays(string primaryKey, string? fallbackKey, int fallback)
    {
        if (int.TryParse(_configuration[primaryKey], out var primary) && primary >= 0)
            return primary;

        if (!string.IsNullOrWhiteSpace(fallbackKey) &&
            int.TryParse(_configuration[fallbackKey], out var fallbackValue) &&
            fallbackValue >= 0)
        {
            return fallbackValue;
        }

        return fallback;
    }

    private bool HasValue(string key) => !string.IsNullOrWhiteSpace(_configuration[key]);

    private bool IsFalse(string key) => string.Equals(_configuration[key], "false", StringComparison.OrdinalIgnoreCase);

    private IQueryable<Lead> FilterLeadsByEmail(IQueryable<Lead> query, string normalizedEmail)
    {
        if (string.Equals(_ctx.Database.ProviderName, "Microsoft.EntityFrameworkCore.InMemory", StringComparison.Ordinal))
            return query.Where(x => x.Email.Value == normalizedEmail);

        var leadEmail = DomainEmail.Create(normalizedEmail);
        return query.Where(x => x.Email == leadEmail);
    }
}
