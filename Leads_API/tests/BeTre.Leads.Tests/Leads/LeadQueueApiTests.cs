using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public partial class IntegrationTests
{
    private async Task<(WebApplicationFactory<Program> Factory, HttpClient Client)> AdminWithFactoryAsync()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));
        return (factory, client);
    }

    private static async Task AgeLeadAsync(WebApplicationFactory<Program> factory, Guid leadId, int days)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var lead = await db.Leads.SingleAsync(x => x.Id == leadId);

        db.Entry(lead).Property("CreatedAt").CurrentValue = DateTime.UtcNow.AddDays(-days);
        await db.SaveChangesAsync();
    }

    private static async Task<List<string?>> QueueIdsAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync($"/api/v1/admin/leads?{query}&pageSize=100");
        response.EnsureSuccessStatusCode();

        return (await ReadJson(response)).GetProperty("items").EnumerateArray()
            .Select(x => x.GetProperty("id").GetString())
            .ToList();
    }

    private static async Task<JsonElement> QueueItemAsync(HttpClient client, Guid leadId)
    {
        var response = await client.GetAsync("/api/v1/admin/leads?pageSize=100");
        response.EnsureSuccessStatusCode();

        return (await ReadJson(response)).GetProperty("items").EnumerateArray()
            .Single(x => x.GetProperty("id").GetString() == leadId.ToString());
    }

    [Fact]
    public async Task A_fila_separa_os_leads_que_ninguem_pegou()
    {
        var (factory, client) = await AdminWithFactoryAsync();

        var orphan = await CreateTriageLeadAsync(client, "Lead sem dono");
        var owned = await CreateTriageLeadAsync(client, "Lead com dono");

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var ownerId = (await db.Users.AsNoTracking().FirstAsync()).Id;

        (await client.PostAsJsonAsync($"/api/v1/admin/leads/{owned}/assign-owner", new { ownerUserId = ownerId }))
            .EnsureSuccessStatusCode();

        var ids = await QueueIdsAsync(client, "unassigned=true");

        Assert.Contains(orphan.ToString(), ids);
        Assert.DoesNotContain(owned.ToString(), ids);
    }

    [Fact]
    public async Task Pedir_responsavel_e_ausencia_de_responsavel_junto_e_recusado()
    {
        var (factory, client) = await AdminWithFactoryAsync();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var ownerId = (await db.Users.AsNoTracking().FirstAsync()).Id;

        var response = await client.GetAsync($"/api/v1/admin/leads?ownerId={ownerId}&unassigned=true");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Periodo_sem_interacao_invalido_e_recusado_em_vez_de_ignorado()
    {

        var (_, client) = await AdminWithFactoryAsync();

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.GetAsync("/api/v1/admin/leads?staleForDays=0")).StatusCode);
    }

    [Fact]
    public async Task Lead_que_acabou_de_chegar_nao_e_um_lead_esquecido()
    {

        var (_, client) = await AdminWithFactoryAsync();

        var fresh = await CreateTriageLeadAsync(client, "Lead recem-chegado");

        Assert.DoesNotContain(fresh.ToString(), await QueueIdsAsync(client, "staleForDays=1"));
    }

    [Fact]
    public async Task Lead_parado_aparece_na_fila_e_sai_dela_quando_alguem_o_trabalha()
    {
        var (factory, client) = await AdminWithFactoryAsync();

        var forgotten = await CreateTriageLeadAsync(client, "Lead parado");
        await AgeLeadAsync(factory, forgotten, days: 10);

        Assert.Contains(forgotten.ToString(), await QueueIdsAsync(client, "staleForDays=3"));

        (await client.PostAsJsonAsync("/api/v1/activities", new
        {
            type = "Call",
            subject = "Retomada do contato",
            occurredAt = DateTime.UtcNow,
            dueAt = DateTime.UtcNow,
            leadId = forgotten,
        })).EnsureSuccessStatusCode();

        Assert.DoesNotContain(forgotten.ToString(), await QueueIdsAsync(client, "staleForDays=3"));
    }

    [Fact]
    public async Task A_fila_diz_quando_alguem_tocou_o_lead_e_o_que_esta_marcado()
    {
        var (_, client) = await AdminWithFactoryAsync();

        var lead = await CreateTriageLeadAsync(client, "Lead com agenda");

        var untouched = await QueueItemAsync(client, lead);

        Assert.Equal(JsonValueKind.Null, untouched.GetProperty("lastInteractionAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, untouched.GetProperty("nextActivityAt").ValueKind);

        var dueAt = DateTime.UtcNow.AddDays(2);
        (await client.PostAsJsonAsync("/api/v1/activities", new
        {
            type = "Meeting",
            subject = "Reuniao de descoberta",
            dueAt,
            leadId = lead,
        })).EnsureSuccessStatusCode();

        var scheduled = await QueueItemAsync(client, lead);

        Assert.NotEqual(JsonValueKind.Null, scheduled.GetProperty("lastInteractionAt").ValueKind);
        Assert.Equal(
            dueAt.ToString("yyyy-MM-dd"),
            scheduled.GetProperty("nextActivityAt").GetDateTime().ToString("yyyy-MM-dd"));
    }

    [Fact]
    public async Task Editar_o_lead_nao_conta_como_ter_trabalhado_o_lead()
    {
        var (factory, client) = await AdminWithFactoryAsync();

        var lead = await CreateTriageLeadAsync(client, "Lead so editado");
        await AgeLeadAsync(factory, lead, days: 10);

        var current = await ReadJson(await client.GetAsync($"/api/v1/admin/leads/{lead}"));
        (await client.PutAsJsonAsync($"/api/v1/admin/leads/{lead}", new
        {
            name = "Lead so editado (nome corrigido)",
            email = current.GetProperty("email").GetString(),
            message = current.GetProperty("message").GetString(),
            consentAccepted = true,
        })).EnsureSuccessStatusCode();

        Assert.Contains(lead.ToString(), await QueueIdsAsync(client, "staleForDays=3"));
        Assert.Equal(
            JsonValueKind.Null,
            (await QueueItemAsync(client, lead)).GetProperty("lastInteractionAt").ValueKind);
    }
}
