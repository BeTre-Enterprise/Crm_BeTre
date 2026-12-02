using System.Net.Http.Headers;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Auth.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Communication;
using BeTre.Leads.Application.Communication.Delivery;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Application.Modules.Activities.Interfaces;
using BeTre.Leads.Application.Modules.CommercialReasons.Interfaces;
using BeTre.Leads.Domain.CommercialReasons;
using BeTre.Leads.Infrastructure.Modules.CommercialReasons.Repositories;
using BeTre.Leads.Application.Modules.CommercialSources.Interfaces;
using BeTre.Leads.Application.Modules.Companies.Interfaces;
using BeTre.Leads.Application.Modules.CommercialRecords.Interfaces;
using BeTre.Leads.Application.Modules.Contacts.Interfaces;
using BeTre.Leads.Application.Modules.Crm.Interfaces;
using BeTre.Leads.Application.Modules.WorkQueue.Interfaces;
using BeTre.Leads.Application.Modules.Deduplication.Interfaces;
using BeTre.Leads.Application.Modules.Estimates.Interfaces;
using BeTre.Leads.Application.Modules.GlobalSearch.Interfaces;
using BeTre.Leads.Application.Modules.Leads.Interfaces;
using BeTre.Leads.Application.Modules.Lgpd.Interfaces;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Application.Modules.Opportunities.Interfaces;
using BeTre.Leads.Application.Modules.Opportunities.Stakeholders;
using BeTre.Leads.Application.Modules.Opportunities.Terms;
using BeTre.Leads.Application.Modules.PricingTemplates.Interfaces;
using BeTre.Leads.Application.Modules.CommercialAgreements.Interfaces;
using BeTre.Leads.Application.Modules.Proposals.Interfaces;
using BeTre.Leads.Application.Modules.Proposals.Sharing;
using BeTre.Leads.Application.Modules.RateCard.Interfaces;
using BeTre.Leads.Application.Modules.ServiceCatalog.Interfaces;
using BeTre.Leads.Application.Modules.Timeline.Interfaces;
using BeTre.Leads.Application.Modules.Users.Interfaces;
using BeTre.Leads.Infrastructure.Audit;
using BeTre.Leads.Infrastructure.Auth;
using BeTre.Leads.Infrastructure.Captcha;
using BeTre.Leads.Infrastructure.Email;
using BeTre.Leads.Infrastructure.Modules.Activities.Repositories;
using BeTre.Leads.Infrastructure.Modules.CommercialSources.Repositories;
using BeTre.Leads.Infrastructure.Modules.Companies.Repositories;
using BeTre.Leads.Infrastructure.Modules.CommercialRecords;
using BeTre.Leads.Infrastructure.Modules.CommercialRecords.Repositories;
using BeTre.Leads.Infrastructure.Modules.Contacts.Repositories;
using BeTre.Leads.Infrastructure.Modules.Crm.Repositories;
using BeTre.Leads.Infrastructure.Modules.WorkQueue.Repositories;
using BeTre.Leads.Infrastructure.Modules.Deduplication.Repositories;
using BeTre.Leads.Infrastructure.Modules.Estimates.Repositories;
using BeTre.Leads.Infrastructure.Modules.GlobalSearch;
using BeTre.Leads.Infrastructure.Modules.Leads;
using BeTre.Leads.Infrastructure.Modules.Leads.Repositories;
using BeTre.Leads.Infrastructure.Modules.Lgpd.Repositories;
using BeTre.Leads.Infrastructure.Modules.Notifications;
using BeTre.Leads.Infrastructure.Modules.Notifications.Repositories;
using BeTre.Leads.Infrastructure.Modules.Opportunities.Repositories;
using BeTre.Leads.Infrastructure.Modules.PricingTemplates.Repositories;
using BeTre.Leads.Infrastructure.Modules.CommercialAgreements.Repositories;
using BeTre.Leads.Infrastructure.Modules.Proposals.Repositories;
using BeTre.Leads.Infrastructure.Modules.RateCard.Repositories;
using BeTre.Leads.Infrastructure.Modules.ServiceCatalog.Repositories;
using BeTre.Leads.Infrastructure.Modules.Timeline.Repositories;
using BeTre.Leads.Infrastructure.Modules.Users.Repositories;
using BeTre.Leads.Application.UseCases.WhatsApp;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BeTre.Leads.Infrastructure.Configuration;

public static class DependencyInjection
{

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration cfg, IHostEnvironment? env)
    {
        AddDatabase(services, cfg);
        AddRepositories(services);
        AddAuth(services, cfg);
        AddAudit(services);
        AddLeadRetention(services);
        AddCaptcha(services, cfg, env);
        AddEmail(services, cfg);
        AddWhatsApp(services, cfg);
        services.AddSingleton<IFrontendUrlProvider, FrontendUrlProvider>();
        return services;
    }

    private static void AddDatabase(IServiceCollection services, IConfiguration cfg)
    {
        var conn = cfg.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(conn))
            throw new InvalidOperationException("ConnectionStrings:Default not configured.");

        services.AddDbContext<LeadsDbContext>(options =>
        {
            options.UseNpgsql(conn);
        });
    }

    private static void AddRepositories(IServiceCollection services)
    {
        services.AddScoped<ILeadRepository, LeadRepository>();
        services.AddScoped<ILgpdRepository, LgpdRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<BeTre.Leads.Application.Modules.Overview.Interfaces.ICompanyOverviewRepository,
            BeTre.Leads.Infrastructure.Modules.Overview.Repositories.CompanyOverviewRepository>();
        services.AddScoped<BeTre.Leads.Application.Modules.Overview.Interfaces.IContactOverviewRepository,
            BeTre.Leads.Infrastructure.Modules.Overview.Repositories.ContactOverviewRepository>();
        services.AddScoped<BeTre.Leads.Application.Modules.Overview.Interfaces.IOpportunityOverviewRepository,
            BeTre.Leads.Infrastructure.Modules.Overview.Repositories.OpportunityOverviewRepository>();
        services.AddScoped<ICommercialRecordRepository, CommercialRecordRepository>();
        services.AddScoped<IAttachmentFileStorage, AttachmentFileStorage>();
        services.AddScoped<IContactRepository, ContactRepository>();
        services.AddScoped<ICrmDashboardRepository, CrmDashboardRepository>();
        services.AddScoped<IWorkQueueRepository, WorkQueueRepository>();
        services.AddScoped<IDeduplicationRepository, DeduplicationRepository>();
        services.AddScoped<IOpportunityStageRepository, OpportunityStageRepository>();
        services.AddScoped<IOpportunityCategoryRepository, OpportunityCategoryRepository>();
        services.AddScoped<ICommercialSourceRepository, CommercialSourceRepository>();
        services.AddScoped<ICommercialReasonRepository<OpportunityLossReason>, CommercialReasonRepository<OpportunityLossReason>>();
        services.AddScoped<ICommercialReasonRepository<LeadDisqualificationReason>, CommercialReasonRepository<LeadDisqualificationReason>>();
        services.AddScoped<IOpportunityRepository, OpportunityRepository>();
        services.AddScoped<IOpportunityTermRepository, OpportunityTermRepository>();
        services.AddScoped<IOpportunityStakeholderRepository, OpportunityStakeholderRepository>();
        services.AddScoped<IActivityRepository, ActivityRepository>();
        services.AddScoped<IServiceCatalogRepository, ServiceCatalogRepository>();
        services.AddScoped<ILaborRoleRepository, LaborRoleRepository>();
        services.AddScoped<IRateCardRepository, RateCardRepository>();
        services.AddScoped<IEstimateRepository, EstimateRepository>();
        services.AddScoped<IGlobalSearchService, GlobalSearchService>();
        services.AddScoped<IProposalRepository, ProposalRepository>();
        services.AddScoped<ICommercialAgreementRepository, CommercialAgreementRepository>();
        services.AddScoped<IProposalShareRepository, ProposalShareRepository>();
        services.AddScoped<ITimelineRepository, TimelineRepository>();
        services.AddScoped<IUserManagementRepository, UserManagementRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationPipelineReader, NotificationPipelineReader>();
        services.AddScoped<IPricingTemplateRepository, PricingTemplateRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
    }

    private static void AddAuth(IServiceCollection services, IConfiguration cfg)
    {
        var secret = cfg["JWT_SECRET"];
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("JWT_SECRET não configurado.");

        if (secret.Length < 32)
            throw new InvalidOperationException("JWT_SECRET deve ter pelo menos 32 caracteres.");

        var issuer = cfg["JWT_ISSUER"];
        var audience = cfg["JWT_AUDIENCE"];
        if (string.IsNullOrWhiteSpace(issuer))
            throw new InvalidOperationException("JWT_ISSUER não configurado.");
        if (string.IsNullOrWhiteSpace(audience))
            throw new InvalidOperationException("JWT_AUDIENCE não configurado.");

        var expiresMinutes = int.TryParse(cfg["JWT_EXPIRES_MINUTES"], out var parsed) && parsed > 0
            ? parsed
            : 15;
        var refreshExpiresDays = int.TryParse(cfg["JWT_REFRESH_EXPIRES_DAYS"], out var refreshParsed) && refreshParsed > 0
            ? refreshParsed
            : 7;

        services.Configure<JwtSettings>(settings =>
        {
            settings.Secret = secret;
            settings.Issuer = issuer;
            settings.Audience = audience;
            settings.ExpiresMinutes = expiresMinutes;
            settings.RefreshExpiresDays = refreshExpiresDays;
        });

        services.AddScoped<IAuthUserRepository, AuthUserRepository>();
        services.AddScoped<IPasswordHashService, PasswordHashService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IPasswordResetTokenService, PasswordResetTokenService>();
        services.AddScoped<ILoginLockoutService, LoginLockoutService>();
        services.AddSingleton(TimeProvider.System);
    }

    private static void AddAudit(IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddScoped<BeTre.Leads.Application.Modules.Timeline.Contracts.ITimelineWriter,
            BeTre.Leads.Infrastructure.Modules.Timeline.TimelineWriter>();
        services.AddScoped<IAuditLogReader, AuditLogReader>();
    }

    private static void AddLeadRetention(IServiceCollection services)
    {
        services.AddScoped<LeadSensitiveDataPurger>();
        services.AddHostedService<LeadSensitiveDataPurgeHostedService>();
        services.AddHostedService<ActivityReminderHostedService>();

        services.AddHostedService<Modules.Communication.RelationshipAutomationHostedService>();
    }

    private static void AddCaptcha(IServiceCollection services, IConfiguration cfg, IHostEnvironment? env)
    {
        var captchaBypass = string.Equals(cfg["CAPTCHA_BYPASS"], "true", StringComparison.OrdinalIgnoreCase);

        var allowBypass = captchaBypass && (env?.IsDevelopment() ?? false);

        if (allowBypass)
        {
            services.AddSingleton<ICaptchaValidator, DevBypassCaptchaValidator>();
            return;
        }

        var secret = cfg["CAPTCHA_SECRET"];
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("CAPTCHA_SECRET não configurado (obrigatório quando CAPTCHA_BYPASS=false).");

        services.AddHttpClient<ICaptchaValidator, TurnstileCaptchaValidator>(client =>
        {
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            client.Timeout = TimeSpan.FromSeconds(10);
        });
    }

    private static void AddWhatsApp(IServiceCollection services, IConfiguration cfg)
    {
        services.AddScoped<IWhatsAppConversationRepository, Modules.WhatsApp.WhatsAppConversationRepository>();

        var enabled = string.Equals(cfg["WHATSAPP_ENABLED"], "true", StringComparison.OrdinalIgnoreCase);
        if (!enabled)
        {
            services.AddSingleton(WhatsAppBotSettings.Disabled);
            services.AddSingleton<IWhatsAppChannel, Modules.WhatsApp.DisabledWhatsAppChannel>();
            return;
        }

        string Required(string key)
        {
            var value = cfg[key];
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException($"{key} nao configurado (obrigatorio quando WHATSAPP_ENABLED=true).");
            return value.Trim();
        }

        var phoneNumberId = Required("WHATSAPP_PHONE_NUMBER_ID");
        var privacyUrl = Required("WHATSAPP_PRIVACY_NOTICE_URL");
        if (!Uri.TryCreate(privacyUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("WHATSAPP_PRIVACY_NOTICE_URL deve ser uma URL https absoluta.");

        services.AddSingleton(new WhatsAppBotSettings(
            Enabled: true,
            PhoneNumberId: phoneNumberId,
            VerifyToken: Required("WHATSAPP_VERIFY_TOKEN"),
            AppSecret: Required("WHATSAPP_APP_SECRET"),
            PrivacyNoticeUrl: privacyUrl,
            ConsentVersion: Required("WHATSAPP_CONSENT_VERSION")));

        services.AddSingleton(new Modules.WhatsApp.WhatsAppGraphSettings(
            phoneNumberId,
            Required("WHATSAPP_ACCESS_TOKEN"),
            string.IsNullOrWhiteSpace(cfg["WHATSAPP_GRAPH_API_VERSION"]) ? "v21.0" : cfg["WHATSAPP_GRAPH_API_VERSION"]!.Trim()));

        services.AddHttpClient<IWhatsAppChannel, Modules.WhatsApp.GraphApiWhatsAppChannel>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });
    }

    private static void AddEmail(IServiceCollection services, IConfiguration cfg)
    {

        services.AddSingleton(new InternalRecipients(
            leadNotifications: SplitList(cfg["SMTP_TO_LIST"]),
            accessRequests: SplitList(
                cfg["ACCESS_REQUEST_TO_LIST"] ?? cfg["SMTP_TO_LIST"] ?? "comercial@betre.com.br")));

        services.AddScoped<IEmailDeliveryChannel, SmtpEmailDeliveryChannel>();
        services.AddScoped<IEmailSender, EmailComposer>();
    }

    private static string[] SplitList(string? configured)
        => (configured ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
