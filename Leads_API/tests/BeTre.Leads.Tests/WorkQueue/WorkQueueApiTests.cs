using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

public partial class IntegrationTests
{
    private static async Task<JsonElement> WorkQueueAsync(HttpClient client, string query = "")
    {
        var resp = await client.GetAsync($"/api/v1/crm/work-queue{query}");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        return await ReadJson(resp);
    }

    private static IEnumerable<JsonElement> ItemsOf(JsonElement response) =>
        response.GetProperty("items").EnumerateArray();

    private static async Task<Guid> CreateOwnedOpportunityAsync(
        HttpClient client,
        Guid companyId,
        Guid stageId,
        Guid ownerUserId,
        string title)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/opportunities", new
        {
            title,
            companyId,
            stageId,
            ownerUserId,
            expectedValue = 1000m,
            probability = 0.5m
        });

        resp.EnsureSuccessStatusCode();
        return Guid.Parse((await ReadJson(resp)).GetProperty("id").GetString()!);
    }

    private static async Task<Guid> AdminUserIdAsync(WebApplicationFactory<Program> factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        return await db.Users.AsNoTracking()
            .Where(x => x.Email == "admin@example.com")
            .Select(x => x.Id)
            .SingleAsync();
    }

    [Fact]
    public async Task Fila_explica_por_que_cada_item_esta_nela()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var ownerUserId = await AdminUserIdAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Fila Explicavel");

        var overdueId = await CreateActivityAsync(client, links: new
        {
            type = "Call",
            subject = "Ligacao atrasada",
            dueAt = DateTime.UtcNow.AddDays(-5),
            companyId,
            ownerUserId
        });

        var response = await WorkQueueAsync(client);
        var item = ItemsOf(response).Single(x => x.GetProperty("entityId").GetString() == overdueId.ToString());

        Assert.Equal("OverdueActivity", item.GetProperty("type").GetString());
        Assert.Equal($"activity:{overdueId}", item.GetProperty("id").GetString());
        Assert.Equal($"/app/activities/{overdueId}", item.GetProperty("actionUrl").GetString());
        Assert.Equal("Fila Explicavel", item.GetProperty("companyName").GetString());
        Assert.Equal(5, item.GetProperty("overdueDays").GetInt32());

        Assert.Contains("5 dias", item.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task Item_resolvido_sai_da_fila_pela_regra_de_dominio()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var ownerUserId = await AdminUserIdAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Fila Resolucao");

        var id = await CreateActivityAsync(client, links: new
        {
            type = "Call",
            subject = "Ligacao a resolver",
            dueAt = DateTime.UtcNow.AddDays(-2),
            companyId,
            ownerUserId
        });

        Assert.Contains(
            $"activity:{id}",
            ItemsOf(await WorkQueueAsync(client)).Select(x => x.GetProperty("id").GetString()));

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsync($"/api/v1/activities/{id}/complete", null)).StatusCode);

        Assert.DoesNotContain(
            $"activity:{id}",
            ItemsOf(await WorkQueueAsync(client)).Select(x => x.GetProperty("id").GetString()));
    }

    [Fact]
    public async Task Atividade_cancelada_tambem_deixa_de_pedir_atencao()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var ownerUserId = await AdminUserIdAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Fila Cancelamento");

        var id = await CreateActivityAsync(client, links: new
        {
            type = "Meeting",
            subject = "Reuniao cancelada",
            dueAt = DateTime.UtcNow.AddDays(-1),
            companyId,
            ownerUserId
        });

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/activities/{id}/cancel", new { reason = "Cliente adiou." })).StatusCode);

        Assert.DoesNotContain(
            $"activity:{id}",
            ItemsOf(await WorkQueueAsync(client)).Select(x => x.GetProperty("id").GetString()));
    }

    [Fact]
    public async Task Atividade_em_andamento_continua_na_fila()
    {

        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var ownerUserId = await AdminUserIdAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Fila Em Andamento");

        var id = await CreateActivityAsync(client, links: new
        {
            type = "WhatsApp",
            subject = "Mensagem em andamento",
            dueAt = DateTime.UtcNow.AddDays(-3),
            companyId,
            ownerUserId
        });

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/activities/{id}/start", null)).StatusCode);

        Assert.Contains(
            $"activity:{id}",
            ItemsOf(await WorkQueueAsync(client)).Select(x => x.GetProperty("id").GetString()));
    }

    [Fact]
    public async Task Critico_vem_antes_do_medio_por_mais_antigo_que_o_medio_seja()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var ownerUserId = await AdminUserIdAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Fila Ordem");

        await CreateActivityAsync(client, links: new
        {
            type = "Task",
            subject = "Tarefa de hoje",
            dueAt = DateTime.UtcNow.AddHours(1),
            companyId,
            ownerUserId
        });

        var criticalId = await CreateActivityAsync(client, links: new
        {
            type = "Call",
            subject = "Ligacao critica",
            dueAt = DateTime.UtcNow.AddDays(-40),
            companyId,
            ownerUserId
        });

        var response = await WorkQueueAsync(client);
        var first = ItemsOf(response).First();

        Assert.Equal($"activity:{criticalId}", first.GetProperty("id").GetString());
        Assert.Equal("Critical", first.GetProperty("severity").GetString());
    }

    [Fact]
    public async Task Lead_atribuido_sem_triagem_entra_na_fila_e_sai_ao_ser_processado()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);

        Guid leadId;
        Guid adminId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            adminId = await db.Users.AsNoTracking().Where(x => x.Email == "admin@example.com").Select(x => x.Id).SingleAsync();

            var lead = BuildLead($"{Guid.NewGuid():N}@example.com", company: "Lead da Fila");
            lead.AssignOwner(adminId);
            db.Leads.Add(lead);
            await db.SaveChangesAsync();
            leadId = lead.Id;
        }

        var item = ItemsOf(await WorkQueueAsync(client))
            .Single(x => x.GetProperty("id").GetString() == $"lead:{leadId}");

        Assert.Equal("UntriagedLead", item.GetProperty("type").GetString());
        Assert.Equal($"/app/leads/{leadId}", item.GetProperty("actionUrl").GetString());
        Assert.Contains("triagem", item.GetProperty("reason").GetString());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var lead = await db.Leads.SingleAsync(x => x.Id == leadId);
            lead.MarkProcessed();
            await db.SaveChangesAsync();
        }

        Assert.DoesNotContain(
            $"lead:{leadId}",
            ItemsOf(await WorkQueueAsync(client)).Select(x => x.GetProperty("id").GetString()));
    }

    [Fact]
    public async Task Negocio_parado_aparece_com_o_prazo_da_propria_etapa_no_motivo()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var ownerUserId = await AdminUserIdAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Negocio Parado");

        var stageResp = await client.PostAsJsonAsync("/api/v1/opportunity-stages", new
        {
            name = $"Negociacao {Guid.NewGuid():N}"[..22],
            sortOrder = 81,
            isActive = true,
            attentionDays = 15
        });
        stageResp.EnsureSuccessStatusCode();
        var stageId = Guid.Parse((await ReadJson(stageResp)).GetProperty("id").GetString()!);

        var opportunityId = await CreateOwnedOpportunityAsync(client, companyId, stageId, ownerUserId, "Negocio esquecido");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var opportunity = await db.Opportunities.SingleAsync(x => x.Id == opportunityId);

            db.Entry(opportunity).Property("EnteredCurrentStageAt").CurrentValue =
                DateTime.UtcNow.AddDays(-40);
            await db.SaveChangesAsync();
        }

        var item = ItemsOf(await WorkQueueAsync(client))
            .Single(x => x.GetProperty("id").GetString() == $"opportunity:{opportunityId}");

        Assert.Equal("StalledOpportunity", item.GetProperty("type").GetString());

        Assert.Equal("Critical", item.GetProperty("severity").GetString());
        Assert.Contains("40 dias", item.GetProperty("reason").GetString());
        Assert.Contains("15", item.GetProperty("reason").GetString());
        Assert.Equal($"/app/opportunities/{opportunityId}", item.GetProperty("actionUrl").GetString());
    }

    [Fact]
    public async Task Negocio_ganha_proximo_passo_e_deixa_de_pedir_atencao()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var ownerUserId = await AdminUserIdAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Negocio Sem Proximo Passo");
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa {Guid.NewGuid():N}"[..18], 82);
        var opportunityId = await CreateOwnedOpportunityAsync(client, companyId, stageId, ownerUserId, "Negocio sem proxima conversa");

        var before = ItemsOf(await WorkQueueAsync(client))
            .Single(x => x.GetProperty("id").GetString() == $"opportunity:{opportunityId}");

        Assert.Equal("OpportunityWithoutNextStep", before.GetProperty("type").GetString());

        await CreateActivityAsync(client, links: new
        {
            type = "Meeting",
            subject = "Proxima conversa",
            dueAt = DateTime.UtcNow.AddDays(3),
            companyId,
            opportunityId
        });

        Assert.DoesNotContain(
            $"opportunity:{opportunityId}",
            ItemsOf(await WorkQueueAsync(client)).Select(x => x.GetProperty("id").GetString()));
    }

    [Fact]
    public async Task Um_negocio_produz_um_item_so_com_os_outros_sinais_no_motivo()
    {

        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var ownerUserId = await AdminUserIdAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Negocio Multiplo");

        var stageResp = await client.PostAsJsonAsync("/api/v1/opportunity-stages", new
        {
            name = $"Multi {Guid.NewGuid():N}"[..18],
            sortOrder = 83,
            isActive = true,
            attentionDays = 10
        });
        stageResp.EnsureSuccessStatusCode();
        var stageId = Guid.Parse((await ReadJson(stageResp)).GetProperty("id").GetString()!);

        var createResp = await client.PostAsJsonAsync("/api/v1/opportunities", new
        {
            title = "Negocio com tres problemas",
            companyId,
            stageId,
            expectedValue = 5000m,
            probability = 0.4m,
            ownerUserId,
            expectedCloseDate = DateTime.UtcNow.AddDays(-9)
        });
        createResp.EnsureSuccessStatusCode();
        var opportunityId = Guid.Parse((await ReadJson(createResp)).GetProperty("id").GetString()!);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var opportunity = await db.Opportunities.SingleAsync(x => x.Id == opportunityId);
            db.Entry(opportunity).Property("EnteredCurrentStageAt").CurrentValue =
                DateTime.UtcNow.AddDays(-25);
            await db.SaveChangesAsync();
        }

        var items = ItemsOf(await WorkQueueAsync(client))
            .Where(x => x.GetProperty("id").GetString() == $"opportunity:{opportunityId}")
            .ToList();

        Assert.Single(items);

        var reason = items[0].GetProperty("reason").GetString()!;
        Assert.Equal("StalledOpportunity", items[0].GetProperty("type").GetString());
        Assert.Contains("Parado", reason);
        Assert.Contains("Fechamento previsto venceu", reason);
        Assert.Contains("Sem próxima conversa agendada", reason);
    }

    [Fact]
    public async Task Comercial_nao_abre_a_fila_de_um_colega()
    {
        var factory = CreateFactory();
        var comercialClient = await ClientForRoleAsync(factory, AuthRoles.Comercial, "work-queue-peer@example.com");
        var other = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "work-queue-other@example.com", "Comercial123!test");

        var resp = await comercialClient.GetAsync($"/api/v1/crm/work-queue?ownerId={other.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Gestor_abre_a_fila_de_quem_ele_gerencia()
    {
        var factory = CreateFactory();
        var managerClient = await ClientForRoleAsync(factory, AuthRoles.GestorComercial, "work-queue-manager@example.com");
        var owned = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "work-queue-owned@example.com", "Comercial123!test");

        var response = await WorkQueueAsync(managerClient, $"?ownerId={owned.Id}");
        Assert.Equal(owned.Id.ToString(), response.GetProperty("ownerId").GetString());
    }

    [Fact]
    public async Task Fila_de_cada_um_e_so_a_dele()
    {
        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var ownerUserId = await AdminUserIdAsync(factory);
        var companyId = await CreateCompanyAsync(adminClient, "Fila Por Dono");
        var other = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "work-queue-owner-b@example.com", "Comercial123!test");

        var mine = await CreateActivityAsync(adminClient, links: new
        {
            type = "Call",
            subject = "Minha ligacao atrasada",
            dueAt = DateTime.UtcNow.AddDays(-2),
            companyId,
            ownerUserId
        });

        var theirs = await CreateActivityAsync(adminClient, links: new
        {
            type = "Call",
            subject = "Ligacao do colega",
            dueAt = DateTime.UtcNow.AddDays(-2),
            companyId,
            ownerUserId = other.Id
        });

        var ids = ItemsOf(await WorkQueueAsync(adminClient)).Select(x => x.GetProperty("id").GetString()).ToList();

        Assert.Contains($"activity:{mine}", ids);
        Assert.DoesNotContain($"activity:{theirs}", ids);
    }

    [Fact]
    public async Task Fila_pagina_sem_perder_a_contagem_por_tipo()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var ownerUserId = await AdminUserIdAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Fila Paginada");

        for (var i = 0; i < 5; i++)
        {
            await CreateActivityAsync(client, links: new
            {
                type = "Call",
                subject = $"Atrasada {i}",
                dueAt = DateTime.UtcNow.AddDays(-(i + 1)),
                companyId,
                ownerUserId
            });
        }

        var page = await WorkQueueAsync(client, "?page=1&pageSize=2");

        Assert.Equal(5, page.GetProperty("total").GetInt32());
        Assert.Equal(2, ItemsOf(page).Count());
        Assert.False(page.GetProperty("isTruncated").GetBoolean());

        var counts = page.GetProperty("countsByType").EnumerateArray()
            .Single(x => x.GetProperty("type").GetString() == "OverdueActivity");
        Assert.Equal(5, counts.GetProperty("count").GetInt32());

        var second = await WorkQueueAsync(client, "?page=2&pageSize=2");
        var firstIds = ItemsOf(page).Select(x => x.GetProperty("id").GetString()).ToList();
        var secondIds = ItemsOf(second).Select(x => x.GetProperty("id").GetString()).ToList();

        Assert.Empty(firstIds.Intersect(secondIds));
    }

    [Fact]
    public async Task Contexto_de_cada_item_vem_resolvido_na_mesma_resposta()
    {

        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var ownerUserId = await AdminUserIdAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Empresa Com Contexto");
        var contactId = await CreateContactAsync(client, companyId, "Contato Com Contexto");
        var stageId = await CreateOpportunityStageAsync(client, $"Ctx {Guid.NewGuid():N}"[..16], 84);
        var opportunityId = await CreateOwnedOpportunityAsync(client, companyId, stageId, ownerUserId, "Negocio Com Contexto");

        var activityId = await CreateActivityAsync(client, links: new
        {
            type = "Call",
            subject = "Ligacao com contexto",
            dueAt = DateTime.UtcNow.AddDays(-4),
            companyId,
            contactId,
            opportunityId,
            ownerUserId
        });

        var item = ItemsOf(await WorkQueueAsync(client))
            .Single(x => x.GetProperty("id").GetString() == $"activity:{activityId}");

        Assert.Equal("Empresa Com Contexto", item.GetProperty("companyName").GetString());
        Assert.Equal("Contato Com Contexto", item.GetProperty("contactName").GetString());
        Assert.Equal("Negocio Com Contexto", item.GetProperty("opportunityTitle").GetString());
    }

    [Fact]
    public async Task Nao_existe_caminho_para_dispensar_um_item()
    {

        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);

        var dismiss = await client.PostAsync("/api/v1/crm/work-queue/activity:00000000-0000-0000-0000-000000000001/dismiss", null);
        Assert.Equal(HttpStatusCode.NotFound, dismiss.StatusCode);
    }
}
