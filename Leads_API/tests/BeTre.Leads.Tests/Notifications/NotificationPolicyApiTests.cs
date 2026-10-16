using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Modules.Notifications;
using BeTre.Leads.Domain.Notifications;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public partial class IntegrationTests
{
    private static async Task<Guid> SeedNotificationAsync(
        WebApplicationFactory<Program> factory,
        Guid userId,
        string type = NotificationCatalog.ActivityOverdue,
        NotificationCategory category = NotificationCategory.Agenda,
        NotificationSeverity severity = NotificationSeverity.Warning)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

        var entityId = Guid.NewGuid();
        var notification = Notification.Create(
            userId,
            type,
            category,
            severity,
            "Titulo do aviso",
            "Mensagem do aviso.",
            "Activity",
            entityId,
            NotificationTargets.Build("Activity", entityId),
            $"{type}:{entityId}:{Guid.NewGuid():N}");

        db.Notifications.Add(notification);
        await db.SaveChangesAsync();
        return notification.Id;
    }

    private static async Task<Guid> UserIdByEmailAsync(WebApplicationFactory<Program> factory, string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        return await db.Users.AsNoTracking().Where(x => x.Email == email).Select(x => x.Id).SingleAsync();
    }

    [Fact]
    public async Task Notificacao_chega_com_categoria_severidade_e_destino()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var adminId = await UserIdByEmailAsync(factory, "admin@example.com");

        var id = await SeedNotificationAsync(factory, adminId);

        var json = await ReadJson(await client.GetAsync("/api/v1/notifications"));
        var item = json.GetProperty("items").EnumerateArray()
            .Single(x => x.GetProperty("id").GetString() == id.ToString());

        Assert.Equal("Agenda", item.GetProperty("category").GetString());
        Assert.Equal("Warning", item.GetProperty("severity").GetString());
        Assert.StartsWith("/app/activities/", item.GetProperty("actionUrl").GetString());
        Assert.False(item.GetProperty("isRead").GetBoolean());
        Assert.False(item.GetProperty("isResolved").GetBoolean());
    }

    [Fact]
    public async Task Marcar_todas_como_lidas_zera_o_sino_de_uma_vez()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var adminId = await UserIdByEmailAsync(factory, "admin@example.com");

        await SeedNotificationAsync(factory, adminId);
        await SeedNotificationAsync(factory, adminId);
        await SeedNotificationAsync(factory, adminId);

        var resp = await client.PostAsync("/api/v1/notifications/mark-all-read", null);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal(3, (await ReadJson(resp)).GetProperty("updated").GetInt32());

        var unread = await ReadJson(await client.GetAsync("/api/v1/notifications?isRead=false"));
        Assert.Equal(0, unread.GetProperty("total").GetInt32());

        Assert.Equal(
            0,
            (await ReadJson(await client.PostAsync("/api/v1/notifications/mark-all-read", null)))
                .GetProperty("updated").GetInt32());
    }

    [Fact]
    public async Task Marcar_como_lida_nao_alcanca_a_caixa_de_outra_pessoa()
    {
        var factory = CreateFactory();
        var adminId = await UserIdByEmailAsync(factory, "admin@example.com");
        var alheia = await SeedNotificationAsync(factory, adminId);

        var intruso = await ClientForRoleAsync(factory, AuthRoles.Comercial, "notif-intruder@example.com");

        var resp = await intruso.PostAsync($"/api/v1/notifications/{alheia}/mark-read", null);
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Caixa_de_cada_um_e_so_a_dele()
    {
        var factory = CreateFactory();
        var adminId = await UserIdByEmailAsync(factory, "admin@example.com");
        var minha = await SeedNotificationAsync(factory, adminId);

        var outro = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "notif-other@example.com", "Comercial123!test");
        var dele = await SeedNotificationAsync(factory, outro.Id);

        var client = await AdminClientAsync(factory);
        var ids = (await ReadJson(await client.GetAsync("/api/v1/notifications?pageSize=100")))
            .GetProperty("items").EnumerateArray()
            .Select(x => x.GetProperty("id").GetString())
            .ToList();

        Assert.Contains(minha.ToString(), ids);
        Assert.DoesNotContain(dele.ToString(), ids);
    }

    [Fact]
    public async Task Preferencias_listam_todas_as_categorias_com_o_padrao_do_catalogo()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);

        var json = await ReadJson(await client.GetAsync("/api/v1/notifications/preferences"));
        var items = json.EnumerateArray().ToList();

        Assert.Equal(Enum.GetValues<NotificationCategory>().Length, items.Count);

        var pipeline = items.Single(x => x.GetProperty("category").GetString() == "Pipeline");
        Assert.False(pipeline.GetProperty("isEnabled").GetBoolean());
        Assert.False(pipeline.GetProperty("isEnabledByDefault").GetBoolean());

        var agenda = items.Single(x => x.GetProperty("category").GetString() == "Agenda");
        Assert.True(agenda.GetProperty("isEnabled").GetBoolean());

        var security = items.Single(x => x.GetProperty("category").GetString() == "Security");
        Assert.True(security.GetProperty("isMandatory").GetBoolean());
        Assert.True(security.GetProperty("isEnabled").GetBoolean());
    }

    [Fact]
    public async Task Usuario_liga_uma_categoria_desligada_por_padrao()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);

        var resp = await client.PutAsJsonAsync("/api/v1/notifications/preferences/Pipeline", new { isEnabled = true });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.True((await ReadJson(resp)).GetProperty("isEnabled").GetBoolean());

        var listed = (await ReadJson(await client.GetAsync("/api/v1/notifications/preferences")))
            .EnumerateArray()
            .Single(x => x.GetProperty("category").GetString() == "Pipeline");

        Assert.True(listed.GetProperty("isEnabled").GetBoolean());

        Assert.False(listed.GetProperty("isEnabledByDefault").GetBoolean());
    }

    [Fact]
    public async Task Alerta_de_seguranca_nao_pode_ser_desligado_por_ninguem()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);

        var resp = await client.PutAsJsonAsync("/api/v1/notifications/preferences/Security", new { isEnabled = false });
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        var security = (await ReadJson(await client.GetAsync("/api/v1/notifications/preferences")))
            .EnumerateArray()
            .Single(x => x.GetProperty("category").GetString() == "Security");

        Assert.True(security.GetProperty("isEnabled").GetBoolean());
    }

    [Fact]
    public async Task Filtro_por_categoria_e_severidade_recorta_o_sino()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var adminId = await UserIdByEmailAsync(factory, "admin@example.com");

        await SeedNotificationAsync(factory, adminId, NotificationCatalog.ActivityDueToday, NotificationCategory.Agenda, NotificationSeverity.Info);
        await SeedNotificationAsync(factory, adminId, NotificationCatalog.ProposalExpired, NotificationCategory.Commercial, NotificationSeverity.Critical);

        var agenda = await ReadJson(await client.GetAsync("/api/v1/notifications?category=Agenda"));
        Assert.Equal(1, agenda.GetProperty("total").GetInt32());

        var criticas = await ReadJson(await client.GetAsync("/api/v1/notifications?minSeverity=Critical"));
        Assert.Equal(1, criticas.GetProperty("total").GetInt32());
        Assert.Equal("Commercial", criticas.GetProperty("items")[0].GetProperty("category").GetString());
    }

    [Fact]
    public async Task Aviso_resolvido_sai_do_sino_e_continua_no_historico()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var adminId = await UserIdByEmailAsync(factory, "admin@example.com");
        var id = await SeedNotificationAsync(factory, adminId);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var notification = await db.Notifications.SingleAsync(x => x.Id == id);
            notification.Resolve(DateTime.UtcNow);
            await db.SaveChangesAsync();
        }

        var padrao = await ReadJson(await client.GetAsync("/api/v1/notifications"));
        Assert.DoesNotContain(
            id.ToString(),
            padrao.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetString()));

        var comResolvidos = await ReadJson(await client.GetAsync("/api/v1/notifications?includeResolved=true"));
        Assert.Contains(
            id.ToString(),
            comResolvidos.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetString()));
    }

    [Fact]
    public async Task Concluir_atividade_resolve_o_aviso_de_atraso()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var adminId = await UserIdByEmailAsync(factory, "admin@example.com");
        var companyId = await CreateCompanyAsync(client, "Notificacao Atividade");

        var activityId = await CreateActivityAsync(client, links: new
        {
            type = "Call",
            subject = "Ligacao atrasada",
            dueAt = DateTime.UtcNow.AddDays(-3),
            companyId,
            ownerUserId = adminId
        });

        Guid notificationId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var notification = Notification.Create(
                adminId,
                NotificationCatalog.ActivityOverdue,
                NotificationCategory.Agenda,
                NotificationSeverity.Warning,
                "Atividade atrasada",
                "A atividade esta atrasada.",
                "Activity",
                activityId,
                NotificationTargets.Build("Activity", activityId),
                $"{NotificationCatalog.ActivityOverdue}:{activityId}:1");
            db.Notifications.Add(notification);
            await db.SaveChangesAsync();
            notificationId = notification.Id;
        }

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsync($"/api/v1/activities/{activityId}/complete", null)).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var stored = await db.Notifications.AsNoTracking().SingleAsync(x => x.Id == notificationId);

            Assert.True(stored.IsResolved);
            Assert.False(stored.IsRead);
        }
    }

    [Fact]
    public async Task Atribuir_lead_avisa_quem_recebeu()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "notif-lead-owner@example.com", "Comercial123!test");

        Guid leadId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var lead = BuildLead($"{Guid.NewGuid():N}@example.com", company: "Lead Notificado");
            db.Leads.Add(lead);
            await db.SaveChangesAsync();
            leadId = lead.Id;
        }

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/assign-owner", new { ownerUserId = owner.Id })).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var notification = await db.Notifications.AsNoTracking()
                .SingleAsync(x => x.UserId == owner.Id && x.Type == NotificationCatalog.LeadAssigned);

            Assert.Equal(NotificationCategory.Assignment, notification.Category);
            Assert.Equal($"/app/leads/{leadId}", notification.ActionUrl);
        }
    }
}
