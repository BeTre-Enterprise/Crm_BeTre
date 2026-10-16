using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Auth.Contracts;
using BeTre.Leads.Application.Communication.Delivery;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Application.DTOs;
using BeTre.Leads.Application.Modules.Leads.Interfaces;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Audit;
using BeTre.Leads.Domain.Auth;
using BeTre.Leads.Domain.Companies;
using BeTre.Leads.Domain.Contacts;
using BeTre.Leads.Domain.Estimates;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Infrastructure.Modules.Leads;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Xunit;
using BeTre.Leads.Domain.CommercialReasons;

public partial class IntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static string TestConnectionString =>
        Environment.GetEnvironmentVariable("BETRE_TEST_CONNECTION")
        ?? "Host=127.0.0.1;Port=5432;Database=crm_betre_tests;Username=crm_betre;Password=crm_betre";

    private readonly WebApplicationFactory<Program> _baseFactory;

    public IntegrationTests(WebApplicationFactory<Program> baseFactory)
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", TestConnectionString);
        Environment.SetEnvironmentVariable("CAPTCHA_BYPASS", "true");
        Environment.SetEnvironmentVariable("JWT_SECRET", "test-jwt-secret-with-at-least-32-characters");
        Environment.SetEnvironmentVariable("JWT_ISSUER", "betre-leads-tests");
        Environment.SetEnvironmentVariable("JWT_AUDIENCE", "betre-leads-tests");
        Environment.SetEnvironmentVariable("JWT_EXPIRES_MINUTES", "60");
        Environment.SetEnvironmentVariable("SEED_ADMIN_EMAIL", "admin@example.com");
        Environment.SetEnvironmentVariable("SEED_ADMIN_PASSWORD", "Admin123!test");
        Environment.SetEnvironmentVariable("SEED_ADMIN_NAME", "Admin Test");
        Environment.SetEnvironmentVariable("ACTIVITY_REMINDERS_ENABLED", "false");

        _baseFactory = baseFactory;
    }

    private WebApplicationFactory<Program> CreateFactory(
    Action<IServiceCollection>? configureServices = null)
    {
        return _baseFactory.WithWebHostBuilder(builder =>
        {

            builder.UseSetting("hostBuilder:reloadConfigOnChange", "false");

            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = TestConnectionString,
                    ["CAPTCHA_BYPASS"] = "true",
                    ["JWT_SECRET"] = "test-jwt-secret-with-at-least-32-characters",
                    ["JWT_ISSUER"] = "betre-leads-tests",
                    ["JWT_AUDIENCE"] = "betre-leads-tests",
                    ["JWT_EXPIRES_MINUTES"] = "60",
                    ["SEED_ADMIN_EMAIL"] = "admin@example.com",
                    ["SEED_ADMIN_PASSWORD"] = "Admin123!test",
                    ["SEED_ADMIN_NAME"] = "Admin Test",
                    ["ACTIVITY_REMINDERS_ENABLED"] = "false"
                });
            });

            builder.ConfigureTestServices(services =>
            {

                services.RemoveAll<LeadsDbContext>();
                services.RemoveAll<DbContextOptions>();
                services.RemoveAll<DbContextOptions<LeadsDbContext>>();
                services.RemoveAll<IDbContextFactory<LeadsDbContext>>();

                var dbName = $"leads-tests-{Guid.NewGuid()}";
                services.AddDbContext<LeadsDbContext>(o =>
                    o.UseInMemoryDatabase(dbName));

                services.RemoveAll<ICaptchaValidator>();
                var captcha = new Mock<ICaptchaValidator>();
                captcha.Setup(x => x.ValidateAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                       .ReturnsAsync((true, 0.9m, "turnstile"));
                services.AddSingleton<ICaptchaValidator>(captcha.Object);

                services.RemoveAll<IEmailSender>();
                var email = new Mock<IEmailSender>();
                email.Setup(x => x.SendTeamNotificationAsync(It.IsAny<BeTre.Leads.Domain.Leads.Lead>(), It.IsAny<CancellationToken>()))
                     .Returns(Task.CompletedTask);
                email.Setup(x => x.SendAutoReplyAsync(It.IsAny<BeTre.Leads.Domain.Leads.Lead>(), It.IsAny<CancellationToken>()))
                     .Returns(Task.CompletedTask);
                services.AddSingleton<IEmailSender>(email.Object);

                services.RemoveAll<IEmailDeliveryChannel>();
                services.AddSingleton<IEmailDeliveryChannel>(new BeTre.Leads.Tests.Communication.RecordingEmailChannel());

                configureServices?.Invoke(services);
            });
        });
    }

    private static LeadCreateRequest BuildValidRequest(string? captchaToken = null)
    {
        return new LeadCreateRequest(
            name: "Luis Fernando",
            email: "luis@example.com",
            message: "Oi",
            consentAccepted: true,
            consentVersion: "v1.0",
            phone: null,
            company: null,
            subject: null,
            service: null,
            source: null,
            lang: "pt-BR",
            utmSource: null,
            utmMedium: null,
            utmCampaign: null,
            utmTerm: null,
            utmContent: null,
            page: new PageDto("/empresa", null),
            client: new ClientDto("1.1.1.1", "UA"),
            captchaToken: captchaToken ?? new string('a', 20)
        );
    }

    private static async Task<JsonElement> ReadJson(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(text) ? "{}" : text);
        return doc.RootElement.Clone();
    }

    private static async Task<string> LoginAndGetToken(HttpClient client, string email = "admin@example.com", string password = "Admin123!test")
    {
        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            password
        });

        resp.EnsureSuccessStatusCode();
        var json = await ReadJson(resp);
        return json.GetProperty("accessToken").GetString()!;
    }

    private static Lead BuildLead(
        string email,
        LeadStatus status = LeadStatus.Created,
        DateTime? createdAt = null,
        string? source = "site",
        string? service = "crm",
        string? company = "BeTre")
    {
        var lead = Lead.Create(new LeadCreateParams(
            Name: "Lead Test",
            Email: email,
            Message: "Mensagem",
            ConsentAccepted: true,
            ConsentVersion: "v1",
            Phone: "11999999999",
            Company: company,
            Subject: "Contato",
            Service: service,
            Source: source,
            Lang: "pt-BR",
            UtmSource: null,
            UtmMedium: null,
            UtmCampaign: null,
            UtmTerm: null,
            UtmContent: null,
            PagePath: "/contato",
            PageReferrer: null,
            ClientIp: "10.0.0.1",
            ClientUserAgent: "Test UA",
            CaptchaProvider: "turnstile",
            CaptchaScore: 0.9m,
            SpamScore: null));

        if (status == LeadStatus.Emailed)
            lead.MarkEmailed();
        else if (status == LeadStatus.Processed)
            lead.MarkProcessed();
        else if (status == LeadStatus.Discarded)
            lead.Discard(CommercialReasonSeeds.IdFor(CommercialReasonSeeds.DisqualificationCatalog, "spam"), "teste");

        if (createdAt is not null)
        {
            typeof(Lead).GetProperty(nameof(Lead.CreatedAt))!
                .SetValue(lead, createdAt.Value);
        }

        return lead;
    }

    private static void SetPrivateProperty<T>(object target, string propertyName, T value)
    {
        target.GetType().GetProperty(propertyName)!.SetValue(target, value);
    }

    private static async Task<User> CreateUserAsync(IServiceProvider services, string roleName, string email, string password)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var passwords = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();
        var role = await db.Roles.SingleAsync(x => x.Name == roleName);

        var pending = User.Create($"{roleName} User", email, "pending");
        var user = User.Create(pending.Name, pending.Email, passwords.HashPassword(pending, password));
        user.AddRole(role);

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static async Task<Guid> CreateCompanyAsync(HttpClient client, string name = "Contact Company")
    {
        var resp = await client.PostAsJsonAsync("/api/v1/companies", new
        {
            name
        });

        resp.EnsureSuccessStatusCode();
        var json = await ReadJson(resp);
        return Guid.Parse(json.GetProperty("id").GetString()!);
    }

    private static async Task<Guid> CreateOpportunityStageAsync(HttpClient client, string name, int sortOrder)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/opportunity-stages", new
        {
            name,
            sortOrder,
            isActive = true
        });

        resp.EnsureSuccessStatusCode();
        var json = await ReadJson(resp);
        return Guid.Parse(json.GetProperty("id").GetString()!);
    }

    private static async Task<Guid> CreateContactAsync(HttpClient client, Guid companyId, string name = "Opportunity Contact")
    {
        var resp = await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name,
            email = $"{Guid.NewGuid():N}@example.com",
            isPrimary = true
        });

        resp.EnsureSuccessStatusCode();
        var json = await ReadJson(resp);
        return Guid.Parse(json.GetProperty("id").GetString()!);
    }

    private static async Task<Guid> CreateOpportunityAsync(HttpClient client, Guid companyId, Guid stageId, string title = "Opportunity Test")
    {
        var resp = await client.PostAsJsonAsync("/api/v1/opportunities", new
        {
            title,
            companyId,
            stageId,
            expectedValue = 1000m,
            probability = 0.5m
        });

        resp.EnsureSuccessStatusCode();
        var json = await ReadJson(resp);
        return Guid.Parse(json.GetProperty("id").GetString()!);
    }

    private static string AgendaTimeZoneQuery(string timeZoneId) => Uri.EscapeDataString(timeZoneId);

    private static string ResolveDeterministicAgendaTimeZone(DateTime nowUtc)
    {
        for (var offset = -11; offset <= 12; offset++)
        {
            var localHour = ((nowUtc.Hour + offset) % 24 + 24) % 24;
            if (localHour <= 21)
                return offset == 0 ? "UTC" : offset > 0 ? $"Etc/GMT-{offset}" : $"Etc/GMT+{-offset}";
        }

        return "UTC";
    }

    private static async Task<Guid> CreateActivityAsync(HttpClient client, string subject = "Activity Test", object? links = null)
    {

        var payload = links ?? new
        {
            type = "Task",
            subject,
            body = "Initial body",
            dueAt = DateTime.UtcNow.AddDays(1)
        };

        var resp = await client.PostAsJsonAsync("/api/v1/activities", payload);
        resp.EnsureSuccessStatusCode();
        var json = await ReadJson(resp);
        return Guid.Parse(json.GetProperty("id").GetString()!);
    }

    private static async Task<Guid> CreateServiceCatalogItemAsync(
        HttpClient client,
        string code,
        string name = "Catalog Item",
        string category = "Software",
        string defaultUnit = "Hour",
        string? tags = null)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/service-catalog", new
        {
            code,
            name,
            category,
            description = "Catalog description",
            defaultUnit,
            tags
        });

        resp.EnsureSuccessStatusCode();
        var json = await ReadJson(resp);
        return Guid.Parse(json.GetProperty("id").GetString()!);
    }

    private static async Task<Guid> CreateReasonAsync(HttpClient client, string catalogRoute, string? code = null)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var response = await client.PostAsJsonAsync($"/api/v1/{catalogRoute}", new
        {
            code = code ?? $"motivo-{suffix}",
            name = $"Motivo {suffix}",
            description = (string?)null,
            sortOrder = 0
        });

        response.EnsureSuccessStatusCode();
        return Guid.Parse((await ReadJson(response)).GetProperty("id").GetString()!);
    }

    private static Task<Guid> CreateLossReasonAsync(HttpClient client, string? code = null) =>
        CreateReasonAsync(client, "opportunity-loss-reasons", code);

    private static Task<Guid> CreateDisqualificationReasonAsync(HttpClient client) =>
        CreateReasonAsync(client, "lead-disqualification-reasons");

    private static async Task<Guid> CreateLaborRoleAsync(HttpClient client, string name = "Dev .NET Pleno", string? level = "Pleno")
    {
        var resp = await client.PostAsJsonAsync("/api/v1/labor-roles", new
        {
            name,
            level,
            description = "Delivery role"
        });

        resp.EnsureSuccessStatusCode();
        var json = await ReadJson(resp);
        return Guid.Parse(json.GetProperty("id").GetString()!);
    }

    private static async Task<Guid> CreateRateCardRateAsync(
        HttpClient client,
        Guid laborRoleId,
        decimal hourlyRate = 150m,
        string currency = "BRL",
        DateTime? validFrom = null,
        DateTime? validTo = null)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/rate-card", new
        {
            laborRoleId,
            hourlyRate,
            currency,
            validFrom = validFrom ?? new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            validTo,
            notes = "Default rate"
        });

        resp.EnsureSuccessStatusCode();
        var json = await ReadJson(resp);
        return Guid.Parse(json.GetProperty("id").GetString()!);
    }

    private static async Task<Guid> CreateEstimateAsync(
        HttpClient client,
        Guid opportunityId,
        Guid laborRoleId,
        decimal hours = 10m,
        string notes = "Initial estimate")
    {
        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/estimates", new
        {
            notes,
            lines = new[]
            {
                new { laborRoleId, description = "Discovery and delivery", hours }
            },
            assumptions = new[] { "Cliente disponibiliza acessos." },
            outOfScope = new[] { "Licencas de terceiros." }
        });

        resp.EnsureSuccessStatusCode();
        var json = await ReadJson(resp);
        return Guid.Parse(json.GetProperty("id").GetString()!);
    }

    private static async Task<Guid> CreateProposalAsync(
        HttpClient client,
        Guid opportunityId,
        Guid? serviceCatalogItemId = null,
        decimal quantity = 2m,
        decimal unitPrice = 500m,
        string title = "Implementation package")
    {
        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/proposals", new
        {
            validUntil = DateTime.UtcNow.AddDays(15),
            notes = "Initial proposal",
            items = new[]
            {
                new
                {
                    serviceCatalogItemId,
                    title,
                    description = "Commercial item",
                    quantity,
                    unitPrice
                }
            }
        });

        resp.EnsureSuccessStatusCode();
        var json = await ReadJson(resp);
        return Guid.Parse(json.GetProperty("id").GetString()!);
    }

    [Fact]
    public async Task Post_lead_returns_201_when_valid_and_includes_request_id_header()
    {
        var factory = CreateFactory();

        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var req = BuildValidRequest();
        client.DefaultRequestHeaders.Add("X-Request-Id", "test-req-123");

        var resp = await client.PostAsJsonAsync("/api/v1/leads", req);

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        Assert.True(resp.Headers.TryGetValues("X-Request-Id", out var ridValues));
        Assert.Equal("test-req-123", ridValues.Single());

        var json = await ReadJson(resp);

        Assert.True(json.TryGetProperty("id", out var idProp));
        Assert.True(Guid.TryParse(idProp.GetString(), out _));

        var createdId = Guid.Parse(idProp.GetString()!);

        using var scope = factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

        var exists = await ctx.Leads.AsNoTracking().AnyAsync(x => x.Id == createdId);
        Assert.True(exists);
    }

    [Fact]
    public async Task Login_returns_valid_token_for_seeded_admin()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();

        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin@example.com",
            password = "Admin123!test"
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var json = await ReadJson(resp);
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("accessToken").GetString()));
        Assert.Equal("admin@example.com", json.GetProperty("user").GetProperty("email").GetString());
        Assert.Contains("Admin", json.GetProperty("user").GetProperty("roles").EnumerateArray().Select(x => x.GetString()));
    }

    [Fact]
    public async Task Refresh_renews_access_token_from_http_only_cookie()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin@example.com",
            password = "Admin123!test"
        });

        login.EnsureSuccessStatusCode();
        var setCookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("betre.crm.refreshToken=", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);

        client.DefaultRequestHeaders.Add("Cookie", setCookie.Split(';')[0]);
        var refresh = await client.PostAsync("/api/v1/auth/refresh", content: null);

        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);

        var json = await ReadJson(refresh);
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("accessToken").GetString()));
        Assert.Equal("admin@example.com", json.GetProperty("user").GetProperty("email").GetString());
        Assert.Contains("betre.crm.refreshToken=", Assert.Single(refresh.Headers.GetValues("Set-Cookie")));
    }

    [Fact]
    public async Task Login_generates_audit_log()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Request-Id", "login-audit-req");

        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin@example.com",
            password = "Admin123!test"
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

        var log = await db.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.Action == AuditActions.Login && x.RequestId == "login-audit-req");

        Assert.Equal("Auth", log.EntityType);
        Assert.Equal("admin@example.com", log.ActorEmail);
        Assert.False(string.IsNullOrWhiteSpace(log.TraceId));
    }

    [Fact]
    public async Task Login_five_failures_lock_identifier_and_audit_without_sensitive_payload()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        HttpResponseMessage? response = null;

        for (var attempt = 0; attempt < 5; attempt++)
        {
            response = await client.PostAsJsonAsync("/api/v1/auth/login", new
            {
                email = "distributed@example.com",
                password = "NeverPersistThisPassword!"
            });
        }

        Assert.NotNull(response);
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("authentication_temporarily_unavailable", body.GetProperty("code").GetString());
        Assert.DoesNotContain("distributed@example.com", await response.Content.ReadAsStringAsync());

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var lockout = await db.LoginLockouts.AsNoTracking().SingleAsync();
        Assert.Equal(64, lockout.EmailHash.Length);
        Assert.DoesNotContain("@", lockout.EmailHash);

        var audit = await db.AuditLogs.AsNoTracking().SingleAsync(x => x.Action == AuditActions.LoginBlocked);
        Assert.DoesNotContain("distributed@example.com", audit.MetadataJson ?? string.Empty);
        Assert.DoesNotContain("NeverPersistThisPassword", audit.MetadataJson ?? string.Empty);
    }

    [Fact]
    public async Task Successful_login_clears_previous_failures()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();

        for (var attempt = 0; attempt < 4; attempt++)
        {
            var failed = await client.PostAsJsonAsync("/api/v1/auth/login", new
            {
                email = "admin@example.com",
                password = "WrongPassword!"
            });
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var success = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin@example.com",
            password = "Admin123!test"
        });
        Assert.Equal(HttpStatusCode.OK, success.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.Empty(await db.LoginLockouts.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task Correct_password_does_not_bypass_active_identifier_lockout()
    {
        var factory = CreateFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var lockouts = scope.ServiceProvider.GetRequiredService<ILoginLockoutService>();
            for (var attempt = 0; attempt < 5; attempt++)
                await lockouts.RegisterFailureAsync("admin@example.com", $"10.0.0.{attempt}", CancellationToken.None);
        }

        var response = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin@example.com",
            password = "Admin123!test"
        });

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(
            "authentication_temporarily_unavailable",
            (await ReadJson(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Unknown_and_known_identifiers_return_same_invalid_credentials_shape()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();

        var unknown = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "unknown@example.com",
            password = "WrongPassword!"
        });
        var known = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin@example.com",
            password = "WrongPassword!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, known.StatusCode);
        Assert.Equal(
            (await ReadJson(unknown)).GetProperty("code").GetString(),
            (await ReadJson(known)).GetProperty("code").GetString());
    }

    [Fact]
    public void Base_configuration_disables_captcha_bypass()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        Assert.True(File.Exists(path));
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        Assert.Equal("false", json.RootElement.GetProperty("CAPTCHA_BYPASS").GetString());
    }

    [Fact]
    public void Frontend_url_provider_builds_login_and_encoded_reset_urls_from_configuration()
    {
        var factory = CreateFactory();
        using var scope = factory.Services.CreateScope();
        var urls = scope.ServiceProvider.GetRequiredService<IFrontendUrlProvider>();

        Assert.Equal("http://localhost:4200/login", urls.LoginUrl);
        Assert.Equal(
            "http://localhost:4200/reset-password?token=a%2Bb%2Fc%3D%3D",
            urls.BuildResetPasswordUrl("a+b/c=="));
    }

    [Fact]
    public async Task Email_change_request_audits_domain_without_full_addresses_or_reason()
    {
        var email = new Mock<IEmailSender>();
        email.Setup(x => x.SendEmailChangeRequestAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var factory = CreateFactory(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton(email.Object);
        });
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsJsonAsync("/api/v1/auth/email-change-request", new
        {
            requestedEmail = "new-address@controlled.example",
            reason = "Sensitive internal context"
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var audit = await db.AuditLogs.AsNoTracking().SingleAsync(x => x.Action == AuditActions.EmailChangeRequest);
        Assert.Contains("controlled.example", audit.MetadataJson ?? string.Empty);
        Assert.DoesNotContain("new-address", audit.MetadataJson ?? string.Empty);
        Assert.DoesNotContain("Sensitive internal context", audit.MetadataJson ?? string.Empty);
    }

    [Fact]
    public async Task User_delete_audit_keeps_traceability_without_deleted_personal_data()
    {
        var factory = CreateFactory();
        var deleted = await CreateUserAsync(factory.Services, AuthRoles.Leitura, "delete-audit@example.com", "Read123!test");
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.DeleteAsync($"/api/v1/users/{deleted.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var audit = await db.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.Action == AuditActions.UserDelete && x.EntityId == deleted.Id.ToString());
        Assert.DoesNotContain("delete-audit@example.com", audit.OldValuesJson ?? string.Empty);
        Assert.DoesNotContain("Read123!test", audit.OldValuesJson ?? string.Empty);
        Assert.Contains("Leitura", audit.OldValuesJson ?? string.Empty);
    }

    [Fact]
    public async Task Protected_endpoint_returns_401_without_token()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();

        var resp = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Protected_endpoint_returns_200_with_valid_token()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var resp = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var json = await ReadJson(resp);
        Assert.Equal("admin@example.com", json.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Rbac_returns_403_when_role_is_not_allowed()
    {
        var factory = CreateFactory();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var passwords = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();
            var role = await db.Roles.SingleAsync(x => x.Name == AuthRoles.Leitura);

            var user = User.Create("Read User", "read@example.com", "pending");
            user = User.Create(user.Name, user.Email, passwords.HashPassword(user, "Read123!test"));
            user.AddRole(role);

            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client, "read@example.com", "Read123!test");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var resp = await client.GetAsync("/api/v1/auth/admin-check");

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Protected_admin_action_generates_audit_log_with_request_id()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Request-Id", "admin-audit-req");

        var resp = await client.GetAsync("/api/v1/auth/admin-check");

        Assert.Equal(HttpStatusCode.NoContent, resp.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

        var log = await db.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.Action == AuditActions.AdminCheck && x.RequestId == "admin-audit-req");

        Assert.Equal("Auth", log.EntityType);
        Assert.Equal("admin@example.com", log.ActorEmail);
        Assert.False(string.IsNullOrWhiteSpace(log.TraceId));
    }

    [Fact]
    public async Task Audit_logs_query_returns_paged_result()
    {
        var factory = CreateFactory();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

            db.AuditLogs.Add(AuditLog.Create(
                action: "PagedAuditTest",
                entityType: "Test",
                requestId: "paged-1",
                traceId: "trace-1"));

            db.AuditLogs.Add(AuditLog.Create(
                action: "PagedAuditTest",
                entityType: "Test",
                requestId: "paged-2",
                traceId: "trace-2"));

            await db.SaveChangesAsync();
        }

        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = await client.GetAsync("/api/v1/audit-logs?action=PagedAuditTest&page=1&pageSize=1&sortBy=occurredAt&sortDir=asc");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var json = await ReadJson(resp);

        Assert.Equal(2, json.GetProperty("total").GetInt32());
        Assert.Equal(1, json.GetProperty("page").GetInt32());
        Assert.Equal(1, json.GetProperty("pageSize").GetInt32());
        Assert.Equal(1, json.GetProperty("items").GetArrayLength());
        Assert.Equal("PagedAuditTest", json.GetProperty("items")[0].GetProperty("action").GetString());
    }

    [Fact]
    public async Task Audit_logs_get_by_id_returns_event_and_not_found()
    {
        var factory = CreateFactory();
        var log = AuditLog.Create(
            action: "AuditDetailTest",
            entityType: "Test",
            entityId: Guid.NewGuid().ToString(),
            requestId: "audit-detail-req",
            traceId: "audit-detail-trace");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            db.AuditLogs.Add(log);
            await db.SaveChangesAsync();
        }

        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = await client.GetAsync($"/api/v1/audit-logs/{log.Id}");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(log.Id, Guid.Parse(json.GetProperty("id").GetString()!));
        Assert.Equal("AuditDetailTest", json.GetProperty("action").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/audit-logs/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Admin_leads_list_paginates_and_filters_by_status_and_date()
    {
        var factory = CreateFactory();
        var now = DateTime.UtcNow;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            db.Leads.Add(BuildLead("created-1@example.com", LeadStatus.Created, now.AddDays(-2)));
            db.Leads.Add(BuildLead("created-2@example.com", LeadStatus.Created, now.AddDays(-1)));
            db.Leads.Add(BuildLead("processed@example.com", LeadStatus.Processed, now));
            await db.SaveChangesAsync();
        }

        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = await client.GetAsync($"/api/v1/admin/leads?status=Created&from={Uri.EscapeDataString(now.AddDays(-3).ToString("O"))}&to={Uri.EscapeDataString(now.AddHours(-12).ToString("O"))}&page=1&pageSize=1&sortBy=createdAt&sortDir=asc");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);

        Assert.Equal(2, json.GetProperty("total").GetInt32());
        Assert.Equal(1, json.GetProperty("items").GetArrayLength());
        Assert.False(json.GetProperty("items")[0].TryGetProperty("clientIp", out _));
        Assert.False(json.GetProperty("items")[0].TryGetProperty("clientUserAgent", out _));
    }

    [Fact]
    public async Task Comercial_and_leitura_do_not_receive_sensitive_lead_fields()
    {
        var factory = CreateFactory();
        Guid leadId;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var lead = BuildLead("sensitive@example.com");
            db.Leads.Add(lead);
            await db.SaveChangesAsync();
            leadId = lead.Id;
        }

        await CreateUserAsync(factory.Services, AuthRoles.Comercial, "comercial@example.com", "Comercial123!test");
        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "leitura@example.com", "Leitura123!test");

        var client = factory.CreateClient();

        var comercialToken = await LoginAndGetToken(client, "comercial@example.com", "Comercial123!test");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", comercialToken);
        var comercialResp = await client.GetAsync($"/api/v1/admin/leads/{leadId}?includeSensitive=true");
        var comercialJson = await ReadJson(comercialResp);

        Assert.Equal(HttpStatusCode.OK, comercialResp.StatusCode);
        Assert.False(comercialJson.TryGetProperty("clientIp", out _));
        Assert.False(comercialJson.TryGetProperty("clientUserAgent", out _));

        var leituraToken = await LoginAndGetToken(client, "leitura@example.com", "Leitura123!test");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", leituraToken);
        var leituraResp = await client.GetAsync($"/api/v1/admin/leads/{leadId}?includeSensitive=true");
        var leituraJson = await ReadJson(leituraResp);

        Assert.Equal(HttpStatusCode.OK, leituraResp.StatusCode);
        Assert.False(leituraJson.TryGetProperty("clientIp", out _));
        Assert.False(leituraJson.TryGetProperty("clientUserAgent", out _));
    }

    [Fact]
    public async Task Admin_receives_sensitive_fields_only_with_include_sensitive_and_audit_is_generated()
    {
        var factory = CreateFactory();
        Guid leadId;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var lead = BuildLead("admin-sensitive@example.com");
            db.Leads.Add(lead);
            await db.SaveChangesAsync();
            leadId = lead.Id;
        }

        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var withoutResp = await client.GetAsync($"/api/v1/admin/leads/{leadId}");
        var withoutJson = await ReadJson(withoutResp);

        Assert.Equal(HttpStatusCode.OK, withoutResp.StatusCode);
        Assert.False(withoutJson.TryGetProperty("clientIp", out _));

        client.DefaultRequestHeaders.Add("X-Request-Id", "sensitive-read-req");
        var withResp = await client.GetAsync($"/api/v1/admin/leads/{leadId}?includeSensitive=true");
        var withJson = await ReadJson(withResp);

        Assert.Equal(HttpStatusCode.OK, withResp.StatusCode);
        Assert.Equal("10.0.0.1", withJson.GetProperty("clientIp").GetString());
        Assert.Equal("Test UA", withJson.GetProperty("clientUserAgent").GetString());

        using var auditScope = factory.Services.CreateScope();
        var auditDb = auditScope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var log = await auditDb.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.Action == AuditActions.LeadSensitiveRead && x.RequestId == "sensitive-read-req");

        Assert.Equal("Lead", log.EntityType);
        Assert.Equal(leadId.ToString(), log.EntityId);
    }

    [Fact]
    public async Task Admin_lead_actions_assign_owner_mark_processed_and_discard_change_state_and_audit()
    {
        var factory = CreateFactory();
        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "owner@example.com", "Owner123!test");
        Guid assignLeadId;
        Guid processLeadId;
        Guid discardLeadId;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var assignLead = BuildLead("assign@example.com");
            var processLead = BuildLead("process@example.com");
            var discardLead = BuildLead("discard@example.com");
            db.Leads.AddRange(assignLead, processLead, discardLead);
            await db.SaveChangesAsync();
            assignLeadId = assignLead.Id;
            processLeadId = processLead.Id;
            discardLeadId = discardLead.Id;
        }

        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Request-Id", "lead-action-req");

        var assignResp = await client.PostAsJsonAsync($"/api/v1/admin/leads/{assignLeadId}/assign-owner", new { ownerUserId = owner.Id });
        var processResp = await client.PostAsync($"/api/v1/admin/leads/{processLeadId}/mark-processed", null);
        var disqualificationReasonId = await CreateDisqualificationReasonAsync(client);
        var discardResp = await client.PostAsJsonAsync($"/api/v1/admin/leads/{discardLeadId}/discard", new { disqualificationReasonId, reason = "sem fit" });

        Assert.Equal(HttpStatusCode.OK, assignResp.StatusCode);
        Assert.Equal(HttpStatusCode.OK, processResp.StatusCode);
        Assert.Equal(HttpStatusCode.OK, discardResp.StatusCode);

        using var assertScope = factory.Services.CreateScope();
        var assertDb = assertScope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var assigned = await assertDb.Leads.AsNoTracking().SingleAsync(x => x.Id == assignLeadId);
        var processed = await assertDb.Leads.AsNoTracking().SingleAsync(x => x.Id == processLeadId);
        var discarded = await assertDb.Leads.AsNoTracking().SingleAsync(x => x.Id == discardLeadId);

        Assert.Equal(owner.Id, assigned.OwnerUserId);
        Assert.Equal(LeadStatus.Processed, processed.Status);
        Assert.Equal(LeadStatus.Discarded, discarded.Status);
        Assert.Equal("sem fit", discarded.DiscardReason);

        Assert.True(await assertDb.AuditLogs.AsNoTracking()
            .AnyAsync(x => x.Action == AuditActions.LeadAssignOwner && x.EntityId == assignLeadId.ToString()));
    }

    [Fact]
    public async Task Post_lead_returns_400_with_standard_api_error_shape_for_validation()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();

        var req = BuildValidRequest();
        req = req with { email = "invalid-email" };

        var resp = await client.PostAsJsonAsync("/api/v1/leads", req);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.True(resp.Headers.Contains("X-Request-Id"));

        var json = await ReadJson(resp);

        Assert.Equal(400, json.GetProperty("status").GetInt32());
        Assert.Equal("Validation failed", json.GetProperty("message").GetString());
        Assert.Equal("validation_error", json.GetProperty("code").GetString());
        Assert.True(json.TryGetProperty("requestId", out _));
        Assert.True(json.TryGetProperty("traceId", out _));

        Assert.True(json.TryGetProperty("errors", out var errors));
        Assert.Equal(JsonValueKind.Array, errors.ValueKind);
        Assert.True(errors.GetArrayLength() > 0);
    }

    [Fact]
    public async Task Post_lead_returns_401_with_standard_api_error_shape_for_captcha()
    {
        var factory = CreateFactory(services =>
        {
            services.RemoveAll<ICaptchaValidator>();
            var captcha = new Mock<ICaptchaValidator>();
            captcha.Setup(x => x.ValidateAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                   .ReturnsAsync((false, 0.1m, "turnstile"));
            services.AddSingleton<ICaptchaValidator>(captcha.Object);
        });

        var client = factory.CreateClient();

        var req = BuildValidRequest();

        var resp = await client.PostAsJsonAsync("/api/v1/leads", req);

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        Assert.True(resp.Headers.Contains("X-Request-Id"));

        var json = await ReadJson(resp);

        Assert.Equal(401, json.GetProperty("status").GetInt32());
        Assert.Equal("Captcha validation failed", json.GetProperty("message").GetString());
        Assert.Equal("captcha_invalid", json.GetProperty("code").GetString());
        Assert.True(json.TryGetProperty("requestId", out _));
        Assert.True(json.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Post_lead_returns_415_with_standard_api_error_shape_when_content_type_is_not_json()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();

        var payload = JsonSerializer.Serialize(BuildValidRequest());
        using var content = new StringContent(payload, Encoding.UTF8, "text/plain");

        var resp = await client.PostAsync("/api/v1/leads", content);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, resp.StatusCode);
        Assert.True(resp.Headers.Contains("X-Request-Id"));

        var json = await ReadJson(resp);

        Assert.Equal(415, json.GetProperty("status").GetInt32());
        Assert.Equal("unsupported_media_type", json.GetProperty("code").GetString());
        Assert.True(json.TryGetProperty("requestId", out _));
    }

    [Fact]
    public async Task Post_lead_returns_429_with_standard_api_error_shape_when_rate_limit_exceeded()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();

        HttpResponseMessage? last = null;

        for (var i = 0; i < 11; i++)
        {
            last = await client.PostAsJsonAsync("/api/v1/leads", BuildValidRequest(captchaToken: new string('b', 20)));
        }

        Assert.NotNull(last);
        Assert.Equal(HttpStatusCode.TooManyRequests, last!.StatusCode);
        Assert.True(last.Headers.Contains("X-Request-Id"));

        var json = await ReadJson(last);

        Assert.Equal(429, json.GetProperty("status").GetInt32());
        Assert.Equal("rate_limit_exceeded", json.GetProperty("code").GetString());
        Assert.True(json.TryGetProperty("requestId", out _));
    }

    [Fact]
    public async Task Post_login_returns_429_with_standard_api_error_shape_when_rate_limit_exceeded()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        HttpResponseMessage? last = null;

        for (var i = 0; i < 6; i++)
        {
            last = await client.PostAsJsonAsync("/api/v1/auth/login", new
            {
                email = "unknown@example.test",
                password = "invalid-password"
            });
        }

        Assert.NotNull(last);
        Assert.Equal(HttpStatusCode.TooManyRequests, last!.StatusCode);
        var json = await ReadJson(last);
        Assert.Equal(429, json.GetProperty("status").GetInt32());
        Assert.Equal("rate_limit_exceeded", json.GetProperty("code").GetString());
        Assert.True(json.TryGetProperty("requestId", out _));
    }

    [Fact]
    public async Task Api_responses_include_baseline_security_headers()
    {
        var factory = CreateFactory();
        var response = await factory.CreateClient().GetAsync("/health/live");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("camera=()", response.Headers.GetValues("Permissions-Policy").Single());
    }

    [Fact]
    public async Task Post_lead_returns_500_with_standard_api_error_shape_for_unhandled_exception()
    {
        var factory = CreateFactory(services =>
        {

            services.RemoveAll<ILeadRepository>();
            var repo = new Mock<ILeadRepository>();
            repo.Setup(x => x.AddAsync(It.IsAny<BeTre.Leads.Domain.Leads.Lead>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("boom"));
            services.AddSingleton<ILeadRepository>(repo.Object);
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Request-Id", "req-500-test");

        var req = BuildValidRequest();

        var resp = await client.PostAsJsonAsync("/api/v1/leads", req);

        Assert.Equal(HttpStatusCode.InternalServerError, resp.StatusCode);
        Assert.True(resp.Headers.TryGetValues("X-Request-Id", out var ridValues));
        Assert.Equal("req-500-test", ridValues.Single());

        var json = await ReadJson(resp);

        Assert.Equal(500, json.GetProperty("status").GetInt32());
        Assert.Equal("internal_error", json.GetProperty("code").GetString());
        Assert.True(json.TryGetProperty("requestId", out var requestIdProp));
        Assert.Equal("req-500-test", requestIdProp.GetString());
        Assert.True(json.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Companies_crud_basic_works_and_normalizes_cnpj()
    {
        var factory = CreateFactory();
        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "company-owner@example.com", "Owner123!test");

        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createResp = await client.PostAsJsonAsync("/api/v1/companies", new
        {
            name = "BeTre Tecnologia",
            tradeName = "BeTre",
            cnpj = "11.222.333/0001-81",
            website = "https://betre.com.br",
            industry = "Tecnologia",
            sizeRange = "11-50",
            notes = "Conta estratégica",
            ownerUserId = owner.Id
        });

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await ReadJson(createResp);
        var id = Guid.Parse(created.GetProperty("id").GetString()!);
        Assert.Equal("11222333000181", created.GetProperty("cnpj").GetString());
        Assert.Equal(owner.Id, Guid.Parse(created.GetProperty("ownerUserId").GetString()!));

        var getResp = await client.GetAsync($"/api/v1/companies/{id}");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        var updateResp = await client.PutAsJsonAsync($"/api/v1/companies/{id}", new
        {
            name = "BeTre Tecnologia Ltda",
            tradeName = "BeTre CRM",
            cnpj = "11.222.333/0001-81",
            website = "https://crm.betre.com.br",
            industry = "Software",
            sizeRange = "51-200",
            notes = "Atualizada",
            ownerUserId = owner.Id
        });

        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = await ReadJson(updateResp);
        Assert.Equal("BeTre Tecnologia Ltda", updated.GetProperty("name").GetString());
        Assert.Equal("Software", updated.GetProperty("industry").GetString());
        Assert.Equal("51-200", updated.GetProperty("sizeRange").GetString());
        Assert.NotEqual(JsonValueKind.Null, updated.GetProperty("updatedAt").ValueKind);
    }

    [Fact]
    public async Task Companies_list_paginates_filters_and_sorts()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        await client.PostAsJsonAsync("/api/v1/companies", new { name = "Acme Alpha", tradeName = "Alpha", cnpj = "11.222.333/0001-81" });
        await client.PostAsJsonAsync("/api/v1/companies", new { name = "Acme Beta", tradeName = "Beta", cnpj = "45.723.174/0001-10" });
        await client.PostAsJsonAsync("/api/v1/companies", new { name = "Other Company", tradeName = "Other", cnpj = "12.345.678/0001-95" });

        var resp = await client.GetAsync("/api/v1/companies?query=Acme&page=1&pageSize=1&sortBy=name&sortDir=desc");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);

        Assert.Equal(2, json.GetProperty("total").GetInt32());
        Assert.Equal(1, json.GetProperty("page").GetInt32());
        Assert.Equal(1, json.GetProperty("pageSize").GetInt32());
        Assert.Equal(1, json.GetProperty("items").GetArrayLength());
        Assert.Equal("Acme Beta", json.GetProperty("items")[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task Companies_filter_by_owner_works()
    {
        var factory = CreateFactory();
        var ownerA = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "owner-a@example.com", "Owner123!test");
        var ownerB = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "owner-b@example.com", "Owner123!test");

        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        await client.PostAsJsonAsync("/api/v1/companies", new { name = "Owner A Company", ownerUserId = ownerA.Id });
        await client.PostAsJsonAsync("/api/v1/companies", new { name = "Owner B Company", ownerUserId = ownerB.Id });

        var resp = await client.GetAsync($"/api/v1/companies?ownerId={ownerA.Id}");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);

        Assert.Equal(1, json.GetProperty("total").GetInt32());
        Assert.Equal(ownerA.Id, Guid.Parse(json.GetProperty("items")[0].GetProperty("ownerUserId").GetString()!));
    }

    [Fact]
    public async Task Companies_archive_and_unarchive_work()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createResp = await client.PostAsJsonAsync("/api/v1/companies", new { name = "Archive Test" });
        var created = await ReadJson(createResp);
        var id = Guid.Parse(created.GetProperty("id").GetString()!);

        var archiveResp = await client.PostAsync($"/api/v1/companies/{id}/archive", null);
        Assert.Equal(HttpStatusCode.OK, archiveResp.StatusCode);
        var archived = await ReadJson(archiveResp);
        Assert.True(archived.GetProperty("isArchived").GetBoolean());

        var archivedListResp = await client.GetAsync("/api/v1/companies?isArchived=true");
        var archivedList = await ReadJson(archivedListResp);
        Assert.Equal(1, archivedList.GetProperty("total").GetInt32());

        var unarchiveResp = await client.PostAsync($"/api/v1/companies/{id}/unarchive", null);
        Assert.Equal(HttpStatusCode.OK, unarchiveResp.StatusCode);
        var unarchived = await ReadJson(unarchiveResp);
        Assert.False(unarchived.GetProperty("isArchived").GetBoolean());
    }

    [Fact]
    public async Task Companies_create_and_update_generate_audit_logs()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Request-Id", "company-audit-req");

        var createResp = await client.PostAsJsonAsync("/api/v1/companies", new { name = "Audit Company" });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await ReadJson(createResp);
        var id = Guid.Parse(created.GetProperty("id").GetString()!);

        var updateResp = await client.PutAsJsonAsync($"/api/v1/companies/{id}", new { name = "Audit Company Updated" });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

        Assert.True(await db.AuditLogs.AsNoTracking()
            .AnyAsync(x => x.Action == AuditActions.CompanyCreate && x.EntityId == id.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking()
            .AnyAsync(x => x.Action == AuditActions.CompanyUpdate && x.EntityId == id.ToString()));
    }

    [Fact]
    public async Task Invalid_model_binding_returns_400_with_standard_api_error_shape()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var content = new StringContent(
            """
            {
              "name": "Invalid RowVersion Company",
              "rowVersion": "not-base64"
            }
            """,
            Encoding.UTF8,
            "application/json");

        var resp = await client.PostAsync("/api/v1/companies", content);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(400, json.GetProperty("status").GetInt32());
        Assert.Equal("validation_error", json.GetProperty("code").GetString());
        Assert.True(json.GetProperty("errors").GetArrayLength() > 0);
    }

    [Fact]
    public async Task Companies_rbac_allows_leitura_get_and_blocks_writes()
    {
        var factory = CreateFactory();

        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var createResp = await adminClient.PostAsJsonAsync("/api/v1/companies", new { name = "RBAC Company" });
        var created = await ReadJson(createResp);
        var id = Guid.Parse(created.GetProperty("id").GetString()!);

        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "company-read@example.com", "Read123!test");
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client, "company-read@example.com", "Read123!test");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/companies")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/companies/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/companies", new { name = "Blocked" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"/api/v1/companies/{id}", new { name = "Blocked" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/v1/companies/{id}/archive", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/v1/companies/{id}/unarchive", null)).StatusCode);
    }

    [Fact]
    public async Task Contacts_crud_basic_works_with_company_link()
    {
        var factory = CreateFactory();
        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "contact-owner@example.com", "Owner123!test");

        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var companyId = await CreateCompanyAsync(client, "Contacts CRUD Company");

        var createResp = await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "Ana Contact",
            email = "ANA@EXAMPLE.COM",
            phone = "1133334444",
            whatsApp = "11999998888",
            title = "Compras",
            isPrimary = true,
            notes = "Contato principal",
            ownerUserId = owner.Id
        });

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await ReadJson(createResp);
        var id = Guid.Parse(created.GetProperty("id").GetString()!);
        Assert.Equal(companyId, Guid.Parse(created.GetProperty("companyId").GetString()!));
        Assert.Equal("ana@example.com", created.GetProperty("email").GetString());
        Assert.True(created.GetProperty("isPrimary").GetBoolean());

        var getResp = await client.GetAsync($"/api/v1/contacts/{id}");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        var updateResp = await client.PutAsJsonAsync($"/api/v1/contacts/{id}", new
        {
            companyId,
            name = "Ana Updated",
            email = "ana.updated@example.com",
            phone = "1144445555",
            whatsApp = "11888887777",
            title = "Diretora",
            isPrimary = false,
            notes = "Atualizada",
            ownerUserId = owner.Id
        });

        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = await ReadJson(updateResp);
        Assert.Equal("Ana Updated", updated.GetProperty("name").GetString());
        Assert.Equal("Diretora", updated.GetProperty("title").GetString());
        Assert.False(updated.GetProperty("isPrimary").GetBoolean());
        Assert.NotEqual(JsonValueKind.Null, updated.GetProperty("updatedAt").ValueKind);

        var deleteResp = await client.DeleteAsync($"/api/v1/contacts/{id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        var deletedGetResp = await client.GetAsync($"/api/v1/contacts/{id}");
        Assert.Equal(HttpStatusCode.NotFound, deletedGetResp.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var softDeleted = await db.Contacts.IgnoreQueryFilters().SingleAsync(x => x.Id == id);
        Assert.True(softDeleted.IsDeleted);
        Assert.NotNull(softDeleted.DeletedAt);
    }

    [Fact]
    public async Task Companies_update_with_stale_rowversion_returns_conflict()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var companyId = await CreateCompanyAsync(client, "Concurrency Company");

        var resp = await client.PutAsJsonAsync($"/api/v1/companies/{companyId}", new
        {
            name = "Concurrency Company Updated",
            rowVersion = new byte[] { 1, 2, 3 }
        });

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal("concurrency_conflict", json.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Contacts_list_paginates_filters_and_sorts()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var companyId = await CreateCompanyAsync(client, "Contacts List Company");

        await client.PostAsJsonAsync("/api/v1/contacts", new { companyId, name = "Acme Alpha", email = "alpha@example.com", title = "Analista", isPrimary = false });
        await client.PostAsJsonAsync("/api/v1/contacts", new { companyId, name = "Acme Beta", email = "beta@example.com", title = "Diretor", isPrimary = false });
        await client.PostAsJsonAsync("/api/v1/contacts", new { companyId, name = "Other Contact", email = "other@example.com", title = "Compras", isPrimary = false });

        var resp = await client.GetAsync("/api/v1/contacts?query=Acme&page=1&pageSize=1&sortBy=name&sortDir=desc");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);

        Assert.Equal(2, json.GetProperty("total").GetInt32());
        Assert.Equal(1, json.GetProperty("page").GetInt32());
        Assert.Equal(1, json.GetProperty("pageSize").GetInt32());
        Assert.Equal(1, json.GetProperty("items").GetArrayLength());
        Assert.Equal("Acme Beta", json.GetProperty("items")[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task Contacts_filter_by_company_and_company_endpoint_work()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var companyA = await CreateCompanyAsync(client, "Company A Contacts");
        var companyB = await CreateCompanyAsync(client, "Company B Contacts");

        await client.PostAsJsonAsync("/api/v1/contacts", new { companyId = companyA, name = "Company A Contact", email = "a@example.com", isPrimary = false });
        await client.PostAsJsonAsync("/api/v1/contacts", new { companyId = companyB, name = "Company B Contact", email = "b@example.com", isPrimary = false });

        var filteredResp = await client.GetAsync($"/api/v1/contacts?companyId={companyA}");
        Assert.Equal(HttpStatusCode.OK, filteredResp.StatusCode);
        var filtered = await ReadJson(filteredResp);
        Assert.Equal(1, filtered.GetProperty("total").GetInt32());
        Assert.Equal(companyA, Guid.Parse(filtered.GetProperty("items")[0].GetProperty("companyId").GetString()!));

        var companyResp = await client.GetAsync($"/api/v1/companies/{companyA}/contacts");
        Assert.Equal(HttpStatusCode.OK, companyResp.StatusCode);
        var companyContacts = await ReadJson(companyResp);
        Assert.Equal(1, companyContacts.GetProperty("total").GetInt32());
        Assert.Equal("Company A Contact", companyContacts.GetProperty("items")[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task Contacts_rbac_allows_leitura_get_and_blocks_writes()
    {
        var factory = CreateFactory();

        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var companyId = await CreateCompanyAsync(adminClient, "Contacts RBAC Company");
        var createResp = await adminClient.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "RBAC Contact",
            email = "rbac@example.com",
            isPrimary = false
        });
        var created = await ReadJson(createResp);
        var id = Guid.Parse(created.GetProperty("id").GetString()!);

        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "contact-read@example.com", "Read123!test");
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client, "contact-read@example.com", "Read123!test");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/contacts")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/contacts/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/companies/{companyId}/contacts")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/contacts", new { companyId, name = "Blocked", isPrimary = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"/api/v1/contacts/{id}", new { companyId, name = "Blocked", isPrimary = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"/api/v1/contacts/{id}")).StatusCode);
    }

    [Fact]
    public async Task Contacts_create_update_delete_generate_audit_logs()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Request-Id", "contact-audit-req");
        var companyId = await CreateCompanyAsync(client, "Contacts Audit Company");

        var createResp = await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "Audit Contact",
            email = "contact.audit@example.com",
            isPrimary = false
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await ReadJson(createResp);
        var id = Guid.Parse(created.GetProperty("id").GetString()!);

        var updateResp = await client.PutAsJsonAsync($"/api/v1/contacts/{id}", new
        {
            companyId,
            name = "Audit Contact Updated",
            email = "contact.audit.updated@example.com",
            isPrimary = false
        });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        var deleteResp = await client.DeleteAsync($"/api/v1/contacts/{id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

        Assert.True(await db.AuditLogs.AsNoTracking()
            .AnyAsync(x => x.Action == AuditActions.ContactCreate && x.EntityId == id.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking()
            .AnyAsync(x => x.Action == AuditActions.ContactUpdate && x.EntityId == id.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking()
            .AnyAsync(x => x.Action == AuditActions.ContactDelete && x.EntityId == id.ToString()));
    }

    [Fact]
    public async Task Admin_lead_delete_uses_soft_delete_and_hides_from_queries()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createResp = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Soft Delete Lead",
            email = "soft-delete-lead@example.com",
            message = "Mensagem",
            consentAccepted = true,
            consentVersion = "v1"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await ReadJson(createResp);
        var id = Guid.Parse(created.GetProperty("id").GetString()!);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/admin/leads/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/admin/leads/{id}")).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.False(await db.Leads.AnyAsync(x => x.Id == id));
        var softDeleted = await db.Leads.IgnoreQueryFilters().SingleAsync(x => x.Id == id);
        Assert.True(softDeleted.IsDeleted);
        Assert.NotNull(softDeleted.DeletedAt);
    }

    [Fact]
    public async Task Lead_sensitive_data_purge_clears_expired_leads_only_and_writes_audit()
    {
        var factory = CreateFactory();
        var oldLead = BuildLead("old-sensitive@example.com", createdAt: DateTime.UtcNow.AddDays(-45));
        var oldDeletedLead = BuildLead("old-deleted-sensitive@example.com", createdAt: DateTime.UtcNow.AddDays(-45));
        oldDeletedLead.SoftDelete();
        var recentLead = BuildLead("recent-sensitive@example.com", createdAt: DateTime.UtcNow.AddDays(-5));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            db.Leads.AddRange(oldLead, oldDeletedLead, recentLead);
            await db.SaveChangesAsync();
        }

        using (var scope = factory.Services.CreateScope())
        {
            var purger = scope.ServiceProvider.GetRequiredService<LeadSensitiveDataPurger>();
            var affected = await purger.PurgeAsync(retentionDays: 30, CancellationToken.None);
            Assert.Equal(2, affected);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var purged = await db.Leads.SingleAsync(x => x.Id == oldLead.Id);
            var purgedDeleted = await db.Leads.IgnoreQueryFilters().SingleAsync(x => x.Id == oldDeletedLead.Id);
            var recent = await db.Leads.SingleAsync(x => x.Id == recentLead.Id);

            Assert.Null(purged.ClientIp);
            Assert.Null(purged.ClientUserAgent);
            Assert.NotNull(purged.UpdatedAt);
            Assert.Null(purgedDeleted.ClientIp);
            Assert.Null(purgedDeleted.ClientUserAgent);
            Assert.True(purgedDeleted.IsDeleted);
            Assert.Equal("10.0.0.1", recent.ClientIp);
            Assert.Equal("Test UA", recent.ClientUserAgent);
            Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.SensitiveDataPurged));
        }
    }

    [Fact]
    public async Task Contacts_keep_single_primary_contact_per_company()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var companyId = await CreateCompanyAsync(client, "Contacts Primary Company");

        var firstResp = await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "First Primary",
            email = "first.primary@example.com",
            isPrimary = true
        });
        var first = await ReadJson(firstResp);
        var firstId = Guid.Parse(first.GetProperty("id").GetString()!);

        var secondResp = await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "Second Primary",
            email = "second.primary@example.com",
            isPrimary = true
        });
        var second = await ReadJson(secondResp);
        var secondId = Guid.Parse(second.GetProperty("id").GetString()!);

        var firstAfterSecondResp = await client.GetAsync($"/api/v1/contacts/{firstId}");
        var firstAfterSecond = await ReadJson(firstAfterSecondResp);
        Assert.False(firstAfterSecond.GetProperty("isPrimary").GetBoolean());
        Assert.True(second.GetProperty("isPrimary").GetBoolean());

        var promoteFirstResp = await client.PutAsJsonAsync($"/api/v1/contacts/{firstId}", new
        {
            companyId,
            name = "First Primary Again",
            email = "first.primary@example.com",
            isPrimary = true
        });
        Assert.Equal(HttpStatusCode.OK, promoteFirstResp.StatusCode);

        var secondAfterPromoteResp = await client.GetAsync($"/api/v1/contacts/{secondId}");
        var secondAfterPromote = await ReadJson(secondAfterPromoteResp);
        Assert.False(secondAfterPromote.GetProperty("isPrimary").GetBoolean());

        var listResp = await client.GetAsync($"/api/v1/companies/{companyId}/contacts");
        var list = await ReadJson(listResp);
        var primaryCount = list.GetProperty("items").EnumerateArray().Count(x => x.GetProperty("isPrimary").GetBoolean());
        Assert.Equal(1, primaryCount);
    }

    [Fact]
    public async Task Opportunities_create_with_valid_initial_stage()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Opportunity Create Company");
        var contactId = await CreateContactAsync(client, companyId, "Opportunity Primary Contact");
        var stageId = await CreateOpportunityStageAsync(client, "Prospecting Test", 1);

        var resp = await client.PostAsJsonAsync("/api/v1/opportunities", new
        {
            title = "New CRM Deal",
            companyId,
            primaryContactId = contactId,
            stageId,
            expectedValue = 25000m,
            probability = 0.25m,
            expectedCloseDate = DateTime.UtcNow.AddDays(30)
        });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal("New CRM Deal", json.GetProperty("title").GetString());
        Assert.Equal(companyId, Guid.Parse(json.GetProperty("companyId").GetString()!));
        Assert.Equal(contactId, Guid.Parse(json.GetProperty("primaryContactId").GetString()!));
        Assert.Equal(stageId, Guid.Parse(json.GetProperty("stageId").GetString()!));
        Assert.Equal("Open", json.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Opportunities_move_stage_works_when_open_and_is_blocked_after_won()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Opportunity Move Company");
        var stageA = await CreateOpportunityStageAsync(client, "Move A", 1);
        var stageB = await CreateOpportunityStageAsync(client, "Move B", 2);
        var id = await CreateOpportunityAsync(client, companyId, stageA, "Move Stage Deal");

        var moveResp = await client.PostAsJsonAsync($"/api/v1/opportunities/{id}/move-stage", new { stageId = stageB });
        Assert.Equal(HttpStatusCode.OK, moveResp.StatusCode);
        var moved = await ReadJson(moveResp);
        Assert.Equal(stageB, Guid.Parse(moved.GetProperty("stageId").GetString()!));

        var wonResp = await client.PostAsJsonAsync($"/api/v1/opportunities/{id}/mark-won", new { wonValue = 2000m });
        Assert.Equal(HttpStatusCode.OK, wonResp.StatusCode);

        var blockedMoveResp = await client.PostAsJsonAsync($"/api/v1/opportunities/{id}/move-stage", new { stageId = stageA });
        Assert.Equal(HttpStatusCode.BadRequest, blockedMoveResp.StatusCode);
    }

    [Fact]
    public async Task Opportunities_mark_won_and_mark_lost_work()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Opportunity Status Company");
        var stageId = await CreateOpportunityStageAsync(client, "Status Stage", 1);
        var wonId = await CreateOpportunityAsync(client, companyId, stageId, "Won Deal");
        var lostId = await CreateOpportunityAsync(client, companyId, stageId, "Lost Deal");

        var wonResp = await client.PostAsJsonAsync($"/api/v1/opportunities/{wonId}/mark-won", new { wonValue = 5000m });
        Assert.Equal(HttpStatusCode.OK, wonResp.StatusCode);
        var won = await ReadJson(wonResp);
        Assert.Equal("Won", won.GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, won.GetProperty("wonAt").ValueKind);
        Assert.Equal(5000m, won.GetProperty("expectedValue").GetDecimal());

        var lossReasonId = await CreateLossReasonAsync(client);
        var lostResp = await client.PostAsJsonAsync($"/api/v1/opportunities/{lostId}/mark-lost", new { lossReasonId, reason = "No budget" });
        Assert.Equal(HttpStatusCode.OK, lostResp.StatusCode);
        var lost = await ReadJson(lostResp);
        Assert.Equal("Lost", lost.GetProperty("status").GetString());
        Assert.Equal("No budget", lost.GetProperty("lostReason").GetString());
        Assert.NotEqual(JsonValueKind.Null, lost.GetProperty("lostAt").ValueKind);
    }

    [Fact]
    public async Task Opportunities_list_paginates_and_filters()
    {
        var factory = CreateFactory();
        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "op-owner@example.com", "Owner123!test");
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyA = await CreateCompanyAsync(client, "Pipeline Alpha Company");
        var companyB = await CreateCompanyAsync(client, "Pipeline Beta Company");
        var stageA = await CreateOpportunityStageAsync(client, "Pipeline Stage A", 1);
        var stageB = await CreateOpportunityStageAsync(client, "Pipeline Stage B", 2);

        await client.PostAsJsonAsync("/api/v1/opportunities", new { title = "Alpha Deal One", companyId = companyA, stageId = stageA, ownerUserId = owner.Id, expectedValue = 100m, probability = 0.1m });
        await client.PostAsJsonAsync("/api/v1/opportunities", new { title = "Alpha Deal Two", companyId = companyA, stageId = stageA, ownerUserId = owner.Id, expectedValue = 200m, probability = 0.2m });
        await client.PostAsJsonAsync("/api/v1/opportunities", new { title = "Beta Deal", companyId = companyB, stageId = stageB, expectedValue = 300m, probability = 0.3m });

        var resp = await client.GetAsync($"/api/v1/opportunities?query=Alpha&status=Open&stageId={stageA}&companyId={companyA}&ownerId={owner.Id}&page=1&pageSize=1&sortBy=title&sortDir=desc");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);

        Assert.Equal(2, json.GetProperty("total").GetInt32());
        Assert.Equal(1, json.GetProperty("page").GetInt32());
        Assert.Equal(1, json.GetProperty("pageSize").GetInt32());
        Assert.Equal("Alpha Deal Two", json.GetProperty("items")[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task Opportunities_board_groups_open_deals_by_stage_with_metrics()
    {
        var factory = CreateFactory();
        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "board-owner@example.com", "Owner123!test");
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyA = await CreateCompanyAsync(client, "Board Alpha Company");
        var companyB = await CreateCompanyAsync(client, "Board Beta Company");
        var stageA = await CreateOpportunityStageAsync(client, "Board A", 11);
        var stageB = await CreateOpportunityStageAsync(client, "Board B", 12);

        await client.PostAsJsonAsync("/api/v1/opportunities", new { title = "Board Deal One", companyId = companyA, stageId = stageA, ownerUserId = owner.Id, expectedValue = 100m, probability = 0.2m });
        await client.PostAsJsonAsync("/api/v1/opportunities", new { title = "Board Deal Two", companyId = companyA, stageId = stageA, ownerUserId = owner.Id, expectedValue = 200m, probability = 0.4m });
        var wonResp = await client.PostAsJsonAsync("/api/v1/opportunities", new { title = "Board Won Deal", companyId = companyB, stageId = stageB, expectedValue = 999m, probability = 0.9m });
        var wonId = Guid.Parse((await ReadJson(wonResp)).GetProperty("id").GetString()!);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/opportunities/{wonId}/mark-won", new { wonValue = 999m })).StatusCode);

        var resp = await client.GetAsync("/api/v1/opportunities/board");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        var columns = json.GetProperty("columns").EnumerateArray().ToList();
        var columnA = columns.Single(x => Guid.Parse(x.GetProperty("stageId").GetString()!) == stageA);
        var columnB = columns.Single(x => Guid.Parse(x.GetProperty("stageId").GetString()!) == stageB);

        Assert.Equal(2, columnA.GetProperty("metrics").GetProperty("count").GetInt32());
        Assert.Equal(300m, columnA.GetProperty("metrics").GetProperty("expectedValueTotal").GetDecimal());
        Assert.Equal(0.3m, columnA.GetProperty("metrics").GetProperty("averageProbability").GetDecimal());
        Assert.Equal(2, columnA.GetProperty("items").GetArrayLength());
        Assert.Equal("Board Alpha Company", columnA.GetProperty("items")[0].GetProperty("companyName").GetString());
        Assert.Equal(owner.Name, columnA.GetProperty("items")[0].GetProperty("ownerName").GetString());
        Assert.Equal(0, columnB.GetProperty("metrics").GetProperty("count").GetInt32());
    }

    [Fact]
    public async Task Opportunities_move_stage_creates_ordered_history_with_reason()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "History Company");
        var stageA = await CreateOpportunityStageAsync(client, "History A", 21);
        var stageB = await CreateOpportunityStageAsync(client, "History B", 22);
        var stageC = await CreateOpportunityStageAsync(client, "History C", 23);
        var id = await CreateOpportunityAsync(client, companyId, stageA, "History Deal");

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/opportunities/{id}/move-stage", new { stageId = stageB, reason = "Qualified" })).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var firstHistory = await db.OpportunityStageHistory.SingleAsync(x => x.OpportunityId == id);
            SetPrivateProperty(firstHistory, nameof(OpportunityStageHistory.ChangedAt), DateTime.UtcNow.AddMinutes(-10));
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/opportunities/{id}/move-stage", new { stageId = stageC, reason = "Proposal sent" })).StatusCode);

        var historyResp = await client.GetAsync($"/api/v1/opportunities/{id}/stage-history");

        Assert.Equal(HttpStatusCode.OK, historyResp.StatusCode);
        var history = (await ReadJson(historyResp)).EnumerateArray().ToList();
        Assert.Equal(2, history.Count);
        Assert.Equal(stageC, Guid.Parse(history[0].GetProperty("toStageId").GetString()!));
        Assert.Equal("Proposal sent", history[0].GetProperty("reason").GetString());
        Assert.Equal(stageB, Guid.Parse(history[0].GetProperty("fromStageId").GetString()!));
        Assert.Equal(stageB, Guid.Parse(history[1].GetProperty("toStageId").GetString()!));
        Assert.Equal("Qualified", history[1].GetProperty("reason").GetString());
    }

    [Fact]
    public async Task Opportunities_move_stage_blocks_same_inactive_and_missing_stage()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Blocked Stage Company");
        var stageA = await CreateOpportunityStageAsync(client, "Blocked A", 31);
        var stageB = await CreateOpportunityStageAsync(client, "Blocked B", 32);
        var id = await CreateOpportunityAsync(client, companyId, stageA, "Blocked Stage Deal");

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/v1/opportunities/{id}/move-stage", new { stageId = stageA })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/opportunity-stages/{stageB}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/v1/opportunities/{id}/move-stage", new { stageId = stageB })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/v1/opportunities/{id}/move-stage", new { stageId = Guid.NewGuid() })).StatusCode);
    }

    [Fact]
    public async Task Opportunities_rbac_allows_leitura_get_and_blocks_writes_and_stage_changes()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var companyId = await CreateCompanyAsync(adminClient, "Opportunity RBAC Company");
        var stageA = await CreateOpportunityStageAsync(adminClient, "RBAC A", 1);
        var stageB = await CreateOpportunityStageAsync(adminClient, "RBAC B", 2);
        var opportunityId = await CreateOpportunityAsync(adminClient, companyId, stageA, "RBAC Deal");

        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "pipeline-read@example.com", "Read123!test");
        await CreateUserAsync(factory.Services, AuthRoles.Comercial, "pipeline-comercial@example.com", "Comercial123!test");

        var readClient = factory.CreateClient();
        var readToken = await LoginAndGetToken(readClient, "pipeline-read@example.com", "Read123!test");
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", readToken);

        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync("/api/v1/opportunity-stages")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/opportunity-stages/{stageA}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync("/api/v1/opportunities")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync("/api/v1/opportunities/board")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/opportunities/{opportunityId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/opportunities/{opportunityId}/stage-history")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync("/api/v1/opportunities", new { title = "Blocked", companyId, stageId = stageA })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PutAsJsonAsync($"/api/v1/opportunities/{opportunityId}", new { title = "Blocked", companyId, stageId = stageA })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/move-stage", new { stageId = stageB })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/mark-won", new { wonValue = 1m })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/mark-lost", new { lossReasonId = Guid.NewGuid(), reason = "blocked" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync("/api/v1/opportunity-stages", new { name = "Blocked Stage", sortOrder = 9 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsync($"/api/v1/opportunity-stages/{stageA}/activate", null)).StatusCode);

        var comercialClient = factory.CreateClient();
        var comercialToken = await LoginAndGetToken(comercialClient, "pipeline-comercial@example.com", "Comercial123!test");
        comercialClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", comercialToken);

        Assert.Equal(HttpStatusCode.Forbidden, (await comercialClient.PostAsJsonAsync("/api/v1/opportunity-stages", new { name = "Comercial Stage", sortOrder = 10 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await comercialClient.PutAsJsonAsync($"/api/v1/opportunity-stages/{stageA}", new { name = "Comercial Stage", sortOrder = 10, isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await comercialClient.PostAsync($"/api/v1/opportunity-stages/{stageA}/activate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await comercialClient.PostAsync($"/api/v1/opportunity-stages/{stageA}/deactivate", null)).StatusCode);
    }

    [Fact]
    public async Task Opportunity_stages_reject_duplicate_order_and_reorder_sequentially()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var firstId = await CreateOpportunityStageAsync(client, "First stage", 1);
        var secondId = await CreateOpportunityStageAsync(client, "Second stage", 2);
        var thirdId = await CreateOpportunityStageAsync(client, "Third stage", 3);

        var duplicateCreate = await client.PostAsJsonAsync("/api/v1/opportunity-stages", new
        {
            name = "Duplicate",
            sortOrder = 2,
            isActive = true
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateCreate.StatusCode);

        var duplicateUpdate = await client.PutAsJsonAsync($"/api/v1/opportunity-stages/{thirdId}", new
        {
            name = "Third stage",
            sortOrder = 1,
            isActive = true
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateUpdate.StatusCode);

        var reorder = await client.PostAsJsonAsync("/api/v1/opportunity-stages/reorder", new
        {
            stageIds = new[] { thirdId, firstId, secondId }
        });

        Assert.Equal(HttpStatusCode.OK, reorder.StatusCode);
        var stages = (await ReadJson(reorder)).EnumerateArray().ToArray();
        Assert.Equal(new[] { thirdId, firstId, secondId }, stages.Select(x => Guid.Parse(x.GetProperty("id").GetString()!)));
        Assert.Equal(new[] { 1, 2, 3 }, stages.Select(x => x.GetProperty("sortOrder").GetInt32()));
    }

    [Fact]
    public async Task Opportunities_generate_audit_logs_for_transitions_and_stage_deactivation()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Request-Id", "opportunity-audit-req");

        var companyId = await CreateCompanyAsync(client, "Opportunity Audit Company");
        var stageA = await CreateOpportunityStageAsync(client, "Audit A", 1);
        var stageB = await CreateOpportunityStageAsync(client, "Audit B", 2);
        var moveId = await CreateOpportunityAsync(client, companyId, stageA, "Audit Move Deal");
        var wonId = await CreateOpportunityAsync(client, companyId, stageA, "Audit Won Deal");
        var lostId = await CreateOpportunityAsync(client, companyId, stageA, "Audit Lost Deal");

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/opportunities/{moveId}/move-stage", new { stageId = stageB })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/opportunities/{wonId}/mark-won", new { wonValue = 9000m })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/opportunities/{lostId}/mark-lost", new { lossReasonId = await CreateLossReasonAsync(client), reason = "lost" })).StatusCode);
        var detailResp = await client.GetAsync($"/api/v1/opportunity-stages/{stageB}");
        Assert.Equal(HttpStatusCode.OK, detailResp.StatusCode);
        Assert.Equal(stageB, Guid.Parse((await ReadJson(detailResp)).GetProperty("id").GetString()!));
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/opportunity-stages/{stageB}/deactivate", null)).StatusCode);
        var activateResp = await client.PostAsync($"/api/v1/opportunity-stages/{stageB}/activate", null);
        Assert.Equal(HttpStatusCode.OK, activateResp.StatusCode);
        Assert.True((await ReadJson(activateResp)).GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/opportunity-stages/{Guid.NewGuid()}")).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

        Assert.True(await db.AuditLogs.AsNoTracking()
            .AnyAsync(x => x.Action == AuditActions.OpportunityMoveStage && x.EntityId == moveId.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking()
            .AnyAsync(x => x.Action == AuditActions.OpportunityMarkWon && x.EntityId == wonId.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking()
            .AnyAsync(x => x.Action == AuditActions.OpportunityMarkLost && x.EntityId == lostId.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking()
            .AnyAsync(x => x.Action == AuditActions.OpportunityStageDeactivate && x.EntityId == stageB.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking()
            .AnyAsync(x => x.Action == AuditActions.OpportunityStageActivate && x.EntityId == stageB.ToString()));
    }

    [Fact]
    public async Task Lead_qualification_creates_company_contact_and_opportunity()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var stageId = await CreateOpportunityStageAsync(client, "Qualification Default", 1);
        var lead = BuildLead($"{Guid.NewGuid():N}@example.com", company: "Qualified Company");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            db.Leads.Add(lead);
            await db.SaveChangesAsync();
        }

        var resp = await client.PostAsJsonAsync($"/api/v1/admin/leads/{lead.Id}/qualify", new
        {
            company = new { },
            contact = new { },
            opportunity = new { title = "Qualified Deal", expectedValue = 1200m, probability = 0.5m }
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        var companyId = Guid.Parse(json.GetProperty("companyId").GetString()!);
        var contactId = Guid.Parse(json.GetProperty("contactId").GetString()!);
        var opportunityId = Guid.Parse(json.GetProperty("opportunityId").GetString()!);

        using var assertScope = factory.Services.CreateScope();
        var assertDb = assertScope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var savedLead = await assertDb.Leads.AsNoTracking().SingleAsync(x => x.Id == lead.Id);
        Assert.Equal(LeadStatus.Processed, savedLead.Status);
        Assert.Equal(companyId, savedLead.ConvertedCompanyId);
        Assert.Equal(contactId, savedLead.ConvertedContactId);
        Assert.Equal(opportunityId, savedLead.ConvertedOpportunityId);
        Assert.NotNull(savedLead.QualifiedAt);

        Assert.True(await assertDb.Companies.AnyAsync(x => x.Id == companyId && x.Name == "Qualified Company"));
        Assert.True(await assertDb.Contacts.AnyAsync(x => x.Id == contactId && x.CompanyId == companyId && x.Email == lead.Email.Value));
        Assert.True(await assertDb.Opportunities.AnyAsync(x => x.Id == opportunityId && x.CompanyId == companyId && x.PrimaryContactId == contactId && x.StageId == stageId));
    }

    [Fact]
    public async Task Lead_qualification_can_link_existing_company_and_contact()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Existing Qualification Company");
        var contactId = await CreateContactAsync(client, companyId, "Existing Qualification Contact");
        var stageId = await CreateOpportunityStageAsync(client, "Qualification Linked Stage", 1);
        var lead = BuildLead($"{Guid.NewGuid():N}@example.com", company: null);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            db.Leads.Add(lead);
            await db.SaveChangesAsync();
        }

        var resp = await client.PostAsJsonAsync($"/api/v1/admin/leads/{lead.Id}/qualify", new
        {
            company = new { companyId },
            contact = new { contactId },
            opportunity = new { title = "Linked Deal", stageId, probability = 0.7m }
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(companyId, Guid.Parse(json.GetProperty("companyId").GetString()!));
        Assert.Equal(contactId, Guid.Parse(json.GetProperty("contactId").GetString()!));
    }

    [Fact]
    public async Task Lead_qualification_blocks_discarded_and_already_qualified_leads()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        await CreateOpportunityStageAsync(client, "Qualification Block Stage", 1);
        var discarded = BuildLead($"{Guid.NewGuid():N}@example.com", LeadStatus.Discarded);
        var qualified = BuildLead($"{Guid.NewGuid():N}@example.com");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            db.Leads.AddRange(discarded, qualified);
            await db.SaveChangesAsync();
        }

        var payload = new
        {
            company = new { name = "Blocked Company" },
            contact = new { name = "Blocked Contact" },
            opportunity = new { title = "Blocked Deal" }
        };

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/v1/admin/leads/{discarded.Id}/qualify", payload)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/admin/leads/{qualified.Id}/qualify", payload)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/v1/admin/leads/{qualified.Id}/qualify", payload)).StatusCode);
    }

    [Fact]
    public async Task Lead_qualification_rolls_back_when_opportunity_stage_is_invalid()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var lead = BuildLead($"{Guid.NewGuid():N}@example.com", company: null);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            db.Leads.Add(lead);
            await db.SaveChangesAsync();
        }

        var resp = await client.PostAsJsonAsync($"/api/v1/admin/leads/{lead.Id}/qualify", new
        {
            company = new { name = "Rollback Company" },
            contact = new { name = "Rollback Contact" },
            opportunity = new { title = "Rollback Deal", stageId = Guid.NewGuid() }
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        using var assertScope = factory.Services.CreateScope();
        var assertDb = assertScope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var savedLead = await assertDb.Leads.AsNoTracking().SingleAsync(x => x.Id == lead.Id);
        Assert.Null(savedLead.ConvertedCompanyId);
        Assert.False(await assertDb.Companies.AnyAsync(x => x.Name == "Rollback Company"));
        Assert.False(await assertDb.Contacts.AnyAsync(x => x.Name == "Rollback Contact"));
        Assert.False(await assertDb.Opportunities.AnyAsync(x => x.Title == "Rollback Deal"));
    }

    [Fact]
    public async Task Lead_qualification_generates_audit_log_with_conversion_ids()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Request-Id", "lead-qualification-audit");

        await CreateOpportunityStageAsync(client, "Qualification Audit Stage", 1);
        var lead = BuildLead($"{Guid.NewGuid():N}@example.com", company: "Audit Qualification Company");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            db.Leads.Add(lead);
            await db.SaveChangesAsync();
        }

        var resp = await client.PostAsJsonAsync($"/api/v1/admin/leads/{lead.Id}/qualify", new
        {
            company = new { },
            contact = new { },
            opportunity = new { title = "Audit Qualification Deal" }
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        using var assertScope = factory.Services.CreateScope();
        var auditDb = assertScope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var log = await auditDb.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.Action == AuditActions.LeadQualify && x.EntityId == lead.Id.ToString());

        Assert.Equal("lead-qualification-audit", log.RequestId);
        Assert.False(string.IsNullOrWhiteSpace(log.TraceId));
        Assert.Contains("companyId", log.MetadataJson);
        Assert.Contains("contactId", log.MetadataJson);
        Assert.Contains("opportunityId", log.MetadataJson);
    }

    [Fact]
    public async Task Lead_qualification_rbac_allows_admin_and_comercial_and_blocks_leitura()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        await CreateOpportunityStageAsync(adminClient, "Qualification RBAC Stage", 1);

        await CreateUserAsync(factory.Services, AuthRoles.Comercial, "qualify-comercial@example.com", "Comercial123!test");
        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "qualify-read@example.com", "Read123!test");

        var adminLead = BuildLead($"{Guid.NewGuid():N}@example.com", company: "Admin Qualify Company");
        var comercialLead = BuildLead($"{Guid.NewGuid():N}@example.com", company: "Comercial Qualify Company");
        var readLead = BuildLead($"{Guid.NewGuid():N}@example.com", company: "Read Qualify Company");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            db.Leads.AddRange(adminLead, comercialLead, readLead);
            await db.SaveChangesAsync();
        }

        var payload = new
        {
            company = new { },
            contact = new { },
            opportunity = new { title = "RBAC Qualification Deal" }
        };

        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync($"/api/v1/admin/leads/{adminLead.Id}/qualify", payload)).StatusCode);

        var comercialClient = factory.CreateClient();
        var comercialToken = await LoginAndGetToken(comercialClient, "qualify-comercial@example.com", "Comercial123!test");
        comercialClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", comercialToken);
        Assert.Equal(HttpStatusCode.OK, (await comercialClient.PostAsJsonAsync($"/api/v1/admin/leads/{comercialLead.Id}/qualify", payload)).StatusCode);

        var readClient = factory.CreateClient();
        var readToken = await LoginAndGetToken(readClient, "qualify-read@example.com", "Read123!test");
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", readToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync($"/api/v1/admin/leads/{readLead.Id}/qualify", payload)).StatusCode);
    }

    [Fact]
    public async Task Activities_create_get_and_update()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Activity Lifecycle Company");

        var createResp = await client.PostAsJsonAsync("/api/v1/activities", new
        {
            type = "Call",
            subject = "Initial call",
            body = "Discussed needs",
            occurredAt = DateTime.UtcNow.AddHours(-1),
            dueAt = DateTime.UtcNow.AddDays(1),
            companyId
        });

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await ReadJson(createResp);
        var id = Guid.Parse(created.GetProperty("id").GetString()!);
        Assert.Equal("Open", created.GetProperty("status").GetString());

        var getResp = await client.GetAsync($"/api/v1/activities/{id}");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        var updateResp = await client.PutAsJsonAsync($"/api/v1/activities/{id}", new
        {
            type = "Meeting",
            subject = "Updated meeting",
            body = "Updated body",
            dueAt = DateTime.UtcNow.AddDays(2),
            companyId
        });

        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = await ReadJson(updateResp);
        Assert.Equal("Meeting", updated.GetProperty("type").GetString());
        Assert.Equal("Updated meeting", updated.GetProperty("subject").GetString());
    }

    [Fact]
    public async Task Activities_list_paginates_and_filters()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Activity List Company");

        await CreateActivityAsync(client, links: new { type = "Call", subject = "Alpha Call", dueAt = DateTime.UtcNow.AddDays(1), companyId });
        await CreateActivityAsync(client, links: new { type = "Call", subject = "Beta Call", dueAt = DateTime.UtcNow.AddDays(2), companyId });
        await CreateActivityAsync(client, links: new { type = "Email", subject = "Alpha Email", dueAt = DateTime.UtcNow.AddDays(3), companyId });

        var resp = await client.GetAsync("/api/v1/activities?type=Call&status=Open&page=1&pageSize=1&sortBy=subject&sortDir=desc");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);

        Assert.Equal(2, json.GetProperty("total").GetInt32());
        Assert.Equal(1, json.GetProperty("pageSize").GetInt32());
        Assert.Equal("Beta Call", json.GetProperty("items")[0].GetProperty("subject").GetString());
    }

    [Fact]
    public async Task Activities_filter_by_company_contact_opportunity_and_lead()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Activity Filter Company");
        var contactId = await CreateContactAsync(client, companyId, "Activity Filter Contact");
        var stageId = await CreateOpportunityStageAsync(client, "Activity Filter Stage", 1);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Activity Filter Opportunity");
        var lead = BuildLead($"{Guid.NewGuid():N}@example.com", company: "Activity Lead Company");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            db.Leads.Add(lead);
            await db.SaveChangesAsync();
        }

        var id = await CreateActivityAsync(client, links: new
        {
            type = "Task",
            subject = "Linked activity",
            companyId,
            contactId,
            opportunityId,
            leadId = lead.Id,
            dueAt = DateTime.UtcNow.AddDays(1)
        });

        var detail = await ReadJson(await client.GetAsync($"/api/v1/activities/{id}"));
        Assert.Equal(companyId, Guid.Parse(detail.GetProperty("companyId").GetString()!));
        Assert.Equal(contactId, Guid.Parse(detail.GetProperty("contactId").GetString()!));
        Assert.Equal(opportunityId, Guid.Parse(detail.GetProperty("opportunityId").GetString()!));
        Assert.Equal(lead.Id, Guid.Parse(detail.GetProperty("leadId").GetString()!));

        foreach (var query in new[]
        {
            $"companyId={companyId}",
            $"contactId={contactId}",
            $"opportunityId={opportunityId}",
            $"leadId={lead.Id}"
        })
        {
            var resp = await client.GetAsync($"/api/v1/activities?{query}");
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var json = await ReadJson(resp);
            Assert.Equal(1, json.GetProperty("total").GetInt32());
            Assert.Equal(id, Guid.Parse(json.GetProperty("items")[0].GetProperty("id").GetString()!));
        }
    }

    [Fact]
    public async Task Activities_complete_marks_done_and_blocks_second_completion()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var id = await CreateActivityAsync(client, "Complete activity");

        var completeResp = await client.PostAsync($"/api/v1/activities/{id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, completeResp.StatusCode);
        var completed = await ReadJson(completeResp);
        Assert.Equal("Done", completed.GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, completed.GetProperty("completedAt").ValueKind);

        var secondResp = await client.PostAsync($"/api/v1/activities/{id}/complete", null);
        Assert.Equal(HttpStatusCode.BadRequest, secondResp.StatusCode);
    }

    [Fact]
    public async Task Activities_generate_audit_logs_for_create_update_and_complete()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Request-Id", "activity-audit-req");

        var companyId = await CreateCompanyAsync(client, "Audited Activity Company");
        var id = await CreateActivityAsync(client, "Audited activity");
        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PutAsJsonAsync(
                $"/api/v1/activities/{id}",
                new
                {
                    type = "Note",
                    subject = "Audited activity updated",
                    dueAt = DateTime.UtcNow.AddDays(1),
                    companyId
                })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/activities/{id}/complete", null)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.ActivityCreate && x.EntityId == id.ToString() && x.RequestId == "activity-audit-req"));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.ActivityUpdate && x.EntityId == id.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.ActivityComplete && x.EntityId == id.ToString()));
    }

    [Fact]
    public async Task Activities_rbac_allows_leitura_get_and_blocks_writes()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var id = await CreateActivityAsync(adminClient, "RBAC activity");

        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "activities-read@example.com", "Read123!test");

        var readClient = factory.CreateClient();
        var readToken = await LoginAndGetToken(readClient, "activities-read@example.com", "Read123!test");
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", readToken);

        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync("/api/v1/activities")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/activities/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync("/api/v1/activities", new { type = "Call", subject = "Blocked" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PutAsJsonAsync($"/api/v1/activities/{id}", new { type = "Call", subject = "Blocked" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsync($"/api/v1/activities/{id}/complete", null)).StatusCode);
    }

    [Fact]
    public async Task Activities_my_agenda_filters_orders_and_scopes_to_authenticated_user()
    {
        var timeZone = ResolveDeterministicAgendaTimeZone(DateTime.UtcNow);
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var ownerA = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "agenda-a@example.com", "Comercial123!test");
        var ownerB = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "agenda-b@example.com", "Comercial123!test");
        var companyId = await CreateCompanyAsync(adminClient, "Agenda Company");

        var overdueId = await CreateActivityAsync(adminClient, links: new
        {
            type = "Call",
            subject = "Agenda overdue",
            companyId,
            ownerUserId = ownerA.Id,
            dueAt = DateTime.UtcNow.AddDays(-1)
        });
        await CreateActivityAsync(adminClient, links: new
        {
            type = "Meeting",
            subject = "Agenda today",
            companyId,
            ownerUserId = ownerA.Id,
            dueAt = DateTime.UtcNow.AddHours(2)
        });
        await CreateActivityAsync(adminClient, links: new
        {
            type = "Task",
            subject = "Agenda upcoming",
            companyId,
            ownerUserId = ownerA.Id,
            dueAt = DateTime.UtcNow.AddDays(2)
        });
        var doneId = await CreateActivityAsync(adminClient, links: new
        {
            type = "Email",
            subject = "Agenda done",
            companyId,
            ownerUserId = ownerA.Id,
            dueAt = DateTime.UtcNow.AddDays(-2)
        });
        await CreateActivityAsync(adminClient, links: new
        {
            type = "Call",
            subject = "Other owner overdue",
            companyId,
            ownerUserId = ownerB.Id,
            dueAt = DateTime.UtcNow.AddDays(-1)
        });
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsync($"/api/v1/activities/{doneId}/complete", null)).StatusCode);

        var agendaClient = factory.CreateClient();
        var ownerToken = await LoginAndGetToken(agendaClient, "agenda-a@example.com", "Comercial123!test");
        agendaClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);

        var overdue = await ReadJson(await agendaClient.GetAsync($"/api/v1/activities/my-agenda?filter=overdue&timeZone={AgendaTimeZoneQuery(timeZone)}"));
        Assert.Equal(1, overdue.GetProperty("total").GetInt32());
        Assert.Equal(overdueId, Guid.Parse(overdue.GetProperty("items")[0].GetProperty("id").GetString()!));
        Assert.True(overdue.GetProperty("items")[0].GetProperty("isOverdue").GetBoolean());

        var today = await ReadJson(await agendaClient.GetAsync($"/api/v1/activities/my-agenda?filter=today&timeZone={AgendaTimeZoneQuery(timeZone)}"));
        Assert.Equal(1, today.GetProperty("total").GetInt32());
        Assert.True(today.GetProperty("items")[0].GetProperty("isDueToday").GetBoolean());

        var upcoming = await ReadJson(await agendaClient.GetAsync($"/api/v1/activities/my-agenda?filter=upcoming&timeZone={AgendaTimeZoneQuery(timeZone)}"));
        Assert.Equal(2, upcoming.GetProperty("total").GetInt32());
        Assert.Equal("Agenda today", upcoming.GetProperty("items")[0].GetProperty("subject").GetString());

        var done = await ReadJson(await agendaClient.GetAsync($"/api/v1/activities/my-agenda?filter=done&timeZone={AgendaTimeZoneQuery(timeZone)}"));
        Assert.Equal(1, done.GetProperty("total").GetInt32());
        Assert.Equal(doneId, Guid.Parse(done.GetProperty("items")[0].GetProperty("id").GetString()!));

        var all = await ReadJson(await agendaClient.GetAsync($"/api/v1/activities/my-agenda?filter=all&page=1&pageSize=2&timeZone={AgendaTimeZoneQuery(timeZone)}"));
        Assert.Equal(4, all.GetProperty("total").GetInt32());
        Assert.Equal(2, all.GetProperty("pageSize").GetInt32());
        Assert.Equal("Agenda overdue", all.GetProperty("items")[0].GetProperty("subject").GetString());

        var adminAll = await ReadJson(await adminClient.GetAsync("/api/v1/activities/my-agenda?filter=all"));
        Assert.Equal(5, adminAll.GetProperty("total").GetInt32());

        var adminOwner = await ReadJson(await adminClient.GetAsync(
            $"/api/v1/activities/my-agenda?filter=all&ownerId={ownerA.Id}&timeZone=America%2FSao_Paulo"));
        Assert.Equal(4, adminOwner.GetProperty("total").GetInt32());
        Assert.All(
            adminOwner.GetProperty("items").EnumerateArray(),
            item =>
            {
                Assert.Equal(ownerA.Id, Guid.Parse(item.GetProperty("ownerUserId").GetString()!));
                Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("ownerName").GetString()));
            });
    }

    [Fact]
    public async Task Activity_reminder_job_generates_notifications_once_and_mark_read_scopes_by_user()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var ownerA = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "notify-a@example.com", "Comercial123!test");
        var ownerB = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "notify-b@example.com", "Comercial123!test");
        var activityId = await CreateActivityAsync(adminClient, links: new
        {
            type = "Task",
            subject = "Reminder overdue",
            ownerUserId = ownerA.Id,
            dueAt = DateTime.UtcNow.AddDays(-1)
        });

        using (var scope = factory.Services.CreateScope())
        {
            var reminders = scope.ServiceProvider.GetRequiredService<IActivityReminderService>();
            Assert.Equal(1, await reminders.GenerateOverdueActivityRemindersAsync(DateTime.UtcNow, CancellationToken.None));
            Assert.Equal(0, await reminders.GenerateOverdueActivityRemindersAsync(DateTime.UtcNow, CancellationToken.None));
        }

        var ownerClient = factory.CreateClient();
        var ownerToken = await LoginAndGetToken(ownerClient, "notify-a@example.com", "Comercial123!test");
        ownerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);

        var notifications = await ReadJson(await ownerClient.GetAsync("/api/v1/notifications?isRead=false"));
        Assert.Equal(1, notifications.GetProperty("total").GetInt32());
        var notification = notifications.GetProperty("items")[0];
        var notificationId = Guid.Parse(notification.GetProperty("id").GetString()!);
        Assert.Equal("ActivityOverdue", notification.GetProperty("type").GetString());
        Assert.Equal(activityId, Guid.Parse(notification.GetProperty("relatedEntityId").GetString()!));
        Assert.False(notification.GetProperty("isRead").GetBoolean());

        var otherClient = factory.CreateClient();
        var otherToken = await LoginAndGetToken(otherClient, "notify-b@example.com", "Comercial123!test");
        otherClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", otherToken);
        var otherNotifications = await ReadJson(await otherClient.GetAsync("/api/v1/notifications"));
        Assert.Equal(0, otherNotifications.GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.PostAsync($"/api/v1/notifications/{notificationId}/mark-read", null)).StatusCode);

        var markRead = await ownerClient.PostAsync($"/api/v1/notifications/{notificationId}/mark-read", null);
        Assert.Equal(HttpStatusCode.OK, markRead.StatusCode);
        var marked = await ReadJson(markRead);
        Assert.True(marked.GetProperty("isRead").GetBoolean());
        Assert.NotEqual(JsonValueKind.Null, marked.GetProperty("readAt").ValueKind);
    }

    [Fact]
    public async Task Service_catalog_create_get_and_update()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createResp = await client.PostAsJsonAsync("/api/v1/service-catalog", new
        {
            code = " dev-sprint ",
            name = "Development Sprint",
            category = "Software",
            description = ".NET delivery sprint",
            defaultUnit = "Hour",
            tags = "dotnet,backend"
        });

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await ReadJson(createResp);
        var id = Guid.Parse(created.GetProperty("id").GetString()!);
        Assert.Equal("DEV-SPRINT", created.GetProperty("code").GetString());
        Assert.True(created.GetProperty("isActive").GetBoolean());

        var getResp = await client.GetAsync($"/api/v1/service-catalog/{id}");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        var updateResp = await client.PutAsJsonAsync($"/api/v1/service-catalog/{id}", new
        {
            code = "BI-START",
            name = "BI Starter",
            category = "DataBI",
            description = "Power BI starter package",
            defaultUnit = "Fixed",
            tags = "bi,powerbi"
        });

        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = await ReadJson(updateResp);
        Assert.Equal("BI-START", updated.GetProperty("code").GetString());
        Assert.Equal("DataBI", updated.GetProperty("category").GetString());
        Assert.Equal("Fixed", updated.GetProperty("defaultUnit").GetString());
    }

    [Fact]
    public async Task Service_catalog_list_paginates_and_filters()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        await CreateServiceCatalogItemAsync(client, "DEV-SPRINT-A", "Development Alpha", "Software", "Hour", "dotnet,api");
        await CreateServiceCatalogItemAsync(client, "DEV-SPRINT-B", "Development Beta", "Software", "Hour", "backend");
        await CreateServiceCatalogItemAsync(client, "BI-START-A", "BI Alpha", "DataBI", "Fixed", "powerbi");

        var resp = await client.GetAsync("/api/v1/service-catalog?category=Software&isActive=true&page=1&pageSize=1&sortBy=name&sortDir=desc");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);

        Assert.Equal(2, json.GetProperty("total").GetInt32());
        Assert.Equal(1, json.GetProperty("pageSize").GetInt32());
        Assert.Equal("Development Beta", json.GetProperty("items")[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task Service_catalog_filters_by_category_is_active_and_query()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var softwareId = await CreateServiceCatalogItemAsync(client, "DEV-QUERY", "Query Software", "Software", "Hour", "custom-dev");
        var dataId = await CreateServiceCatalogItemAsync(client, "BI-QUERY", "Query BI", "DataBI", "Fixed", "analytics");
        await CreateServiceCatalogItemAsync(client, "AUTO-QUERY", "Automation Query", "Automation", "Fixed", "rpa");

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/service-catalog/{dataId}/deactivate", null)).StatusCode);

        var categoryResp = await client.GetAsync("/api/v1/service-catalog?category=Software");
        var categoryJson = await ReadJson(categoryResp);
        Assert.Equal(1, categoryJson.GetProperty("total").GetInt32());
        Assert.Equal(softwareId, Guid.Parse(categoryJson.GetProperty("items")[0].GetProperty("id").GetString()!));

        var inactiveResp = await client.GetAsync("/api/v1/service-catalog?isActive=false");
        var inactiveJson = await ReadJson(inactiveResp);
        Assert.Equal(1, inactiveJson.GetProperty("total").GetInt32());
        Assert.Equal(dataId, Guid.Parse(inactiveJson.GetProperty("items")[0].GetProperty("id").GetString()!));

        var queryResp = await client.GetAsync("/api/v1/service-catalog?query=analytics");
        var queryJson = await ReadJson(queryResp);
        Assert.Equal(1, queryJson.GetProperty("total").GetInt32());
        Assert.Equal(dataId, Guid.Parse(queryJson.GetProperty("items")[0].GetProperty("id").GetString()!));
    }

    [Fact]
    public async Task Service_catalog_deactivate_marks_inactive()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var id = await CreateServiceCatalogItemAsync(client, "DEACTIVATE-ITEM", "Deactivate Item");

        var resp = await client.PostAsync($"/api/v1/service-catalog/{id}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.False(json.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Service_catalog_generates_audit_logs_for_create_update_and_deactivate()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Request-Id", "service-catalog-audit-req");

        var id = await CreateServiceCatalogItemAsync(client, "AUDIT-SERVICE", "Audited Service");
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/v1/service-catalog/{id}", new
        {
            code = "AUDIT-SERVICE-UPD",
            name = "Audited Service Updated",
            category = "Automation",
            defaultUnit = "Fixed"
        })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/service-catalog/{id}/deactivate", null)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.ServiceCatalogCreate && x.EntityId == id.ToString() && x.RequestId == "service-catalog-audit-req"));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.ServiceCatalogUpdate && x.EntityId == id.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.ServiceCatalogDeactivate && x.EntityId == id.ToString()));
    }

    [Fact]
    public async Task Service_catalog_rbac_allows_leitura_get_and_blocks_writes()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var id = await CreateServiceCatalogItemAsync(adminClient, "RBAC-SERVICE", "RBAC Service");

        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "service-catalog-read@example.com", "Read123!test");

        var readClient = factory.CreateClient();
        var readToken = await LoginAndGetToken(readClient, "service-catalog-read@example.com", "Read123!test");
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", readToken);

        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync("/api/v1/service-catalog")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/service-catalog/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync("/api/v1/service-catalog", new { code = "BLOCKED", name = "Blocked", category = "Software", defaultUnit = "Hour" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PutAsJsonAsync($"/api/v1/service-catalog/{id}", new { code = "BLOCKED", name = "Blocked", category = "Software", defaultUnit = "Hour" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsync($"/api/v1/service-catalog/{id}/deactivate", null)).StatusCode);
    }

    [Fact]
    public async Task Labor_roles_create_get_update_and_deactivate()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createResp = await client.PostAsJsonAsync("/api/v1/labor-roles", new
        {
            name = "Dev .NET Pleno",
            level = "Pleno",
            description = "Backend .NET delivery"
        });

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await ReadJson(createResp);
        var id = Guid.Parse(created.GetProperty("id").GetString()!);
        Assert.True(created.GetProperty("isActive").GetBoolean());

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/labor-roles/{id}")).StatusCode);

        var updateResp = await client.PutAsJsonAsync($"/api/v1/labor-roles/{id}", new
        {
            name = "Dev .NET Senior",
            level = "Senior",
            description = "Senior backend .NET delivery"
        });

        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = await ReadJson(updateResp);
        Assert.Equal("Dev .NET Senior", updated.GetProperty("name").GetString());
        Assert.Equal("Senior", updated.GetProperty("level").GetString());

        var deactivateResp = await client.PostAsync($"/api/v1/labor-roles/{id}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, deactivateResp.StatusCode);
        var deactivated = await ReadJson(deactivateResp);
        Assert.False(deactivated.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Labor_roles_list_paginates_and_filters()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        await CreateLaborRoleAsync(client, "Data Analyst", "Pleno");
        var biId = await CreateLaborRoleAsync(client, "BI Specialist", "Senior");
        await CreateLaborRoleAsync(client, "Automation Engineer", "Junior");

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/labor-roles/{biId}/deactivate", null)).StatusCode);

        var queryResp = await client.GetAsync("/api/v1/labor-roles?query=Data&page=1&pageSize=10&sortBy=name&sortDir=asc");
        Assert.Equal(HttpStatusCode.OK, queryResp.StatusCode);
        var queryJson = await ReadJson(queryResp);
        Assert.Equal(1, queryJson.GetProperty("total").GetInt32());
        Assert.Equal("Data Analyst", queryJson.GetProperty("items")[0].GetProperty("name").GetString());

        var inactiveResp = await client.GetAsync("/api/v1/labor-roles?isActive=false");
        Assert.Equal(HttpStatusCode.OK, inactiveResp.StatusCode);
        var inactiveJson = await ReadJson(inactiveResp);
        Assert.Equal(1, inactiveJson.GetProperty("total").GetInt32());
        Assert.Equal(biId, Guid.Parse(inactiveJson.GetProperty("items")[0].GetProperty("id").GetString()!));
    }

    [Fact]
    public async Task Rate_card_create_get_update_delete_and_filters_by_validity()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var roleId = await CreateLaborRoleAsync(client, "Rate Card Dev", "Pleno");
        var rateId = await CreateRateCardRateAsync(
            client,
            roleId,
            hourlyRate: 180m,
            validFrom: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            validTo: new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc));

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/rate-card/{rateId}")).StatusCode);

        var reprice = await client.PutAsJsonAsync($"/api/v1/rate-card/{rateId}", new
        {
            laborRoleId = roleId,
            hourlyRate = 190m,
            currency = "brl",
            validFrom = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            validTo = new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc),
            notes = "Updated rate"
        });

        Assert.Equal(HttpStatusCode.BadRequest, reprice.StatusCode);
        Assert.Contains("o valor/hora", (await ReadJson(reprice)).GetProperty("message").GetString());

        var annotate = await client.PutAsJsonAsync($"/api/v1/rate-card/{rateId}", new
        {
            laborRoleId = roleId,
            hourlyRate = 180m,
            currency = "brl",
            validFrom = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            validTo = new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc),
            notes = "Tabela do primeiro semestre"
        });

        Assert.Equal(HttpStatusCode.OK, annotate.StatusCode);
        var updated = await ReadJson(annotate);
        Assert.Equal(180m, updated.GetProperty("hourlyRate").GetDecimal());
        Assert.Equal("BRL", updated.GetProperty("currency").GetString());
        Assert.Equal("Tabela do primeiro semestre", updated.GetProperty("notes").GetString());

        var listResp = await client.GetAsync($"/api/v1/rate-card?laborRoleId={roleId}&currency=BRL&referenceDate=2026-03-01T00:00:00Z");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await ReadJson(listResp);
        Assert.Equal(1, listJson.GetProperty("total").GetInt32());
        Assert.Equal(rateId, Guid.Parse(listJson.GetProperty("items")[0].GetProperty("id").GetString()!));

        var refused = await client.DeleteAsync($"/api/v1/rate-card/{rateId}");
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("ja entrou em vigor", (await ReadJson(refused)).GetProperty("message").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/rate-card/{rateId}")).StatusCode);

        var scheduledId = await CreateRateCardRateAsync(
            client,
            roleId,
            hourlyRate: 210m,
            validFrom: DateTime.UtcNow.AddYears(5));

        var scheduledUpdate = await client.PutAsJsonAsync($"/api/v1/rate-card/{scheduledId}", new
        {
            laborRoleId = roleId,
            hourlyRate = 230m,
            currency = "BRL",
            validFrom = DateTime.UtcNow.AddYears(5)
        });

        Assert.Equal(HttpStatusCode.OK, scheduledUpdate.StatusCode);
        Assert.Equal(230m, (await ReadJson(scheduledUpdate)).GetProperty("hourlyRate").GetDecimal());

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/rate-card/{scheduledId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/rate-card/{scheduledId}")).StatusCode);
    }

    [Fact]
    public async Task Rate_card_current_returns_valid_rate_for_reference_date()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var roleId = await CreateLaborRoleAsync(client, "Current Rate Role", "Pleno");
        await CreateRateCardRateAsync(
            client,
            roleId,
            hourlyRate: 120m,
            validFrom: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            validTo: new DateTime(2026, 3, 31, 0, 0, 0, DateTimeKind.Utc));
        await CreateRateCardRateAsync(
            client,
            roleId,
            hourlyRate: 150m,
            validFrom: new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc));

        var resp = await client.GetAsync($"/api/v1/rate-card/current?laborRoleId={roleId}&referenceDate=2026-05-10T00:00:00Z");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(150m, json.GetProperty("hourlyRate").GetDecimal());
    }

    [Fact]
    public async Task Rate_card_blocks_invalid_validity_and_overlaps()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var roleId = await CreateLaborRoleAsync(client, "Overlap Rate Role", "Pleno");

        var invalidResp = await client.PostAsJsonAsync("/api/v1/rate-card", new
        {
            laborRoleId = roleId,
            hourlyRate = 100m,
            currency = "BRL",
            validFrom = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc),
            validTo = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc)
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidResp.StatusCode);

        await CreateRateCardRateAsync(
            client,
            roleId,
            hourlyRate: 110m,
            validFrom: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            validTo: new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc));

        var overlapResp = await client.PostAsJsonAsync("/api/v1/rate-card", new
        {
            laborRoleId = roleId,
            hourlyRate = 120m,
            currency = "BRL",
            validFrom = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            validTo = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc)
        });
        Assert.Equal(HttpStatusCode.BadRequest, overlapResp.StatusCode);
    }

    [Fact]
    public async Task Rate_card_and_labor_roles_generate_audit_logs()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Request-Id", "rate-card-audit-req");

        var roleId = await CreateLaborRoleAsync(client, "Audit Labor Role", "Pleno");
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/v1/labor-roles/{roleId}", new { name = "Audit Labor Role Updated", level = "Senior" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/labor-roles/{roleId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/labor-roles/{roleId}/activate", null)).StatusCode);

        var scheduledFrom = DateTime.UtcNow.AddYears(5);
        var rateId = await CreateRateCardRateAsync(client, roleId, hourlyRate: 210m, validFrom: scheduledFrom);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/v1/rate-card/{rateId}", new
        {
            laborRoleId = roleId,
            hourlyRate = 220m,
            currency = "BRL",
            validFrom = scheduledFrom
        })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/rate-card/{rateId}")).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.LaborRoleCreate && x.EntityId == roleId.ToString() && x.RequestId == "rate-card-audit-req"));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.LaborRoleUpdate && x.EntityId == roleId.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.LaborRoleDeactivate && x.EntityId == roleId.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.LaborRoleActivate && x.EntityId == roleId.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.RateCardCreate && x.EntityId == rateId.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.RateCardUpdate && x.EntityId == rateId.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.RateCardDelete && x.EntityId == rateId.ToString()));
    }

    [Fact]
    public async Task Rate_card_rbac_allows_leitura_get_and_blocks_writes()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var roleId = await CreateLaborRoleAsync(adminClient, "RBAC Labor Role", "Pleno");
        var rateId = await CreateRateCardRateAsync(adminClient, roleId, hourlyRate: 180m);

        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "rate-card-read@example.com", "Read123!test");

        var readClient = factory.CreateClient();
        var readToken = await LoginAndGetToken(readClient, "rate-card-read@example.com", "Read123!test");
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", readToken);

        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync("/api/v1/labor-roles")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/labor-roles/{roleId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync("/api/v1/rate-card")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/rate-card/{rateId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/rate-card/current?laborRoleId={roleId}&referenceDate=2026-01-10T00:00:00Z")).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync("/api/v1/labor-roles", new { name = "Blocked" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PutAsJsonAsync($"/api/v1/labor-roles/{roleId}", new { name = "Blocked" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsync($"/api/v1/labor-roles/{roleId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync("/api/v1/rate-card", new { laborRoleId = roleId, hourlyRate = 1m, validFrom = DateTime.UtcNow })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PutAsJsonAsync($"/api/v1/rate-card/{rateId}", new { laborRoleId = roleId, hourlyRate = 1m, validFrom = DateTime.UtcNow })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.DeleteAsync($"/api/v1/rate-card/{rateId}")).StatusCode);
    }

    [Fact]
    public async Task Estimates_create_draft_and_calculate_totals()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Estimate Company");
        var stageId = await CreateOpportunityStageAsync(client, "Estimate Stage", 10);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Estimate Opportunity");
        var roleId = await CreateLaborRoleAsync(client, "Estimate Dev", "Senior");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 200m);

        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/estimates", new
        {
            notes = "Pricing model: TotalPrice equals TotalCost.",
            lines = new[]
            {
                new { laborRoleId = roleId, description = "Build API", hours = 12.5m }
            },
            assumptions = new[] { "API credentials are available." },
            outOfScope = new[] { "Cloud subscription costs." }
        });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(opportunityId, Guid.Parse(json.GetProperty("opportunityId").GetString()!));
        Assert.Equal(1, json.GetProperty("version").GetInt32());
        Assert.Equal("Draft", json.GetProperty("status").GetString());
        Assert.Equal(12.5m, json.GetProperty("totalHours").GetDecimal());
        Assert.Equal(2500m, json.GetProperty("totalCost").GetDecimal());
        Assert.Equal(2500m, json.GetProperty("totalPrice").GetDecimal());
        Assert.Equal(200m, json.GetProperty("lines")[0].GetProperty("hourlyRateSnapshot").GetDecimal());
        Assert.Equal(2500m, json.GetProperty("lines")[0].GetProperty("lineTotal").GetDecimal());
        Assert.Single(json.GetProperty("assumptions").EnumerateArray());
        Assert.Single(json.GetProperty("outOfScope").EnumerateArray());
    }

    [Fact]
    public async Task Estimates_update_draft_and_block_update_after_approve()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Estimate Update Company");
        var stageId = await CreateOpportunityStageAsync(client, "Estimate Update Stage", 11);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Estimate Update Opportunity");
        var roleId = await CreateLaborRoleAsync(client, "Estimate Update Dev", "Pleno");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 150m);
        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId);

        var updateResp = await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}", new
        {
            notes = "Updated estimate",
            lines = new[]
            {
                new { laborRoleId = roleId, description = "Updated scope", hours = 20m }
            },
            assumptions = new[] { "Updated assumption" },
            outOfScope = new[] { "Updated out of scope" }
        });

        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = await ReadJson(updateResp);
        Assert.Equal(20m, updated.GetProperty("totalHours").GetDecimal());
        Assert.Equal(3000m, updated.GetProperty("totalCost").GetDecimal());

        var approveResp = await client.PostAsync($"/api/v1/estimates/{estimateId}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approveResp.StatusCode);
        var approved = await ReadJson(approveResp);
        Assert.Equal("Approved", approved.GetProperty("status").GetString());

        var blockedResp = await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}", new
        {
            notes = "Blocked",
            lines = new[] { new { laborRoleId = roleId, hours = 1m } },
            assumptions = Array.Empty<string>(),
            outOfScope = Array.Empty<string>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, blockedResp.StatusCode);
    }

    [Fact]
    public async Task Estimates_clone_creates_new_draft_version()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Estimate Clone Company");
        var stageId = await CreateOpportunityStageAsync(client, "Estimate Clone Stage", 12);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Estimate Clone Opportunity");
        var roleId = await CreateLaborRoleAsync(client, "Estimate Clone Dev", "Senior");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 175m);
        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId, hours: 8m, notes: "Clone source");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/estimates/{estimateId}/approve", null)).StatusCode);

        var cloneResp = await client.PostAsync($"/api/v1/estimates/{estimateId}/clone", null);

        Assert.Equal(HttpStatusCode.OK, cloneResp.StatusCode);
        var clone = await ReadJson(cloneResp);
        Assert.NotEqual(estimateId, Guid.Parse(clone.GetProperty("id").GetString()!));
        Assert.Equal(2, clone.GetProperty("version").GetInt32());
        Assert.Equal("Draft", clone.GetProperty("status").GetString());
        Assert.Equal("Clone source", clone.GetProperty("notes").GetString());
        Assert.Equal(1400m, clone.GetProperty("totalCost").GetDecimal());
    }

    [Fact]
    public async Task Estimates_rate_snapshot_is_preserved_after_rate_card_update()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Estimate Snapshot Company");
        var stageId = await CreateOpportunityStageAsync(client, "Estimate Snapshot Stage", 13);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Estimate Snapshot Opportunity");
        var roleId = await CreateLaborRoleAsync(client, "Estimate Snapshot Dev", "Senior");
        var rateId = await CreateRateCardRateAsync(client, roleId, hourlyRate: 100m);
        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId, hours: 5m);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(
            $"/api/v1/rate-card/{rateId}/close",
            new { validTo = DateTime.UtcNow })).StatusCode);

        await CreateRateCardRateAsync(client, roleId, hourlyRate: 300m, validFrom: DateTime.UtcNow.AddDays(1));

        var estimateResp = await client.GetAsync($"/api/v1/estimates/{estimateId}");

        Assert.Equal(HttpStatusCode.OK, estimateResp.StatusCode);
        var estimate = await ReadJson(estimateResp);
        Assert.Equal(100m, estimate.GetProperty("lines")[0].GetProperty("hourlyRateSnapshot").GetDecimal());
        Assert.Equal(500m, estimate.GetProperty("totalCost").GetDecimal());
    }

    [Fact]
    public async Task Estimates_list_filters_by_opportunity_and_status()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Estimate List Company");
        var stageId = await CreateOpportunityStageAsync(client, "Estimate List Stage", 14);
        var firstOpportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Estimate List One");
        var secondOpportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Estimate List Two");
        var roleId = await CreateLaborRoleAsync(client, "Estimate List Dev", "Senior");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 160m);
        var firstEstimateId = await CreateEstimateAsync(client, firstOpportunityId, roleId);
        await CreateEstimateAsync(client, firstOpportunityId, roleId);
        var secondEstimateId = await CreateEstimateAsync(client, secondOpportunityId, roleId);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/estimates/{secondEstimateId}/approve", null)).StatusCode);

        var resp = await client.GetAsync($"/api/v1/estimates?opportunityId={firstOpportunityId}&status=Draft&page=1&pageSize=1&sortBy=version&sortDir=asc");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(2, json.GetProperty("total").GetInt32());
        Assert.Equal(1, json.GetProperty("pageSize").GetInt32());
        Assert.Equal(firstEstimateId, Guid.Parse(json.GetProperty("items")[0].GetProperty("id").GetString()!));
    }

    [Fact]
    public async Task Estimates_generate_audit_logs_for_update_approve_and_clone()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Request-Id", "estimate-audit-req");

        var companyId = await CreateCompanyAsync(client, "Estimate Audit Company");
        var stageId = await CreateOpportunityStageAsync(client, "Estimate Audit Stage", 15);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Estimate Audit Opportunity");
        var roleId = await CreateLaborRoleAsync(client, "Estimate Audit Dev", "Senior");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 180m);
        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId);

        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}", new
        {
            notes = "Audit update",
            lines = new[] { new { laborRoleId = roleId, hours = 4m } },
            assumptions = new[] { "Audit assumption" },
            outOfScope = new[] { "Audit out of scope" }
        })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/estimates/{estimateId}/approve", null)).StatusCode);
        var cloneResp = await client.PostAsync($"/api/v1/estimates/{estimateId}/clone", null);
        Assert.Equal(HttpStatusCode.OK, cloneResp.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.EstimateUpdate && x.EntityId == estimateId.ToString() && x.RequestId == "estimate-audit-req"));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.EstimateApprove && x.EntityId == estimateId.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.EstimateClone && x.RequestId == "estimate-audit-req"));
    }

    [Fact]
    public async Task Estimates_rbac_allows_leitura_get_and_blocks_writes()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var companyId = await CreateCompanyAsync(adminClient, "Estimate RBAC Company");
        var stageId = await CreateOpportunityStageAsync(adminClient, "Estimate RBAC Stage", 16);
        var opportunityId = await CreateOpportunityAsync(adminClient, companyId, stageId, "Estimate RBAC Opportunity");
        var roleId = await CreateLaborRoleAsync(adminClient, "Estimate RBAC Dev", "Senior");
        await CreateRateCardRateAsync(adminClient, roleId, hourlyRate: 170m);
        var estimateId = await CreateEstimateAsync(adminClient, opportunityId, roleId);

        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "estimate-read@example.com", "Read123!test");

        var readClient = factory.CreateClient();
        var readToken = await LoginAndGetToken(readClient, "estimate-read@example.com", "Read123!test");
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", readToken);

        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync("/api/v1/estimates")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/estimates/{estimateId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/estimates", new { lines = new[] { new { laborRoleId = roleId, hours = 1m } } })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PutAsJsonAsync($"/api/v1/estimates/{estimateId}", new { lines = new[] { new { laborRoleId = roleId, hours = 1m } } })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsync($"/api/v1/estimates/{estimateId}/approve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsync($"/api/v1/estimates/{estimateId}/clone", null)).StatusCode);
    }

    [Fact]
    public async Task Proposals_create_manual_draft_and_calculate_totals()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Proposal Company");
        var stageId = await CreateOpportunityStageAsync(client, "Proposal Stage", 17);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Proposal Opportunity");
        var catalogId = await CreateServiceCatalogItemAsync(client, $"PROP-{Guid.NewGuid():N}", "Proposal Service");

        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/proposals", new
        {
            validUntil = DateTime.UtcNow.AddDays(30),
            notes = "Manual proposal",
            items = new[]
            {
                new { serviceCatalogItemId = (Guid?)catalogId, title = "Discovery", description = "Workshops", quantity = 2m, unitPrice = 300m },
                new { serviceCatalogItemId = (Guid?)null, title = "Delivery", description = "Build", quantity = 3m, unitPrice = 500m }
            },
            sections = new[]
            {
                new { title = "Premissas", content = "Ambiente disponível.", sortOrder = 1, isActive = true },
                new { title = "Riscos internos", content = "Não exibir.", sortOrder = 2, isActive = false }
            }
        });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(opportunityId, Guid.Parse(json.GetProperty("opportunityId").GetString()!));
        Assert.Equal(1, json.GetProperty("version").GetInt32());
        Assert.Equal("Draft", json.GetProperty("status").GetString());
        Assert.Equal(2100m, json.GetProperty("total").GetDecimal());
        var itemTotals = json.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("total").GetDecimal()).OrderBy(x => x).ToArray();
        Assert.Equal(new[] { 600m, 1500m }, itemTotals);
        Assert.Contains(json.GetProperty("items").EnumerateArray(), item =>
            item.GetProperty("serviceCatalogItemId").ValueKind == JsonValueKind.String &&
            Guid.Parse(item.GetProperty("serviceCatalogItemId").GetString()!) == catalogId);
        Assert.Equal(2, json.GetProperty("sections").GetArrayLength());
        Assert.Equal("Premissas", json.GetProperty("sections")[0].GetProperty("title").GetString());

        var document = WebUtility.HtmlDecode(
            await client.GetStringAsync($"/api/v1/proposals/{json.GetProperty("id").GetString()}/document.html"));
        Assert.Contains("Premissas", document);
        Assert.Contains("Ambiente disponível.", document);
        Assert.DoesNotContain("Riscos internos", document);
    }

    [Fact]
    public async Task Proposals_create_from_estimate_and_version_by_opportunity()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Proposal Estimate Company");
        var stageId = await CreateOpportunityStageAsync(client, "Proposal Estimate Stage", 18);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Proposal Estimate Opportunity");
        var roleId = await CreateLaborRoleAsync(client, "Proposal Estimate Dev", "Senior");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 250m);

        var primeira = await CreateProposalAsync(client, opportunityId);
        (await client.PostAsJsonAsync($"/api/v1/proposals/{primeira}/send", new { sendEmail = false }))
            .EnsureSuccessStatusCode();
        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId, hours: 4m, notes: "Estimate notes");

        var resp = await client.PostAsJsonAsync("/api/v1/proposals/from-estimate", new { estimateId });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(2, json.GetProperty("version").GetInt32());
        Assert.Equal("Draft", json.GetProperty("status").GetString());
        Assert.Equal("Estimate notes", json.GetProperty("notes").GetString());
        Assert.Equal(1000m, json.GetProperty("total").GetDecimal());
        Assert.Equal(4m, json.GetProperty("items")[0].GetProperty("quantity").GetDecimal());
        Assert.Equal(250m, json.GetProperty("items")[0].GetProperty("unitPrice").GetDecimal());
    }

    [Fact]
    public async Task Proposals_update_only_draft_and_lifecycle_transitions()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Proposal Lifecycle Company");
        var stageId = await CreateOpportunityStageAsync(client, "Proposal Lifecycle Stage", 19);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Proposal Lifecycle Opportunity");
        var proposalId = await CreateProposalAsync(client, opportunityId);

        var updateResp = await client.PutAsJsonAsync($"/api/v1/proposals/{proposalId}", new
        {
            notes = "Updated proposal",
            items = new[] { new { title = "Updated item", quantity = 5m, unitPrice = 100m } }
        });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        Assert.Equal(500m, (await ReadJson(updateResp)).GetProperty("total").GetDecimal());

        var sendResp = await client.PostAsync($"/api/v1/proposals/{proposalId}/send", null);
        Assert.Equal(HttpStatusCode.OK, sendResp.StatusCode);
        var sent = await ReadJson(sendResp);
        Assert.Equal("Sent", sent.GetProperty("status").GetString());
        Assert.True(sent.GetProperty("sentAt").ValueKind == JsonValueKind.String);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"/api/v1/proposals/{proposalId}", new { items = new[] { new { title = "Blocked", quantity = 1m, unitPrice = 1m } } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"/api/v1/proposals/{proposalId}/send", null)).StatusCode);

        var acceptResp = await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null);
        Assert.Equal(HttpStatusCode.OK, acceptResp.StatusCode);
        Assert.Equal("Accepted", (await ReadJson(acceptResp)).GetProperty("status").GetString());
        var wonOpportunity = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}"));
        Assert.Equal("Won", wonOpportunity.GetProperty("status").GetString());
        Assert.Equal(500m, wonOpportunity.GetProperty("expectedValue").GetDecimal());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/reject", new { reason = "late" })).StatusCode);
    }

    [Fact]
    public async Task Proposals_reject_requires_reason_and_marks_rejected()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Proposal Reject Company");
        var stageId = await CreateOpportunityStageAsync(client, "Proposal Reject Stage", 20);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Proposal Reject Opportunity");
        var proposalId = await CreateProposalAsync(client, opportunityId);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/reject", new { reason = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{proposalId}/send", null)).StatusCode);

        var rejectResp = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/reject", new { reason = "Budget unavailable" });

        Assert.Equal(HttpStatusCode.OK, rejectResp.StatusCode);
        var rejected = await ReadJson(rejectResp);
        Assert.Equal("Rejected", rejected.GetProperty("status").GetString());
        Assert.Equal("Budget unavailable", rejected.GetProperty("rejectedReason").GetString());
        Assert.True(rejected.GetProperty("rejectedAt").ValueKind == JsonValueKind.String);
        var openOpportunity = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}"));
        Assert.Equal("Open", openOpportunity.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null)).StatusCode);
    }

    [Fact]
    public async Task Proposals_reject_can_optionally_mark_opportunity_lost()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Proposal Lost Company");
        var stageId = await CreateOpportunityStageAsync(client, "Proposal Lost Stage", 23);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Proposal Lost Opportunity");
        var proposalId = await CreateProposalAsync(client, opportunityId);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{proposalId}/send", null)).StatusCode);

        var rejectLossReasonId = await CreateLossReasonAsync(client);
        var rejectResp = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/reject", new { reason = "No budget", markOpportunityAsLost = true, lossReasonId = rejectLossReasonId });

        Assert.Equal(HttpStatusCode.OK, rejectResp.StatusCode);
        var rejected = await ReadJson(rejectResp);
        Assert.Equal("Rejected", rejected.GetProperty("status").GetString());

        var opportunity = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}"));
        Assert.Equal("Lost", opportunity.GetProperty("status").GetString());
        Assert.Equal("No budget", opportunity.GetProperty("lostReason").GetString());

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.ProposalReject && x.EntityId == proposalId.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.OpportunityMarkLost && x.EntityId == opportunityId.ToString()));
    }

    [Fact]
    public async Task Proposals_accept_is_transactional_when_opportunity_cannot_be_won()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Proposal Transaction Company");
        var stageId = await CreateOpportunityStageAsync(client, "Proposal Transaction Stage", 24);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Proposal Transaction Opportunity");
        var proposalId = await CreateProposalAsync(client, opportunityId);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{proposalId}/send", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/mark-lost", new { lossReasonId = await CreateLossReasonAsync(client), reason = "Closed elsewhere" })).StatusCode);

        var acceptResp = await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null);

        Assert.Equal(HttpStatusCode.BadRequest, acceptResp.StatusCode);
        var proposal = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));
        Assert.Equal("Sent", proposal.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, proposal.GetProperty("acceptedAt").ValueKind);
    }

    [Fact]
    public async Task Proposals_list_filters_and_generate_audit_logs()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Request-Id", "proposal-audit-req");

        var companyId = await CreateCompanyAsync(client, "Proposal List Company");
        var stageId = await CreateOpportunityStageAsync(client, "Proposal List Stage", 21);
        var firstOpportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Proposal List One");
        var secondOpportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Proposal List Two");
        var thirdOpportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Proposal List Three");

        var firstProposalId = await CreateProposalAsync(client, firstOpportunityId, title: "First");
        await CreateProposalAsync(client, thirdOpportunityId, title: "Second");
        var sentProposalId = await CreateProposalAsync(client, secondOpportunityId, title: "Sent");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{sentProposalId}/send", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{sentProposalId}/accept", null)).StatusCode);

        var resp = await client.GetAsync("/api/v1/proposals?status=Draft&page=1&pageSize=1&sortBy=version&sortDir=asc");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(2, json.GetProperty("total").GetInt32());
        Assert.Equal(1, json.GetProperty("items").GetArrayLength());

        var doNegocio = await ReadJson(await client.GetAsync(
            $"/api/v1/proposals?opportunityId={firstOpportunityId}&status=Draft&page=1&pageSize=10"));
        Assert.Equal(1, doNegocio.GetProperty("total").GetInt32());
        Assert.Equal(firstProposalId, Guid.Parse(doNegocio.GetProperty("items")[0].GetProperty("id").GetString()!));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.ProposalCreate && x.RequestId == "proposal-audit-req"));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.ProposalSend && x.EntityId == sentProposalId.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.ProposalAccept && x.EntityId == sentProposalId.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.OpportunityMarkWon && x.EntityId == secondOpportunityId.ToString()));
    }

    [Fact]
    public async Task Proposal_email_uses_pdf_attachment_and_audits_only_recipient_count()
    {
        byte[]? attachment = null;
        string? fileName = null;
        var email = new Mock<IEmailSender>();
        email.Setup(x => x.SendProposalAsync(
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<byte[]>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyCollection<string>, string, string, byte[], string, CancellationToken>(
                (_, _, _, bytes, name, _) =>
                {
                    attachment = bytes;
                    fileName = name;
                })
            .Returns(Task.CompletedTask);

        var factory = CreateFactory(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton(email.Object);
        });
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Proposal Email Company");
        var stageId = await CreateOpportunityStageAsync(client, "Proposal Email Stage", 25);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Proposal Email Opportunity");
        var proposalId = await CreateProposalAsync(client, opportunityId);

        var response = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new
        {
            sendEmail = true,
            recipients = new[] { "controlled-recipient@example.com" }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(attachment);
        Assert.NotEmpty(attachment);
        Assert.StartsWith("proposta-comercial-v", fileName);
        Assert.EndsWith(".pdf", fileName);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var audit = await db.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.Action == AuditActions.ProposalSend && x.EntityId == proposalId.ToString());
        Assert.Contains("recipientCount", audit.MetadataJson ?? string.Empty);
        Assert.DoesNotContain("controlled-recipient@example.com", audit.MetadataJson ?? string.Empty);
        Assert.True(await db.AttachmentMetadata.AsNoTracking()
            .AnyAsync(x => x.EntityType == "Proposal" && x.EntityId == proposalId && x.ContentType == "application/pdf"));
        Assert.True(await db.AttachmentMetadata.AsNoTracking()
            .AnyAsync(x => x.EntityType == "Opportunity" && x.EntityId == opportunityId && x.ContentType == "application/pdf"));
        Assert.True(await db.TimelineEvents.AsNoTracking()
            .AnyAsync(x => x.OpportunityId == opportunityId && x.Type == "Proposal" && x.Channel == "Email"));
    }

    [Fact]
    public async Task Proposal_pdf_download_archives_attachment_and_opportunity_timeline_event()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Proposal PDF Archive Company");
        var stageId = await CreateOpportunityStageAsync(client, "Proposal PDF Archive Stage", 26);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Proposal PDF Archive Opportunity");
        var proposalId = await CreateProposalAsync(client, opportunityId);

        var response = await client.GetAsync($"/api/v1/proposals/{proposalId}/document.pdf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await response.Content.ReadAsByteArrayAsync());

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.True(await db.AttachmentMetadata.AsNoTracking()
            .AnyAsync(x => x.EntityType == "Proposal" && x.EntityId == proposalId && x.ContentType == "application/pdf"));
        Assert.True(await db.AttachmentMetadata.AsNoTracking()
            .AnyAsync(x => x.EntityType == "Opportunity" && x.EntityId == opportunityId && x.ContentType == "application/pdf"));
        Assert.True(await db.TimelineEvents.AsNoTracking()
            .AnyAsync(x => x.OpportunityId == opportunityId && x.Type == "Proposal" && x.AttachmentId != null));
    }

    [Fact]
    public async Task Proposals_rbac_allows_leitura_get_and_blocks_writes()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var companyId = await CreateCompanyAsync(adminClient, "Proposal RBAC Company");
        var stageId = await CreateOpportunityStageAsync(adminClient, "Proposal RBAC Stage", 22);
        var opportunityId = await CreateOpportunityAsync(adminClient, companyId, stageId, "Proposal RBAC Opportunity");
        var proposalId = await CreateProposalAsync(adminClient, opportunityId);

        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "proposal-read@example.com", "Read123!test");

        var readClient = factory.CreateClient();
        var readToken = await LoginAndGetToken(readClient, "proposal-read@example.com", "Read123!test");
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", readToken);

        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync("/api/v1/proposals")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/proposals/{proposalId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/proposals", new { items = new[] { new { title = "Blocked", quantity = 1m, unitPrice = 1m } } })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync("/api/v1/proposals/from-estimate", new { estimateId = Guid.NewGuid() })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PutAsJsonAsync($"/api/v1/proposals/{proposalId}", new { items = new[] { new { title = "Blocked", quantity = 1m, unitPrice = 1m } } })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsync($"/api/v1/proposals/{proposalId}/send", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsync($"/api/v1/proposals/{proposalId}/accept", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/reject", new { reason = "blocked" })).StatusCode);
    }

    [Fact]
    public async Task Commercial_pricing_calculates_estimate_and_preserves_snapshot_in_proposal()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Pricing Company");
        var stageId = await CreateOpportunityStageAsync(client, "Pricing Stage", 25);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Pricing Opportunity");
        var roleId = await CreateLaborRoleAsync(client, "Pricing Consultant", "Senior");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 100m);

        var estimateResp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/estimates", new
        {
            currency = "BRL",

            markupPercent = 25m,
            discountAmount = 50m,
            adjustmentAmount = 25m,
            lines = new[] { new { laborRoleId = roleId, description = "Pricing work", hours = 10m } }
        });

        Assert.Equal(HttpStatusCode.Created, estimateResp.StatusCode);
        var estimate = await ReadJson(estimateResp);
        var estimateId = Guid.Parse(estimate.GetProperty("id").GetString()!);
        Assert.Equal(1000m, estimate.GetProperty("totalCost").GetDecimal());
        Assert.Equal(25m, estimate.GetProperty("markupPercent").GetDecimal());
        Assert.Equal(1250m, estimate.GetProperty("grossPrice").GetDecimal());
        Assert.Equal(50m, estimate.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(25m, estimate.GetProperty("adjustmentAmount").GetDecimal());
        Assert.Equal(1225m, estimate.GetProperty("finalPrice").GetDecimal());
        Assert.Equal(1225m, estimate.GetProperty("totalPrice").GetDecimal());

        var proposalResp = await client.PostAsJsonAsync("/api/v1/proposals/from-estimate", new { estimateId });

        Assert.Equal(HttpStatusCode.Created, proposalResp.StatusCode);
        var proposal = await ReadJson(proposalResp);
        Assert.Equal("BRL", proposal.GetProperty("currency").GetString());
        Assert.Equal(1000m, proposal.GetProperty("totalCost").GetDecimal());
        Assert.Equal(25m, proposal.GetProperty("markupPercent").GetDecimal());
        Assert.Equal(1250m, proposal.GetProperty("grossPrice").GetDecimal());
        Assert.Equal(50m, proposal.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(25m, proposal.GetProperty("adjustmentAmount").GetDecimal());
        Assert.Equal(1225m, proposal.GetProperty("finalPrice").GetDecimal());
        Assert.Equal(1225m, proposal.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task Pricing_templates_crud_audit_and_rbac()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Request-Id", "pricing-template-audit");

        var createResp = await client.PostAsJsonAsync("/api/v1/pricing-templates", new
        {
            name = "Consulting Default",
            description = "Default commercial policy",
            currency = "BRL",
            defaultMarkupPercent = 30m,
            defaultDiscountAmount = 100m,
            defaultAdjustmentAmount = 50m
        });

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await ReadJson(createResp);
        var id = Guid.Parse(created.GetProperty("id").GetString()!);
        Assert.True(created.GetProperty("isActive").GetBoolean());
        Assert.Equal(30m, created.GetProperty("defaultMarkupPercent").GetDecimal());

        var list = await ReadJson(await client.GetAsync("/api/v1/pricing-templates?query=Consulting&isActive=true"));
        Assert.Equal(1, list.GetProperty("total").GetInt32());

        var updateResp = await client.PutAsJsonAsync($"/api/v1/pricing-templates/{id}", new
        {
            name = "Consulting Updated",
            currency = "USD",
            defaultMarkupPercent = 40m
        });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        Assert.Equal("USD", (await ReadJson(updateResp)).GetProperty("currency").GetString());

        var deactivateResp = await client.PostAsync($"/api/v1/pricing-templates/{id}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, deactivateResp.StatusCode);
        Assert.False((await ReadJson(deactivateResp)).GetProperty("isActive").GetBoolean());

        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "pricing-template-read@example.com", "Read123!test");
        var readClient = factory.CreateClient();
        var readToken = await LoginAndGetToken(readClient, "pricing-template-read@example.com", "Read123!test");
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", readToken);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync("/api/v1/pricing-templates")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/pricing-templates/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync("/api/v1/pricing-templates", new { name = "Blocked" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PutAsJsonAsync($"/api/v1/pricing-templates/{id}", new { name = "Blocked" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsync($"/api/v1/pricing-templates/{id}/deactivate", null)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.PricingTemplateCreate && x.EntityId == id.ToString() && x.RequestId == "pricing-template-audit"));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.PricingTemplateUpdate && x.EntityId == id.ToString()));
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.PricingTemplateDeactivate && x.EntityId == id.ToString()));
    }

    [Fact]
    public async Task Crm_overview_returns_main_aggregations_and_respects_filters_and_soft_delete()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "crm-owner@example.com", "Comercial123!test");
        var otherOwner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "crm-other@example.com", "Comercial123!test");
        var now = DateTime.UtcNow;
        var from = now.AddDays(-2);
        var to = now.AddDays(2);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

            var lead = BuildLead("crm-open@example.com", LeadStatus.Created, now.AddHours(-1));
            lead.AssignOwner(owner.Id);
            var processed = BuildLead("crm-processed@example.com", LeadStatus.Processed, now.AddHours(-1));
            processed.AssignOwner(owner.Id);
            var discarded = BuildLead("crm-discarded@example.com", LeadStatus.Discarded, now.AddHours(-1));
            discarded.AssignOwner(owner.Id);
            var deleted = BuildLead("crm-deleted@example.com", LeadStatus.Created, now.AddHours(-1));
            deleted.AssignOwner(owner.Id);
            deleted.SoftDelete();
            var other = BuildLead("crm-other-owner@example.com", LeadStatus.Created, now.AddHours(-1));
            other.AssignOwner(otherOwner.Id);

            db.Leads.AddRange(lead, processed, discarded, deleted, other);
            await db.SaveChangesAsync();
        }

        var companyId = await CreateCompanyAsync(client, "CRM Overview Company");
        var stageId = await CreateOpportunityStageAsync(client, "CRM Overview Stage", 30);
        var openOpportunityResp = await client.PostAsJsonAsync("/api/v1/opportunities", new
        {
            title = "CRM Overview Open",
            companyId,
            ownerUserId = owner.Id,
            stageId,
            expectedValue = 2500m,
            probability = 0.5m
        });
        openOpportunityResp.EnsureSuccessStatusCode();
        var openOpportunityId = Guid.Parse((await ReadJson(openOpportunityResp)).GetProperty("id").GetString()!);

        var wonOpportunityResp = await client.PostAsJsonAsync("/api/v1/opportunities", new
        {
            title = "CRM Overview Won",
            companyId,
            ownerUserId = owner.Id,
            stageId,
            expectedValue = 1000m
        });
        wonOpportunityResp.EnsureSuccessStatusCode();
        var wonOpportunityId = Guid.Parse((await ReadJson(wonOpportunityResp)).GetProperty("id").GetString()!);

        var roleId = await CreateLaborRoleAsync(client, "CRM Overview Dev", "Senior");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 200m);
        var estimateId = await CreateEstimateAsync(client, openOpportunityId, roleId);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/estimates/{estimateId}/approve", null)).StatusCode);
        var proposalId = await CreateProposalAsync(client, wonOpportunityId);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{proposalId}/send", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null)).StatusCode);
        await CreateActivityAsync(client, "CRM Overview Activity", new
        {
            type = "Task",
            subject = "CRM Overview Activity",
            ownerUserId = owner.Id,
            dueAt = now.AddDays(-1)
        });

        var resp = await client.GetAsync($"/api/v1/crm/overview?from={Uri.EscapeDataString(from.ToString("O"))}&to={Uri.EscapeDataString(to.ToString("O"))}&ownerId={owner.Id}");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(owner.Id, Guid.Parse(json.GetProperty("ownerId").GetString()!));
        Assert.Equal(3, json.GetProperty("leads").GetProperty("total").GetInt32());
        Assert.Equal(1, json.GetProperty("leads").GetProperty("pendingOpen").GetInt32());
        Assert.Equal(1, json.GetProperty("leads").GetProperty("processedInPeriod").GetInt32());
        Assert.Equal(1, json.GetProperty("leads").GetProperty("discardedInPeriod").GetInt32());
        Assert.Equal(1, json.GetProperty("opportunities").GetProperty("totalOpen").GetInt32());
        Assert.Equal(2500m, json.GetProperty("opportunities").GetProperty("openValueTotal").GetDecimal());
        Assert.Equal(1, json.GetProperty("opportunities").GetProperty("wonInPeriod").GetInt32());
        Assert.Equal(1, json.GetProperty("activities").GetProperty("overdue").GetInt32());
        Assert.Equal(1, json.GetProperty("estimates").GetProperty("approvedInPeriod").GetInt32());
        Assert.Equal(1, json.GetProperty("proposals").GetProperty("acceptedInPeriod").GetInt32());
    }

    [Fact]
    public async Task Crm_my_work_returns_authenticated_user_work_and_enforces_rbac()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "crm-my-work@example.com", "Comercial123!test");
        var otherOwner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "crm-other-my-work@example.com", "Comercial123!test");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var lead = BuildLead("crm-my-work-lead@example.com", LeadStatus.Created);
            lead.AssignOwner(owner.Id);
            db.Leads.Add(lead);
            await db.SaveChangesAsync();
        }

        var companyId = await CreateCompanyAsync(adminClient, "CRM My Work Company");
        var stageId = await CreateOpportunityStageAsync(adminClient, "CRM My Work Stage", 31);
        var opportunityResp = await adminClient.PostAsJsonAsync("/api/v1/opportunities", new
        {
            title = "CRM My Work Opportunity",
            companyId,
            ownerUserId = owner.Id,
            stageId,
            expectedValue = 900m
        });
        opportunityResp.EnsureSuccessStatusCode();
        var opportunityId = Guid.Parse((await ReadJson(opportunityResp)).GetProperty("id").GetString()!);
        var roleId = await CreateLaborRoleAsync(adminClient, "CRM My Work Dev", "Senior");
        await CreateRateCardRateAsync(adminClient, roleId, hourlyRate: 100m);
        await CreateEstimateAsync(adminClient, opportunityId, roleId);
        var proposalId = await CreateProposalAsync(adminClient, opportunityId);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsync($"/api/v1/proposals/{proposalId}/send", null)).StatusCode);
        await CreateActivityAsync(adminClient, "CRM My Work Activity", new
        {
            type = "Task",
            subject = "CRM My Work Activity",
            ownerUserId = owner.Id,
            dueAt = DateTime.UtcNow
        });

        var ownerClient = factory.CreateClient();
        var ownerToken = await LoginAndGetToken(ownerClient, "crm-my-work@example.com", "Comercial123!test");
        ownerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);

        var resp = await ownerClient.GetAsync("/api/v1/crm/my-work");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(owner.Id, Guid.Parse(json.GetProperty("ownerId").GetString()!));
        Assert.Equal(1, json.GetProperty("assignedLeads").GetProperty("pendingActive").GetInt32());
        Assert.Equal(1, json.GetProperty("assignedOpportunities").GetProperty("open").GetInt32());
        Assert.Equal(900m, json.GetProperty("assignedOpportunities").GetProperty("openValue").GetDecimal());
        Assert.Equal(1, json.GetProperty("myActivities").GetProperty("open").GetInt32());
        Assert.Equal(1, json.GetProperty("myProposals").GetProperty("sentAwaitingReturn").GetInt32());
        Assert.Equal(1, json.GetProperty("myEstimates").GetProperty("drafts").GetInt32());

        var forbiddenResp = await ownerClient.GetAsync($"/api/v1/crm/my-work?ownerId={otherOwner.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);

        var readUser = await CreateUserAsync(factory.Services, AuthRoles.Leitura, "crm-read@example.com", "Read123!test");
        var readClient = factory.CreateClient();
        var readToken = await LoginAndGetToken(readClient, "crm-read@example.com", "Read123!test");
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", readToken);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync("/api/v1/crm/overview")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync("/api/v1/crm/my-work")).StatusCode);
        Assert.NotEqual(Guid.Empty, readUser.Id);

        var noTokenClient = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await noTokenClient.GetAsync("/api/v1/crm/overview")).StatusCode);
    }

    [Fact]
    public async Task Timeline_ordena_pagina_filtra_e_nao_vaza_dado_tecnico()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var now = DateTime.UtcNow;
        Guid leadId;
        Guid otherLeadId;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var actor = await db.Users.SingleAsync(x => x.Email == "admin@example.com");

            var lead = BuildLead("timeline-lead@example.com");
            var otherLead = BuildLead("timeline-other@example.com");
            db.Leads.AddRange(lead, otherLead);
            await db.SaveChangesAsync();
            leadId = lead.Id;
            otherLeadId = otherLead.Id;

            db.TimelineEvents.AddRange(
                TimelineEvent.Create(TimelineEntityTypes.Lead, lead.Id, TimelineEventTypes.LeadCreated,
                    "Lead criado", occurredAt: now.AddHours(-4), actorUserId: actor.Id, leadId: lead.Id),
                TimelineEvent.Create(TimelineEntityTypes.Lead, lead.Id, TimelineEventTypes.ActivityCreated,
                    "Atividade registrada: Timeline follow-up", occurredAt: now.AddHours(-3),
                    actorUserId: actor.Id, leadId: lead.Id),
                TimelineEvent.Create(TimelineEntityTypes.Lead, lead.Id, TimelineEventTypes.ActivityCompleted,
                    "Atividade concluida: Timeline follow-up", occurredAt: now.AddHours(-2),
                    actorUserId: actor.Id, leadId: lead.Id),
                TimelineEvent.Create(TimelineEntityTypes.Lead, lead.Id, TimelineEventTypes.LeadAssigned,
                    "Responsavel do lead alterado", occurredAt: now.AddHours(-1),
                    actorUserId: actor.Id, leadId: lead.Id),

                TimelineEvent.Create(TimelineEntityTypes.Lead, otherLead.Id, TimelineEventTypes.LeadCreated,
                    "Lead criado", occurredAt: now, actorUserId: actor.Id, leadId: otherLead.Id));

            await db.SaveChangesAsync();
        }

        var resp = await client.GetAsync($"/api/v1/timeline?entityType=Lead&entityId={leadId}&page=1&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(4, json.GetProperty("total").GetInt32());
        Assert.Equal(1, json.GetProperty("page").GetInt32());
        Assert.Equal(2, json.GetProperty("pageSize").GetInt32());

        var items = json.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal("LeadAssigned", items[0].GetProperty("eventType").GetString());
        Assert.Equal("ActivityCompleted", items[1].GetProperty("eventType").GetString());
        Assert.Equal(leadId, Guid.Parse(items[0].GetProperty("entityId").GetString()!));
        Assert.DoesNotContain(otherLeadId.ToString(), json.ToString(), StringComparison.OrdinalIgnoreCase);

        var page2 = await ReadJson(await client.GetAsync($"/api/v1/timeline?entityType=Lead&entityId={leadId}&page=2&pageSize=3"));
        Assert.Equal(4, page2.GetProperty("total").GetInt32());
        Assert.Single(page2.GetProperty("items").EnumerateArray());
        Assert.Equal("LeadCreated", page2.GetProperty("items")[0].GetProperty("eventType").GetString());

        var filtered = await ReadJson(await client.GetAsync(
            $"/api/v1/timeline?entityType=Lead&entityId={leadId}&eventType=ActivityCompleted"));
        Assert.Equal(1, filtered.GetProperty("total").GetInt32());

        var window = await ReadJson(await client.GetAsync(
            $"/api/v1/timeline?entityType=Lead&entityId={leadId}&from={Uri.EscapeDataString(now.AddHours(-2).AddMinutes(-1).ToString("O"))}"));
        Assert.Equal(2, window.GetProperty("total").GetInt32());

        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(
            $"/api/v1/timeline?entityType=Lead&entityId={leadId}" +
            $"&from={Uri.EscapeDataString(now.ToString("O"))}&to={Uri.EscapeDataString(now.AddDays(-1).ToString("O"))}")).StatusCode);
    }

    [Fact]
    public async Task Opportunity_timeline_events_can_be_created_listed_and_filtered()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Timeline Event Company");
        var stageId = await CreateOpportunityStageAsync(client, "Timeline Event Stage", 27);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Timeline Event Opportunity");

        var createResp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/timeline-events", new
        {
            type = "Meeting",
            channel = "Meeting",
            title = "Reuniao de alinhamento",
            description = "Ata curta da reuniao comercial.",
            occurredAt = DateTime.UtcNow.AddMinutes(-5)
        });

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await ReadJson(createResp);
        Assert.Equal("Meeting", created.GetProperty("type").GetString());
        Assert.Equal("Meeting", created.GetProperty("channel").GetString());

        var listResp = await client.GetAsync($"/api/v1/timeline?entityType=Opportunity&entityId={opportunityId}&eventType=Meeting&channel=Meeting");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var list = await ReadJson(listResp);
        Assert.Contains(list.GetProperty("items").EnumerateArray(), x =>
            x.GetProperty("eventType").GetString() == "Meeting" &&
            x.GetProperty("channel").GetString() == "Meeting");

        var companyTimeline = await ReadJson(await client.GetAsync(
            $"/api/v1/timeline?entityType=Company&entityId={companyId}"));
        Assert.Contains(companyTimeline.GetProperty("items").EnumerateArray(), x =>
            x.GetProperty("eventType").GetString() == "Meeting");

        var companyOnly = await ReadJson(await client.GetAsync(
            $"/api/v1/timeline?entityType=Company&entityId={companyId}&includeRelated=false"));
        Assert.DoesNotContain(companyOnly.GetProperty("items").EnumerateArray(), x =>
            x.GetProperty("eventType").GetString() == "Meeting");

        var duplicateResp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/timeline-events", new
        {
            type = "Meeting",
            channel = "Meeting",
            title = "Reuniao de alinhamento",
            description = "Ata curta da reuniao comercial.",
            occurredAt = DateTime.UtcNow.AddMinutes(-5)
        });
        Assert.Equal(HttpStatusCode.Created, duplicateResp.StatusCode);
    }

    [Fact]
    public async Task Timeline_nao_duplica_o_mesmo_fato_reprocessado()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));

        var companyId = await CreateCompanyAsync(client, "Empresa idempotente");

        using (var scope = factory.Services.CreateScope())
        {
            var writer = scope.ServiceProvider
                .GetRequiredService<BeTre.Leads.Application.Modules.Timeline.Contracts.ITimelineWriter>();

            var fact = new BeTre.Leads.Application.Modules.Timeline.Dtos.TimelineAppendRequest(
                TimelineEntityTypes.Company,
                companyId,
                TimelineEventTypes.Meeting,
                "Reuniao reprocessada",
                CompanyId: companyId,
                SourceEventId: $"teste-idempotencia:{companyId}");

            await writer.RecordAsync(fact, CancellationToken.None);
            await writer.RecordAsync(fact, CancellationToken.None);
            await writer.RecordAsync(fact, CancellationToken.None);
        }

        var timeline = await ReadJson(await client.GetAsync(
            $"/api/v1/timeline?entityType=Company&entityId={companyId}&eventType=Meeting"));

        Assert.Equal(1, timeline.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Timeline_recusa_registro_manual_de_fato_que_o_sistema_constata()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));

        var companyId = await CreateCompanyAsync(client, "Empresa catalogo");
        var stageId = await CreateOpportunityStageAsync(client, "Etapa catalogo", 33);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio catalogo");

        foreach (var type in new[] { "OpportunityWon", "LeadConverted", "InventadoAgora" })
        {
            var response = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/timeline-events", new
            {
                type,
                title = "Tentativa de registro manual"
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [Fact]
    public async Task Timeline_supports_all_entity_types_and_enforces_rbac()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var ids = new Dictionary<string, Guid>
        {
            ["Lead"] = Guid.NewGuid(),
            ["Company"] = Guid.NewGuid(),
            ["Contact"] = Guid.NewGuid(),
            ["Opportunity"] = Guid.NewGuid(),
            ["Estimate"] = Guid.NewGuid(),
            ["Proposal"] = Guid.NewGuid()
        };

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var actor = await db.Users.SingleAsync(x => x.Email == "admin@example.com");
            db.TimelineEvents.AddRange(
                TimelineEvent.Create(TimelineEntityTypes.Lead, ids["Lead"], TimelineEventTypes.LeadCreated, "Lead criado", actorUserId: actor.Id),
                TimelineEvent.Create(TimelineEntityTypes.Company, ids["Company"], TimelineEventTypes.CompanyCreated, "Empresa criada", actorUserId: actor.Id),
                TimelineEvent.Create(TimelineEntityTypes.Contact, ids["Contact"], TimelineEventTypes.ContactCreated, "Contato criado", actorUserId: actor.Id),
                TimelineEvent.Create(TimelineEntityTypes.Opportunity, ids["Opportunity"], TimelineEventTypes.OpportunityCreated, "Oportunidade criada", actorUserId: actor.Id),
                TimelineEvent.Create(TimelineEntityTypes.Estimate, ids["Estimate"], TimelineEventTypes.EstimateApproved, "Estimativa aprovada", actorUserId: actor.Id),
                TimelineEvent.Create(TimelineEntityTypes.Proposal, ids["Proposal"], TimelineEventTypes.ProposalSent, "Proposta enviada", actorUserId: actor.Id));
            await db.SaveChangesAsync();
        }

        foreach (var pair in ids)
        {
            var resp = await adminClient.GetAsync($"/api/v1/timeline?entityType={pair.Key}&entityId={pair.Value}");
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var json = await ReadJson(resp);
            Assert.Equal(1, json.GetProperty("total").GetInt32());
            Assert.Equal(pair.Key, json.GetProperty("items")[0].GetProperty("entityType").GetString());
        }

        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "timeline-read@example.com", "Read123!test");
        var readClient = factory.CreateClient();
        var readToken = await LoginAndGetToken(readClient, "timeline-read@example.com", "Read123!test");
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", readToken);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/timeline?entityType=Lead&entityId={ids["Lead"]}")).StatusCode);

        var anonymousClient = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymousClient.GetAsync($"/api/v1/timeline?entityType=Lead&entityId={ids["Lead"]}")).StatusCode);
    }

    [Fact]
    public async Task Users_admin_can_create_update_list_filter_and_audit_changes()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Request-Id", "users-admin-audit");

        var createResp = await client.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Commercial User",
            email = "commercial-users@example.com",
            roles = new[] { AuthRoles.Comercial }
        });

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await ReadJson(createResp);
        var userId = Guid.Parse(created.GetProperty("id").GetString()!);
        Assert.Equal("Commercial User", created.GetProperty("name").GetString());
        Assert.Equal("commercial-users@example.com", created.GetProperty("email").GetString());
        Assert.True(created.GetProperty("isActive").GetBoolean());
        Assert.Contains(AuthRoles.Comercial, created.GetProperty("roles").EnumerateArray().Select(x => x.GetString()));

        var duplicateResp = await client.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Duplicate",
            email = "COMMERCIAL-USERS@example.com",
            roles = new[] { AuthRoles.Comercial }
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateResp.StatusCode);

        var updateResp = await client.PutAsJsonAsync($"/api/v1/users/{userId}", new
        {
            name = "Read User Updated",
            email = "read-updated@example.com",
            roles = new[] { AuthRoles.Leitura }
        });

        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = await ReadJson(updateResp);
        Assert.Equal("Read User Updated", updated.GetProperty("name").GetString());
        Assert.Equal("read-updated@example.com", updated.GetProperty("email").GetString());
        Assert.Contains(AuthRoles.Leitura, updated.GetProperty("roles").EnumerateArray().Select(x => x.GetString()));

        var listResp = await client.GetAsync("/api/v1/users?query=read-updated&isActive=true&role=Leitura&sortBy=email&sortDir=asc");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var list = await ReadJson(listResp);
        Assert.Equal(1, list.GetProperty("total").GetInt32());
        Assert.Equal(userId, Guid.Parse(list.GetProperty("items")[0].GetProperty("id").GetString()!));

        var deactivateResp = await client.PostAsync($"/api/v1/users/{userId}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, deactivateResp.StatusCode);
        Assert.False((await ReadJson(deactivateResp)).GetProperty("isActive").GetBoolean());

        var activateResp = await client.PostAsync($"/api/v1/users/{userId}/activate", null);
        Assert.Equal(HttpStatusCode.OK, activateResp.StatusCode);
        Assert.True((await ReadJson(activateResp)).GetProperty("isActive").GetBoolean());

        var resetResp = await client.PostAsync($"/api/v1/users/{userId}/reset-password", null);
        Assert.Equal(HttpStatusCode.Accepted, resetResp.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var logs = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EntityType == "User" && x.EntityId == userId.ToString())
            .ToArrayAsync();

        Assert.Contains(logs, x => x.Action == AuditActions.UserCreate);
        Assert.Contains(logs, x => x.Action == AuditActions.UserUpdate);
        Assert.Contains(logs, x => x.Action == AuditActions.UserDeactivate);
        Assert.Contains(logs, x => x.Action == AuditActions.UserActivate);
        Assert.Contains(logs, x => x.Action == AuditActions.UserResetPassword);
        Assert.DoesNotContain("Initial123!", string.Join("|", logs.Select(x => x.NewValuesJson)));
    }

    [Fact]
    public async Task Users_protect_last_active_admin_and_block_inactive_login()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var meResp = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);
        var me = await ReadJson(meResp);
        var adminId = Guid.Parse(me.GetProperty("id").GetString()!);
        Assert.True(me.GetProperty("isActive").GetBoolean());

        var deactivateLastAdmin = await client.PostAsync($"/api/v1/users/{adminId}/deactivate", null);
        Assert.Equal(HttpStatusCode.BadRequest, deactivateLastAdmin.StatusCode);

        var removeLastAdminRole = await client.PutAsJsonAsync($"/api/v1/users/{adminId}", new
        {
            name = me.GetProperty("name").GetString(),
            email = me.GetProperty("email").GetString(),
            roles = new[] { AuthRoles.Comercial }
        });
        Assert.Equal(HttpStatusCode.BadRequest, removeLastAdminRole.StatusCode);

        var secondAdminResp = await client.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Second Admin",
            email = "second-admin@example.com",
            password = "SecondAdmin123!",
            roles = new[] { AuthRoles.Admin }
        });
        Assert.Equal(HttpStatusCode.Created, secondAdminResp.StatusCode);
        var secondAdminId = Guid.Parse((await ReadJson(secondAdminResp)).GetProperty("id").GetString()!);

        var removeRoleNowAllowed = await client.PutAsJsonAsync($"/api/v1/users/{adminId}", new
        {
            name = me.GetProperty("name").GetString(),
            email = me.GetProperty("email").GetString(),
            roles = new[] { AuthRoles.Comercial }
        });
        Assert.Equal(HttpStatusCode.OK, removeRoleNowAllowed.StatusCode);

        var inactiveResp = await client.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Inactive User",
            email = "inactive-login@example.com",
            password = "Inactive123!",
            roles = new[] { AuthRoles.Comercial }
        });
        Assert.Equal(HttpStatusCode.Created, inactiveResp.StatusCode);
        var inactiveId = Guid.Parse((await ReadJson(inactiveResp)).GetProperty("id").GetString()!);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/users/{inactiveId}/deactivate", null)).StatusCode);

        var loginInactiveResp = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "inactive-login@example.com",
            password = "Inactive123!"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, loginInactiveResp.StatusCode);

        Assert.NotEqual(Guid.Empty, secondAdminId);
    }

    [Fact]
    public async Task Users_rbac_admin_only_and_auth_me_allows_any_authenticated_user()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        await CreateUserAsync(factory.Services, AuthRoles.Comercial, "users-commercial@example.com", "Commercial123!");

        var commercialClient = factory.CreateClient();
        var commercialToken = await LoginAndGetToken(commercialClient, "users-commercial@example.com", "Commercial123!");
        commercialClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", commercialToken);

        var meResp = await commercialClient.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);
        var me = await ReadJson(meResp);
        Assert.Equal("users-commercial@example.com", me.GetProperty("email").GetString());
        Assert.True(me.GetProperty("isActive").GetBoolean());

        Assert.Equal(HttpStatusCode.Forbidden, (await commercialClient.GetAsync("/api/v1/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await commercialClient.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Blocked",
            email = "blocked-user@example.com",
            password = "Blocked123!",
            roles = new[] { AuthRoles.Comercial }
        })).StatusCode);

        var anonymousClient = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymousClient.GetAsync("/api/v1/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymousClient.GetAsync("/api/v1/users")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/api/v1/users")).StatusCode);
    }

    [Fact]
    public async Task Deduplication_detects_and_merges_leads_with_audit_and_rbac()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        Guid winnerId;
        Guid loserId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var winner = BuildLead("duplicate-lead@example.com", company: null);
            var loser = BuildLead("duplicate-lead@example.com", company: "Merged Company");
            db.Leads.AddRange(winner, loser);
            await db.SaveChangesAsync();
            winnerId = winner.Id;
            loserId = loser.Id;

            db.Activities.Add(Activity.Create(new ActivityDraft(ActivityType.Task, "Loser lead activity", OccurredAt: DateTime.UtcNow, LeadId: loserId)));
            await db.SaveChangesAsync();
        }

        var readUser = await CreateUserAsync(factory.Services, AuthRoles.Leitura, "dedupe-read@example.com", "Read123!test");
        var readClient = factory.CreateClient();
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(readClient, readUser.Email, "Read123!test"));

        var duplicatesResp = await readClient.GetAsync($"/api/v1/admin/leads/duplicates?leadId={winnerId}");
        Assert.Equal(HttpStatusCode.OK, duplicatesResp.StatusCode);
        var duplicates = await ReadJson(duplicatesResp);
        Assert.Equal(loserId, Guid.Parse(duplicates.GetProperty("candidates")[0].GetProperty("id").GetString()!));
        Assert.Contains("email", duplicates.GetProperty("candidates")[0].GetProperty("matchReasons").EnumerateArray().Select(x => x.GetString()));

        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync($"/api/v1/admin/leads/{winnerId}/merge", new { loserId })).StatusCode);

        var mergeResp = await adminClient.PostAsJsonAsync($"/api/v1/admin/leads/{winnerId}/merge", new
        {
            loserId,
            fieldStrategy = new Dictionary<string, string> { ["company"] = "preferNonEmpty" },
            notes = "merge duplicate lead"
        });

        Assert.Equal(HttpStatusCode.OK, mergeResp.StatusCode);
        var merge = await ReadJson(mergeResp);
        Assert.Equal("Lead", merge.GetProperty("entityType").GetString());
        Assert.Equal(1, merge.GetProperty("reassignedRelationships").GetProperty("activities").GetInt32());

        Assert.Equal(JsonValueKind.Object, merge.GetProperty("reassignedRelationships").ValueKind);
        Assert.Contains("company", merge.GetProperty("updatedFields").EnumerateArray().Select(x => x.GetString()));
        Assert.True(merge.TryGetProperty("mergedAt", out var mergedAt));
        Assert.NotEqual(default, mergedAt.GetDateTime());
        Assert.False(merge.TryGetProperty("occurredAtUtc", out _));

        using var verifyScope = factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var winnerLead = await verifyDb.Leads.SingleAsync(x => x.Id == winnerId);
        var loserLead = await verifyDb.Leads.IgnoreQueryFilters().SingleAsync(x => x.Id == loserId);
        var activity = await verifyDb.Activities.SingleAsync(x => x.Subject == "Loser lead activity");
        Assert.Equal("Merged Company", winnerLead.Company);
        Assert.True(loserLead.IsDeleted);
        Assert.Equal(winnerId, activity.LeadId);
        Assert.True(await verifyDb.AuditLogs.AnyAsync(x => x.Action == AuditActions.LeadMerge && x.EntityId == winnerId.ToString()));

        var selfMergeResp = await adminClient.PostAsJsonAsync($"/api/v1/admin/leads/{winnerId}/merge", new { loserId = winnerId });
        Assert.Equal(HttpStatusCode.BadRequest, selfMergeResp.StatusCode);
    }

    [Fact]
    public async Task Deduplication_detects_and_merges_companies_reassigning_relationships()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));

        var winnerId = await CreateCompanyAsync(client, "Acme Dedupe");
        var loserId = await CreateCompanyAsync(client, "  acme   dedupe  ");
        var stageId = await CreateOpportunityStageAsync(client, "Dedupe Company Stage", 41);
        var loserContactId = await CreateContactAsync(client, loserId, "Loser Company Contact");
        var opportunityId = await CreateOpportunityAsync(client, loserId, stageId, "Loser Company Opportunity");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            db.Activities.Add(Activity.Create(new ActivityDraft(ActivityType.Call, "Company loser activity", OccurredAt: DateTime.UtcNow, CompanyId: loserId)));
            await db.SaveChangesAsync();
        }

        var duplicatesResp = await client.GetAsync($"/api/v1/companies/duplicates?companyId={winnerId}");
        Assert.Equal(HttpStatusCode.OK, duplicatesResp.StatusCode);
        var duplicates = await ReadJson(duplicatesResp);
        Assert.Equal(loserId, Guid.Parse(duplicates.GetProperty("candidates")[0].GetProperty("id").GetString()!));
        Assert.Contains("name", duplicates.GetProperty("candidates")[0].GetProperty("matchReasons").EnumerateArray().Select(x => x.GetString()));

        var mergeResp = await client.PostAsJsonAsync($"/api/v1/companies/{winnerId}/merge", new { loserId });
        Assert.Equal(HttpStatusCode.OK, mergeResp.StatusCode);
        var merge = await ReadJson(mergeResp);
        Assert.Equal(1, merge.GetProperty("reassignedRelationships").GetProperty("contacts").GetInt32());
        Assert.Equal(1, merge.GetProperty("reassignedRelationships").GetProperty("opportunities").GetInt32());
        Assert.Equal(1, merge.GetProperty("reassignedRelationships").GetProperty("activities").GetInt32());

        using var verifyScope = factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.Equal(winnerId, (await verifyDb.Contacts.SingleAsync(x => x.Id == loserContactId)).CompanyId);
        Assert.Equal(winnerId, (await verifyDb.Opportunities.SingleAsync(x => x.Id == opportunityId)).CompanyId);
        Assert.Equal(winnerId, (await verifyDb.Activities.SingleAsync(x => x.Subject == "Company loser activity")).CompanyId);
        Assert.True((await verifyDb.Companies.IgnoreQueryFilters().SingleAsync(x => x.Id == loserId)).IsDeleted);
        Assert.True(await verifyDb.AuditLogs.AnyAsync(x => x.Action == AuditActions.CompanyMerge && x.EntityId == winnerId.ToString()));
    }

    [Fact]
    public async Task Deduplication_detects_and_merges_contacts_reassigning_relationships()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));

        var companyId = await CreateCompanyAsync(client, "Contact Dedupe Company");
        var winnerId = await CreateContactAsync(client, companyId, "Maria Duplicate");
        var loserId = await CreateContactAsync(client, companyId, "  maria   duplicate  ");
        var stageId = await CreateOpportunityStageAsync(client, "Dedupe Contact Stage", 42);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Contact Dedupe Opportunity");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var opportunity = await db.Opportunities.SingleAsync(x => x.Id == opportunityId);
            opportunity.ReassignPrimaryContact(loserId);
            db.Activities.Add(Activity.Create(new ActivityDraft(ActivityType.Email, "Contact loser activity", OccurredAt: DateTime.UtcNow, CompanyId: companyId, ContactId: loserId, OpportunityId: opportunityId)));
            await db.SaveChangesAsync();
        }

        var duplicatesResp = await client.GetAsync($"/api/v1/contacts/duplicates?contactId={winnerId}");
        Assert.Equal(HttpStatusCode.OK, duplicatesResp.StatusCode);
        var duplicates = await ReadJson(duplicatesResp);
        Assert.Equal(loserId, Guid.Parse(duplicates.GetProperty("candidates")[0].GetProperty("id").GetString()!));
        Assert.Contains("name_company", duplicates.GetProperty("candidates")[0].GetProperty("matchReasons").EnumerateArray().Select(x => x.GetString()));

        var mergeResp = await client.PostAsJsonAsync($"/api/v1/contacts/{winnerId}/merge", new { loserId });
        Assert.Equal(HttpStatusCode.OK, mergeResp.StatusCode);
        var merge = await ReadJson(mergeResp);
        Assert.Equal(1, merge.GetProperty("reassignedRelationships").GetProperty("opportunities").GetInt32());
        Assert.Equal(1, merge.GetProperty("reassignedRelationships").GetProperty("activities").GetInt32());

        using var verifyScope = factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.Equal(winnerId, (await verifyDb.Opportunities.SingleAsync(x => x.Id == opportunityId)).PrimaryContactId);
        Assert.Equal(winnerId, (await verifyDb.Activities.SingleAsync(x => x.Subject == "Contact loser activity")).ContactId);
        Assert.True((await verifyDb.Contacts.IgnoreQueryFilters().SingleAsync(x => x.Id == loserId)).IsDeleted);
        Assert.True(await verifyDb.AuditLogs.AnyAsync(x => x.Action == AuditActions.ContactMerge && x.EntityId == winnerId.ToString()));
    }

    [Fact]
    public async Task Notes_create_list_validate_entity_audit_and_timeline()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));

        var companyId = await CreateCompanyAsync(client, "Notes Company");

        var createResp = await client.PostAsJsonAsync("/api/v1/notes", new
        {
            entityType = "Company",
            entityId = companyId,
            text = "Internal commercial context for next meeting."
        });

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await ReadJson(createResp);
        Assert.Equal("Company", created.GetProperty("entityType").GetString());
        Assert.Equal(companyId, Guid.Parse(created.GetProperty("entityId").GetString()!));
        Assert.Equal("Internal commercial context for next meeting.", created.GetProperty("text").GetString());

        var list = await ReadJson(await client.GetAsync($"/api/v1/notes?entityType=Company&entityId={companyId}"));
        Assert.Equal(1, list.GetProperty("total").GetInt32());
        Assert.Equal(created.GetProperty("id").GetString(), list.GetProperty("items")[0].GetProperty("id").GetString());

        var invalidResp = await client.PostAsJsonAsync("/api/v1/notes", new
        {
            entityType = "Company",
            entityId = Guid.NewGuid(),
            text = "Invalid link."
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidResp.StatusCode);

        var timeline = await ReadJson(await client.GetAsync($"/api/v1/timeline?entityType=Company&entityId={companyId}"));
        Assert.Contains(timeline.GetProperty("items").EnumerateArray(), x => x.GetProperty("eventType").GetString() == "Note");

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.NoteCreate && x.EntityId == companyId.ToString()));
    }

    [Fact]
    public async Task Attachment_metadata_create_list_validate_entity_and_audit()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));

        var companyId = await CreateCompanyAsync(client, "Attachment Company");

        var createResp = await client.PostAsJsonAsync("/api/v1/attachments/metadata", new
        {
            entityType = "Company",
            entityId = companyId,
            fileName = "proposal.pdf",
            contentType = "application/pdf",
            sizeBytes = 12345,
            storageKey = "future/provider/proposal.pdf",
            notes = "Commercial proposal signed by client."
        });

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await ReadJson(createResp);
        Assert.Equal("proposal.pdf", created.GetProperty("fileName").GetString());
        Assert.Equal("application/pdf", created.GetProperty("contentType").GetString());
        Assert.Equal(12345, created.GetProperty("sizeBytes").GetInt64());

        var list = await ReadJson(await client.GetAsync($"/api/v1/attachments?entityType=Company&entityId={companyId}"));
        Assert.Equal(1, list.GetProperty("total").GetInt32());
        Assert.Equal(created.GetProperty("id").GetString(), list.GetProperty("items")[0].GetProperty("id").GetString());

        var invalidResp = await client.PostAsJsonAsync("/api/v1/attachments/metadata", new
        {
            entityType = "Company",
            entityId = Guid.NewGuid(),
            fileName = "missing.pdf",
            contentType = "application/pdf",
            sizeBytes = 10
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidResp.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.AttachmentMetadataCreate && x.EntityId == companyId.ToString()));
    }

    [Fact]
    public async Task Attachment_upload_stores_file_metadata_and_downloads_content()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));
        var companyId = await CreateCompanyAsync(client, "Attachment Upload Company");

        using var upload = new MultipartFormDataContent();
        upload.Add(new StringContent("Company"), "entityType");
        upload.Add(new StringContent(companyId.ToString()), "entityId");
        upload.Add(new StringContent("Arquivo operacional"), "notes");
        upload.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("attachment-content"))
        {
            Headers = { ContentType = new MediaTypeHeaderValue("text/plain") }
        }, "file", "documento.txt");

        var uploadResp = await client.PostAsync("/api/v1/attachments/upload", upload);
        Assert.Equal(HttpStatusCode.Created, uploadResp.StatusCode);
        var created = await ReadJson(uploadResp);
        Assert.Equal("documento.txt", created.GetProperty("fileName").GetString());

        Assert.True(created.GetProperty("hasContent").GetBoolean());
        Assert.False(string.IsNullOrWhiteSpace(created.GetProperty("checksum").GetString()));

        var download = await client.GetAsync($"/api/v1/attachments/{created.GetProperty("id").GetString()}/content");
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("attachment-content", await download.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Commercial_records_rbac_allows_leitura_list_and_blocks_create()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(adminClient));
        var companyId = await CreateCompanyAsync(adminClient, "Commercial Records RBAC");

        var noteResp = await adminClient.PostAsJsonAsync("/api/v1/notes", new
        {
            entityType = "Company",
            entityId = companyId,
            text = "Read access note."
        });
        Assert.Equal(HttpStatusCode.Created, noteResp.StatusCode);

        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "commercial-records-read@example.com", "Read123!test");
        var readClient = factory.CreateClient();
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(readClient, "commercial-records-read@example.com", "Read123!test"));

        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/notes?entityType=Company&entityId={companyId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readClient.GetAsync($"/api/v1/attachments?entityType=Company&entityId={companyId}")).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync("/api/v1/notes", new
        {
            entityType = "Company",
            entityId = companyId,
            text = "Should be blocked."
        })).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync("/api/v1/attachments/metadata", new
        {
            entityType = "Company",
            entityId = companyId,
            fileName = "blocked.txt",
            contentType = "text/plain",
            sizeBytes = 1
        })).StatusCode);
    }

    [Fact]
    public async Task Lgpd_export_consolidates_subject_data_and_audits_request()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));

        var email = $"{Guid.NewGuid():N}@example.com";
        var companyId = await CreateCompanyAsync(client, "LGPD Export Company");
        var stageId = await CreateOpportunityStageAsync(client, "LGPD Export Stage", 80);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "LGPD Export Opportunity");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var contact = Contact.Create(companyId, "LGPD Subject", email, "11999999999", "11988888888", null, true, null, null);
            db.Contacts.Add(contact);
            db.Leads.Add(BuildLead(email, company: "LGPD Export Company"));
            db.Activities.Add(Activity.Create(new ActivityDraft(ActivityType.Email, "LGPD subject follow-up", "subject body", OccurredAt: DateTime.UtcNow, CompanyId: companyId, ContactId: contact.Id, OpportunityId: opportunityId)));
            await db.SaveChangesAsync();
        }

        var resp = await client.GetAsync($"/api/v1/lgpd/data-subjects/export?email={Uri.EscapeDataString(email.ToUpperInvariant())}");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.True(json.GetProperty("found").GetBoolean());
        Assert.Equal(1, json.GetProperty("summary").GetProperty("leads").GetInt32());
        Assert.Equal(1, json.GetProperty("summary").GetProperty("contacts").GetInt32());
        Assert.Equal(1, json.GetProperty("summary").GetProperty("activities").GetInt32());
        Assert.Contains(json.GetProperty("entities").EnumerateArray(), x => x.GetProperty("entityType").GetString() == "Lead");
        Assert.Contains(json.GetProperty("entities").EnumerateArray(), x => x.GetProperty("entityType").GetString() == "Contact");

        using var assertScope = factory.Services.CreateScope();
        var assertDb = assertScope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.True(await assertDb.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.LgpdDataSubjectExport && x.EntityType == "Lgpd"));
    }

    [Fact]
    public async Task Lgpd_anonymize_masks_structured_personal_data_preserves_links_and_audits()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));

        var email = $"{Guid.NewGuid():N}@example.com";
        Guid leadId;
        Guid contactId;
        Guid companyId;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var company = Company.Create("LGPD Anonymize Company", null, null, null, null, null, null, null);
            var lead = BuildLead(email, company: company.Name);
            var contact = Contact.Create(company.Id, "LGPD Contact", email, "11999999999", "11988888888", null, true, "private notes", null);
            db.Companies.Add(company);
            db.Leads.Add(lead);
            db.Contacts.Add(contact);
            await db.SaveChangesAsync();
            leadId = lead.Id;
            contactId = contact.Id;
            companyId = company.Id;
        }

        var resp = await client.PostAsJsonAsync("/api/v1/lgpd/anonymize", new
        {
            email,
            reason = "Solicitacao LGPD validada",
            scope = new { leads = true, contacts = true, activities = false }
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.True(json.GetProperty("anonymized").GetBoolean());
        Assert.Equal(1, json.GetProperty("counts").GetProperty("leads").GetInt32());
        Assert.Equal(1, json.GetProperty("counts").GetProperty("contacts").GetInt32());

        using var assertScope = factory.Services.CreateScope();
        var assertDb = assertScope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var anonymizedLead = await assertDb.Leads.IgnoreQueryFilters().SingleAsync(x => x.Id == leadId);
        var anonymizedContact = await assertDb.Contacts.IgnoreQueryFilters().SingleAsync(x => x.Id == contactId);

        Assert.Equal("Anonimizado", anonymizedLead.Name);
        Assert.NotEqual(email, anonymizedLead.Email.Value);
        Assert.Null(anonymizedLead.Phone);
        Assert.Equal("Anonimizado", anonymizedContact.Name);
        Assert.NotEqual(email, anonymizedContact.Email);
        Assert.Null(anonymizedContact.Phone);
        Assert.Equal(companyId, anonymizedContact.CompanyId);
        Assert.True(await assertDb.AuditLogs.AsNoTracking().AnyAsync(x => x.Action == AuditActions.LgpdAnonymize && x.EntityType == "Lgpd"));
    }

    [Fact]
    public async Task Lgpd_endpoints_are_admin_only_and_retention_policies_are_exposed()
    {
        var factory = CreateFactory();
        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "lgpd-read@example.com", "Read123!test");

        var readClient = factory.CreateClient();
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(readClient, "lgpd-read@example.com", "Read123!test"));

        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.GetAsync("/api/v1/lgpd/data-subjects/export?email=test@example.com")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.PostAsJsonAsync("/api/v1/lgpd/anonymize", new { email = "test@example.com", reason = "blocked" })).StatusCode);

        var adminClient = factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(adminClient));
        var policiesResp = await adminClient.GetAsync("/api/v1/lgpd/retention-policies");
        Assert.Equal(HttpStatusCode.OK, policiesResp.StatusCode);
        var policies = await ReadJson(policiesResp);
        Assert.Contains(policies.EnumerateArray(), x => x.GetProperty("entityType").GetString() == "Lead");
    }
}
