using BeTre.Leads.Domain.Auth;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Audit;
using BeTre.Leads.Domain.CommercialRecords;
using BeTre.Leads.Domain.CommercialReasons;
using BeTre.Leads.Domain.CommercialSources;
using BeTre.Leads.Domain.Companies;
using BeTre.Leads.Domain.Contacts;
using BeTre.Leads.Domain.Estimates;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.Notifications;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.Pricing;
using BeTre.Leads.Domain.RateCard;
using BeTre.Leads.Domain.ServiceCatalog;
using BeTre.Leads.Domain.WhatsApp;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Persistence;

public sealed class LeadsDbContext : DbContext
{
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<WhatsAppConversation> WhatsAppConversations => Set<WhatsAppConversation>();
    public DbSet<WhatsAppProcessedMessage> WhatsAppProcessedMessages => Set<WhatsAppProcessedMessage>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<LoginLockout> LoginLockouts => Set<LoginLockout>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<OpportunityStage> OpportunityStages => Set<OpportunityStage>();
    public DbSet<OpportunityCategory> OpportunityCategories => Set<OpportunityCategory>();
    public DbSet<CommercialSource> CommercialSources => Set<CommercialSource>();
    public DbSet<OpportunityLossReason> OpportunityLossReasons => Set<OpportunityLossReason>();
    public DbSet<LeadDisqualificationReason> LeadDisqualificationReasons => Set<LeadDisqualificationReason>();
    public DbSet<Opportunity> Opportunities => Set<Opportunity>();
    public DbSet<OpportunityStageHistory> OpportunityStageHistory => Set<OpportunityStageHistory>();
    public DbSet<BeTre.Leads.Domain.Opportunities.Terms.OpportunityTerm> OpportunityTerms => Set<BeTre.Leads.Domain.Opportunities.Terms.OpportunityTerm>();
    public DbSet<BeTre.Leads.Domain.Opportunities.Stakeholders.OpportunityStakeholder> OpportunityStakeholders => Set<BeTre.Leads.Domain.Opportunities.Stakeholders.OpportunityStakeholder>();
    public DbSet<OpportunityTimelineEvent> OpportunityTimelineEvents => Set<OpportunityTimelineEvent>();

    public DbSet<BeTre.Leads.Domain.Timeline.TimelineEvent> TimelineEvents => Set<BeTre.Leads.Domain.Timeline.TimelineEvent>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<BeTre.Leads.Domain.ImportantDates.ImportantDate> ImportantDates =>
        Set<BeTre.Leads.Domain.ImportantDates.ImportantDate>();
    public DbSet<BeTre.Leads.Domain.Communication.CommunicationPreference> CommunicationPreferences =>
        Set<BeTre.Leads.Domain.Communication.CommunicationPreference>();
    public DbSet<BeTre.Leads.Domain.Communication.CommunicationPreferenceChange> CommunicationPreferenceChanges =>
        Set<BeTre.Leads.Domain.Communication.CommunicationPreferenceChange>();
    public DbSet<BeTre.Leads.Domain.Communication.Templates.CommunicationTemplate> CommunicationTemplates =>
        Set<BeTre.Leads.Domain.Communication.Templates.CommunicationTemplate>();
    public DbSet<BeTre.Leads.Domain.Communication.Templates.CommunicationTemplateRevision> CommunicationTemplateRevisions =>
        Set<BeTre.Leads.Domain.Communication.Templates.CommunicationTemplateRevision>();
    public DbSet<BeTre.Leads.Domain.Communication.Automation.AutomationRule> AutomationRules =>
        Set<BeTre.Leads.Domain.Communication.Automation.AutomationRule>();
    public DbSet<BeTre.Leads.Domain.Communication.Automation.CommunicationDelivery> CommunicationDeliveries =>
        Set<BeTre.Leads.Domain.Communication.Automation.CommunicationDelivery>();
    public DbSet<ServiceCatalogItem> ServiceCatalogItems => Set<ServiceCatalogItem>();
    public DbSet<LaborRole> LaborRoles => Set<LaborRole>();
    public DbSet<RateCardRate> RateCardRates => Set<RateCardRate>();
    public DbSet<Estimate> Estimates => Set<Estimate>();
    public DbSet<EstimateLine> EstimateLines => Set<EstimateLine>();
    public DbSet<EstimateAssumption> EstimateAssumptions => Set<EstimateAssumption>();
    public DbSet<EstimateOutOfScope> EstimateOutOfScope => Set<EstimateOutOfScope>();
    public DbSet<Proposal> Proposals => Set<Proposal>();

    public DbSet<ProposalVersion> ProposalVersions => Set<ProposalVersion>();
    public DbSet<ProposalItem> ProposalItems => Set<ProposalItem>();
    public DbSet<ProposalSection> ProposalSections => Set<ProposalSection>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    public DbSet<PricingTemplate> PricingTemplates => Set<PricingTemplate>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<AttachmentMetadata> AttachmentMetadata => Set<AttachmentMetadata>();

    public DbSet<Domain.Proposals.Sharing.ProposalShareLink> ProposalShareLinks =>
        Set<Domain.Proposals.Sharing.ProposalShareLink>();

    public DbSet<Domain.CommercialAgreements.CommercialAgreement> CommercialAgreements =>
        Set<Domain.CommercialAgreements.CommercialAgreement>();

    public LeadsDbContext(DbContextOptions<LeadsDbContext> options) : base(options) { }

    public override int SaveChanges()
    {
        StampRowVersions();
        return base.SaveChanges();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampRowVersions();

        var touched = ChangeTracker.Entries<Domain.Proposals.Proposal>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified)
            .Select(entry => entry.Entity)
            .ToList();

        var saved = await base.SaveChangesAsync(cancellationToken);

        if (touched.Count == 0)
            return saved;

        foreach (var proposal in touched)
        {
            var identityId = await ResolveIdentityAsync(proposal, cancellationToken);
            var existing = await ProposalVersions
                .FirstOrDefaultAsync(x => x.Id == proposal.Id, cancellationToken);

            if (existing is null)
                await ProposalVersions.AddAsync(
                    Domain.Proposals.ProposalVersion.ProjectFrom(proposal, identityId),
                    cancellationToken);
            else
                existing.RefreshFrom(proposal);
        }

        await base.SaveChangesAsync(cancellationToken);
        return saved;
    }

    private void StampRowVersions()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
                continue;

            if (entry.Metadata.FindProperty("RowVersion") is not { ClrType: var type } || type != typeof(byte[]))
                continue;

            entry.Property("RowVersion").CurrentValue = Guid.NewGuid().ToByteArray();
        }
    }

    private async Task<Guid> ResolveIdentityAsync(
        Domain.Proposals.Proposal proposal,
        CancellationToken ct)
    {
        if (proposal.Version <= 1)
            return proposal.Id;

        var firstVersionId = await Proposals
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.OpportunityId == proposal.OpportunityId)
            .OrderBy(x => x.Version)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(ct);

        return firstVersionId ?? proposal.Id;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new Configurations.LeadConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.UserConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.RoleConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.UserRoleConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.LoginLockoutConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.RefreshTokenConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.AuditLogConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.CompanyConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.ContactConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.OpportunityStageConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.OpportunityCategoryConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.CommercialSourceConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.OpportunityLossReasonConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.LeadDisqualificationReasonConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.OpportunityConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.OpportunityStageHistoryConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.ImportantDateConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.CommunicationPreferenceConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.CommunicationTemplateConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.CommunicationTemplateRevisionConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.AutomationRuleConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.CommunicationDeliveryConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.WhatsAppConversationConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.WhatsAppProcessedMessageConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.CommunicationPreferenceChangeConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.OpportunityTermConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.OpportunityStakeholderConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.OpportunityTimelineEventConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.TimelineEventConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.ActivityConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.ServiceCatalogItemConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.LaborRoleConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.RateCardRateConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.EstimateConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.EstimateLineConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.EstimateAssumptionConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.EstimateOutOfScopeConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.ProposalConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.ProposalVersionConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.CommercialAgreementConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.CommercialAgreementItemConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.CommercialAgreementPartyConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.ProposalShareLinkConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.ProposalItemConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.ProposalSectionConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.NotificationConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.NotificationPreferenceConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.PricingTemplateConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.NoteConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.AttachmentMetadataConfiguration());
    }
}
