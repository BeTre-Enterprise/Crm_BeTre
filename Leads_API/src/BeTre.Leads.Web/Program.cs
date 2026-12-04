using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Auth.Contracts;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Common.Observability;
using BeTre.Leads.Application.Modules.Activities;
using BeTre.Leads.Application.Modules.Activities.Interfaces;
using BeTre.Leads.Application.Modules.CommercialRecords;
using BeTre.Leads.Application.Modules.CommercialRecords.Interfaces;
using BeTre.Leads.Application.Modules.Companies;
using BeTre.Leads.Application.Modules.Companies.Interfaces;
using BeTre.Leads.Application.Modules.Contacts;
using BeTre.Leads.Application.Modules.Contacts.Interfaces;
using BeTre.Leads.Application.Modules.Crm;
using BeTre.Leads.Application.Modules.Crm.Interfaces;
using BeTre.Leads.Application.Modules.WorkQueue;
using BeTre.Leads.Application.Modules.WorkQueue.Interfaces;
using BeTre.Leads.Application.Modules.Deduplication;
using BeTre.Leads.Application.Modules.Deduplication.Interfaces;
using BeTre.Leads.Application.Modules.Estimates;
using BeTre.Leads.Application.Modules.Estimates.Interfaces;
using BeTre.Leads.Application.Modules.Leads;
using BeTre.Leads.Application.Modules.Leads.Interfaces;
using BeTre.Leads.Application.Modules.Leads.Scoring;
using BeTre.Leads.Application.Modules.Lgpd;
using BeTre.Leads.Application.Modules.Lgpd.Interfaces;
using BeTre.Leads.Application.Modules.Notifications;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Modules.CommercialReasons;
using BeTre.Leads.Application.Modules.CommercialReasons.Dtos;
using BeTre.Leads.Application.Modules.CommercialReasons.Interfaces;
using BeTre.Leads.Domain.CommercialReasons;
using BeTre.Leads.Application.Modules.CommercialSources;
using BeTre.Leads.Application.Modules.CommercialSources.Interfaces;
using BeTre.Leads.Application.Modules.Opportunities;
using BeTre.Leads.Application.Modules.Opportunities.Interfaces;
using BeTre.Leads.Application.Modules.Opportunities.Stakeholders;
using BeTre.Leads.Application.Modules.Opportunities.Terms;
using BeTre.Leads.Application.Modules.PricingTemplates;
using BeTre.Leads.Application.Modules.PricingTemplates.Interfaces;
using BeTre.Leads.Application.Modules.Proposals;
using BeTre.Leads.Application.Modules.CommercialAgreements;
using BeTre.Leads.Application.Modules.CommercialAgreements.Interfaces;
using BeTre.Leads.Application.Modules.Proposals.Documents;
using BeTre.Leads.Application.Modules.Proposals.Interfaces;
using BeTre.Leads.Application.Modules.Proposals.Sharing;
using BeTre.Leads.Application.Modules.RateCard;
using BeTre.Leads.Application.Modules.RateCard.Interfaces;
using BeTre.Leads.Application.Modules.ServiceCatalog;
using BeTre.Leads.Application.Modules.ServiceCatalog.Interfaces;
using BeTre.Leads.Application.Modules.Timeline;
using BeTre.Leads.Application.Modules.Timeline.Interfaces;
using BeTre.Leads.Application.Modules.Users;
using BeTre.Leads.Application.Modules.Users.Interfaces;
using BeTre.Leads.Application.UseCases.CreateLead;
using BeTre.Leads.Application.Validation;
using BeTre.Leads.Infrastructure.Auth;
using BeTre.Leads.Infrastructure.Configuration;
using BeTre.Leads.Infrastructure.Documents;
using BeTre.Leads.Infrastructure.Persistence;
using BeTre.Leads.Web.Common;
using BeTre.Leads.Web.Security;
using BeTre.Leads.Web.Common.Branding;
using BeTre.Leads.Web.Configuration;
using BeTre.Leads.Web.Filters;
using BeTre.Leads.Web.Middleware;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using BeTre.Leads.Application.Modules.Analytics.Interfaces;
using BeTre.Leads.Infrastructure.Modules.Analytics;
using BeTre.Leads.Infrastructure.Modules.ImportantDates.Repositories;
using BeTre.Leads.Application.Modules.ImportantDates.Interfaces;
using BeTre.Leads.Application.Modules.ImportantDates;
using BeTre.Leads.Infrastructure.Modules.Communication.Repositories;
using BeTre.Leads.Application.Modules.Communication.Interfaces;
using BeTre.Leads.Application.Modules.Communication;
using BeTre.Leads.Application.Communication.Delivery;
using BeTre.Leads.Application.Modules.Timeline.Contracts;
using BeTre.Leads.Application.Modules.Communication.Automation;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "BeTre.Leads.Api")
    .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName)
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)

    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .CreateLogger();

builder.Host.UseSerilog();

builder.WebHost.ConfigureKestrel(k =>
{
    k.Limits.MaxRequestBodySize = 25 * 1024 * 1024;
});

ConfigureCors(builder);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownProxies.Clear();
    options.KnownNetworks.Clear();
    options.KnownProxies.Add(IPAddress.Loopback);
    options.KnownProxies.Add(IPAddress.IPv6Loopback);

    // Nginx no host → 127.0.0.1:porta → container (bridge Docker BeTre = 172.16.x).
    static Microsoft.AspNetCore.HttpOverrides.IPNetwork ParseCidr(string cidr)
    {
        var parts = cidr.Split('/', 2);
        return new Microsoft.AspNetCore.HttpOverrides.IPNetwork(
            IPAddress.Parse(parts[0]),
            int.Parse(parts[1]));
    }

    var knownNetworks = builder.Configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>();
    if (knownNetworks is { Length: > 0 })
    {
        foreach (var cidr in knownNetworks)
            options.KnownNetworks.Add(ParseCidr(cidr));
    }
    else
    {
        options.KnownNetworks.Add(ParseCidr("172.16.0.0/12"));
        options.KnownNetworks.Add(ParseCidr("172.17.0.0/16"));
    }
});

builder.Services.AddControllers(options =>
    {
        options.Filters.Add<InvalidModelStateResponseFilter>();
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    })
    .ConfigureApiBehaviorOptions(o =>
    {
        o.SuppressModelStateInvalidFilter = true;
        o.SuppressMapClientErrors = true;
    });

builder.Services.AddLeadsSwagger();

builder.Services.AddValidatorsFromAssemblyContaining<LeadCreateRequestValidator>(includeInternalTypes: true);

builder.Services.AddScoped<ICreateLeadHandler, CreateLeadHandler>();
builder.Services.AddScoped<BeTre.Leads.Application.UseCases.WhatsApp.IWhatsAppInboundHandler, BeTre.Leads.Application.UseCases.WhatsApp.WhatsAppInboundHandler>();
builder.Services.AddScoped<BeTre.Leads.Application.UseCases.WhatsApp.WhatsAppLeadLog>();
builder.Services.AddScoped<BeTre.Leads.Application.UseCases.WhatsApp.IWhatsAppReplyService, BeTre.Leads.Application.UseCases.WhatsApp.WhatsAppReplyService>();
builder.Services.AddSingleton<IApplicationMetrics, NoOpApplicationMetrics>();
builder.Services.AddScoped<IResourceOwnershipReader, ResourceOwnershipReader>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAdminLeadService, AdminLeadService>();
builder.Services.AddScoped<ILeadScoringService, LeadScoringService>();
builder.Services.AddScoped<ILgpdService, LgpdService>();
builder.Services.AddScoped<ICompanyService, CompanyService>();
builder.Services.AddScoped<BeTre.Leads.Application.Modules.Overview.Interfaces.ICompanyOverviewService,
    BeTre.Leads.Application.Modules.Overview.CompanyOverviewService>();
builder.Services.AddScoped<BeTre.Leads.Application.Modules.Overview.Interfaces.IContactOverviewService,
    BeTre.Leads.Application.Modules.Overview.ContactOverviewService>();
builder.Services.AddScoped<BeTre.Leads.Application.Modules.Overview.Interfaces.IOpportunityOverviewService,
    BeTre.Leads.Application.Modules.Overview.OpportunityOverviewService>();
builder.Services.AddScoped<ICommercialRecordService, CommercialRecordService>();
builder.Services.AddScoped<IContactService, ContactService>();
builder.Services.AddScoped<ICrmDashboardService, CrmDashboardService>();
builder.Services.AddScoped<ICommercialAnalyticsService, CommercialAnalyticsService>();
builder.Services.AddScoped<IImportantDateRepository, ImportantDateRepository>();
builder.Services.AddScoped<ICommunicationPreferenceRepository, CommunicationPreferenceRepository>();
builder.Services.AddScoped<ICommunicationPreferenceService>(sp => new CommunicationPreferenceService(
    sp.GetRequiredService<ICommunicationPreferenceRepository>(),
    sp.GetRequiredService<IUnitOfWork>(),
    sp.GetRequiredService<IAuditWriter>(),
    () => sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.User.UserId()));
builder.Services.AddScoped<ICommunicationTemplateRepository, CommunicationTemplateRepository>();
builder.Services.AddScoped<ICommunicationTemplateService>(sp => new CommunicationTemplateService(
    sp.GetRequiredService<ICommunicationTemplateRepository>(),
    sp.GetRequiredService<IUnitOfWork>(),
    sp.GetRequiredService<IAuditWriter>(),
    () => sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.User.UserId()));
builder.Services.AddScoped<IAutomationRepository, AutomationRepository>();
builder.Services.AddScoped<IRelationshipAutomationService>(sp => new RelationshipAutomationService(
    sp.GetRequiredService<IAutomationRepository>(),
    sp.GetRequiredService<ICommunicationTemplateRepository>(),
    sp.GetRequiredService<ICommunicationPreferenceRepository>(),
    sp.GetRequiredService<IEmailDeliveryChannel>(),
    sp.GetRequiredService<ITimelineWriter>(),
    sp.GetRequiredService<IUnitOfWork>(),
    sp.GetRequiredService<IAuditWriter>(),
    sp.GetRequiredService<ILogger<RelationshipAutomationService>>(),
    () => sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.User.UserId()));
builder.Services.AddScoped<IImportantDateService>(sp => new ImportantDateService(
    sp.GetRequiredService<IImportantDateRepository>(),
    sp.GetRequiredService<IUnitOfWork>(),
    () => sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.User.UserId()));
builder.Services.AddScoped<IWorkQueueService, WorkQueueService>();
builder.Services.AddScoped<IDeduplicationService, DeduplicationService>();
builder.Services.AddScoped<IOpportunityStageService, OpportunityStageService>();
builder.Services.AddScoped<IOpportunityCategoryService, OpportunityCategoryService>();
builder.Services.AddScoped<ICommercialSourceService, CommercialSourceService>();

builder.Services.AddScoped<ICommercialReasonService<OpportunityLossReason>>(sp =>
    new CommercialReasonService<OpportunityLossReason>(
        sp.GetRequiredService<ICommercialReasonRepository<OpportunityLossReason>>(),
        sp.GetRequiredService<IUnitOfWork>(),
        sp.GetRequiredService<IAuditWriter>(),
        sp.GetRequiredService<IValidator<CommercialReasonCreateRequest>>(),
        sp.GetRequiredService<IValidator<CommercialReasonUpdateRequest>>(),
        OpportunityLossReason.Create));

builder.Services.AddScoped<ICommercialReasonService<LeadDisqualificationReason>>(sp =>
    new CommercialReasonService<LeadDisqualificationReason>(
        sp.GetRequiredService<ICommercialReasonRepository<LeadDisqualificationReason>>(),
        sp.GetRequiredService<IUnitOfWork>(),
        sp.GetRequiredService<IAuditWriter>(),
        sp.GetRequiredService<IValidator<CommercialReasonCreateRequest>>(),
        sp.GetRequiredService<IValidator<CommercialReasonUpdateRequest>>(),
        LeadDisqualificationReason.Create));
builder.Services.AddScoped<IOpportunityService, OpportunityService>();
builder.Services.AddScoped<IOpportunityTermService, OpportunityTermService>();
builder.Services.AddScoped<IOpportunityStakeholderService, OpportunityStakeholderService>();
builder.Services.AddScoped<IActivityService, ActivityService>();
builder.Services.AddScoped<IServiceCatalogService, ServiceCatalogService>();
builder.Services.AddScoped<ILaborRoleService, LaborRoleService>();
builder.Services.AddScoped<IRateCardService, RateCardService>();
builder.Services.AddScoped<IEstimateCalculationService, EstimateCalculationService>();
builder.Services.AddScoped<IEstimateService, EstimateService>();
builder.Services.AddScoped<IProposalService, ProposalService>();
builder.Services.AddScoped<ITimelineService, TimelineService>();
builder.Services.AddScoped<IUserManagementService, UserManagementService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<INotificationDispatcher, NotificationDispatcher>();
builder.Services.AddScoped<IActivityReminderService, ActivityReminderService>();
builder.Services.AddScoped<IPricingTemplateService, PricingTemplateService>();
builder.Services.AddSingleton<IProposalBrandingAssets, ProposalBrandingAssets>();

builder.Services.AddSingleton<IPdfBrowserLocator, InstalledPdfBrowserLocator>();
builder.Services.AddSingleton<IProposalDocumentRenderer, ProposalDocumentRenderer>();
builder.Services.AddScoped<IProposalShareService, ProposalShareService>();
builder.Services.AddScoped<ICommercialAgreementFactory, CommercialAgreementFactory>();
builder.Services.AddScoped<ICommercialAgreementService, CommercialAgreementService>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, ct) =>
    {

        var http = context.HttpContext;

        http.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Security.RateLimit")
            .LogWarning(
                "Rate limit exceeded for {Method} {Path} from {RemoteIp}",
                http.Request.Method,
                http.Request.Path,
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown");

        if (http.Response.HasStarted)
            return;

        http.Response.ContentType = "application/json";

        var apiError = new ApiError(
            status: StatusCodes.Status429TooManyRequests,
            message: "Too many requests",
            code: "rate_limit_exceeded",
            requestId: http.GetRequestId(),
            traceId: http.TraceIdentifier);

        await http.Response.WriteAsJsonAsync(apiError, new JsonSerializerOptions(JsonSerializerDefaults.Web), ct);
    };

    options.AddPolicy("leads-post", httpContext =>
    {
        var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: remoteIp,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.AddPolicy("auth-login", httpContext => FixedWindowByIp(httpContext, 5, TimeSpan.FromMinutes(5)));
    options.AddPolicy("auth-sensitive", httpContext => FixedWindowByIp(httpContext, 5, TimeSpan.FromMinutes(15)));
    options.AddPolicy("auth-refresh", httpContext => FixedWindowByIp(httpContext, 20, TimeSpan.FromMinutes(1)));

    options.AddPolicy("public-proposal", httpContext => FixedWindowByIp(httpContext, 30, TimeSpan.FromMinutes(1)));
    options.AddPolicy("whatsapp-webhook", httpContext => FixedWindowByIp(httpContext, 600, TimeSpan.FromMinutes(1)));
});

builder.Services.AddHealthChecks()
    .AddCheck("live", () => HealthCheckResult.Healthy())
    .AddDbContextCheck<LeadsDbContext>("db");

builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
ConfigureAuthentication(builder);

var app = builder.Build();

await AuthSeeder.SeedAsync(app.Services, app.Configuration);

app.UseForwardedHeaders();

app.UseMiddleware<RequestContextMiddleware>();

app.UseSerilogRequestLogging(options =>
{

    options.MessageTemplate =
        "HTTP {RequestMethod} {RequestPathWithQuery} responded {StatusCode} in {Elapsed:0.0000} ms";

    options.GetLevel = static (httpContext, _, exception) => exception is not null
        ? LogEventLevel.Error
        : httpContext.Response.StatusCode >= 500
            ? LogEventLevel.Error
            : httpContext.Response.StatusCode >= 400
                ? LogEventLevel.Warning
                : LogEventLevel.Information;

    options.EnrichDiagnosticContext = static (diagnostic, httpContext) =>
    {
        diagnostic.Set("RequestPathWithQuery", RequestLogSanitizer.SanitizePath(
            httpContext.Request.Path,
            httpContext.Request.QueryString));

        diagnostic.Set("Endpoint", httpContext.GetEndpoint()?.DisplayName ?? "unmatched");
        diagnostic.Set("XRequestId", httpContext.GetRequestId() ?? "unknown");

        var actorId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(actorId))
            diagnostic.Set("ActorId", actorId);
    };
});

app.UseMiddleware<RequestMetricsMiddleware>();

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("Referrer-Policy", "no-referrer");
    context.Response.Headers.Append("Permissions-Policy", "camera=(), microphone=(), geolocation=(), payment=(), usb=()");

    if (!IsDocumentationPath(context.Request.Path))
    {
        context.Response.Headers.Append(
            "Content-Security-Policy",
            "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'; sandbox");

        context.Response.Headers.Append("Cross-Origin-Resource-Policy", "same-site");
    }

    await next();
});

static bool IsDocumentationPath(PathString path) =>
    path.StartsWithSegments("/swagger") || path.StartsWithSegments("/docs");

app.UseStatusCodePages(async statusContext =>
{
    var http = statusContext.HttpContext;
    var resp = http.Response;

    if (resp.HasStarted)
        return;

    if (resp.ContentLength.HasValue && resp.ContentLength.Value > 0)
        return;

    if (!string.IsNullOrWhiteSpace(resp.ContentType))
        return;

    var status = resp.StatusCode;

    if (status is StatusCodes.Status204NoContent or StatusCodes.Status304NotModified)
        return;

    var (message, code) = status switch
    {
        StatusCodes.Status400BadRequest => ("Bad request", "bad_request"),
        StatusCodes.Status401Unauthorized => ("Unauthorized", "unauthorized"),
        StatusCodes.Status403Forbidden => ("Forbidden", "forbidden"),
        StatusCodes.Status404NotFound => ("Not found", "not_found"),
        StatusCodes.Status405MethodNotAllowed => ("Method not allowed", "method_not_allowed"),
        StatusCodes.Status415UnsupportedMediaType => ("Unsupported media type", "unsupported_media_type"),
        StatusCodes.Status429TooManyRequests => ("Too many requests", "rate_limit_exceeded"),
        _ when status >= 500 => ("An unexpected error occurred.", "internal_error"),
        _ => ("Request failed", "http_error")
    };

    resp.ContentType = "application/json";

    var apiError = new ApiError(
        status: status,
        message: message,
        code: code,
        requestId: http.GetRequestId(),
        traceId: http.TraceIdentifier);

    await resp.WriteAsJsonAsync(apiError, new JsonSerializerOptions(JsonSerializerDefaults.Web));
});

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseHttpsRedirection();

app.UseCors("default");
app.UseRateLimiter();

ConfigureSwagger(app);

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = r => r.Name == "live",
    ResponseWriter = WriteHealthResponse
}).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = r => r.Name == "db",
    ResponseWriter = WriteHealthResponse
}).AllowAnonymous();
app.MapControllers();

app.Run();

static Task WriteHealthResponse(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json; charset=utf-8";

    var payload = new
    {
        status = report.Status.ToString(),
        totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 1),
        checks = report.Entries.Select(entry => new
        {
            name = entry.Key,
            status = entry.Value.Status.ToString(),
            durationMs = Math.Round(entry.Value.Duration.TotalMilliseconds, 1)
        })
    };

    return context.Response.WriteAsJsonAsync(payload);
}

static RateLimitPartition<string> FixedWindowByIp(
    HttpContext httpContext,
    int permitLimit,
    TimeSpan window)
{
    var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    return RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: remoteIp,
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = window,
            QueueLimit = 0,
            AutoReplenishment = true
        });
}

static void ConfigureCors(WebApplicationBuilder builder)
{

    var corsOriginsCsv = builder.Configuration["CORS_ALLOWED_ORIGINS"] ?? "";
    var corsOrigins = corsOriginsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    builder.Services.AddCors(opt =>
    {
        opt.AddPolicy("default", policy =>
        {
            if (corsOrigins.Length > 0)
            {
                policy.WithOrigins(corsOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials()
                    .WithExposedHeaders(RequestContextMiddleware.HeaderName);
            }
            else if (builder.Environment.IsDevelopment())
            {
                policy.WithOrigins("https://localhost:7116", "http://localhost:5230", "http://localhost:4200")
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials()
                    .WithExposedHeaders(RequestContextMiddleware.HeaderName);
            }
            else
            {
                policy.SetIsOriginAllowed(_ => false);
            }
        });
    });
}

static void ConfigureAuthentication(WebApplicationBuilder builder)
{
    var secret = builder.Configuration["JWT_SECRET"];
    if (string.IsNullOrWhiteSpace(secret))
        throw new InvalidOperationException("JWT_SECRET não configurado.");

    if (secret.Length < 32)
        throw new InvalidOperationException("JWT_SECRET deve ter pelo menos 32 caracteres.");

    var issuer = builder.Configuration["JWT_ISSUER"];
    var audience = builder.Configuration["JWT_AUDIENCE"];
    if (string.IsNullOrWhiteSpace(issuer))
        throw new InvalidOperationException("JWT_ISSUER não configurado.");
    if (string.IsNullOrWhiteSpace(audience))
        throw new InvalidOperationException("JWT_AUDIENCE não configurado.");

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
            options.SaveToken = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(1),
                RoleClaimType = ClaimTypes.Role,
                NameClaimType = ClaimTypes.Name
            };
        });

    builder.Services.AddSingleton<IAuthorizationHandler, CapabilityAuthorizationHandler>();

    builder.Services.AddAuthorization(options =>
    {
        options.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();

        foreach (var capability in Capabilities.All)
        {
            options.AddPolicy(capability, policy =>
                policy.RequireAuthenticatedUser()
                    .AddRequirements(new CapabilityRequirement(capability)));
        }
    });
}

static void ConfigureSwagger(WebApplication app)
{
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
        app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription().AllowAnonymous();
        return;
    }

    // Fora de Development o Swagger não é publicado.
    app.MapGet("/", () => Results.Json(new
    {
        name = "Crm_BeTre API",
        status = "ok",
        health = "/health/ready"
    })).ExcludeFromDescription().AllowAnonymous();
}

public partial class Program { }
