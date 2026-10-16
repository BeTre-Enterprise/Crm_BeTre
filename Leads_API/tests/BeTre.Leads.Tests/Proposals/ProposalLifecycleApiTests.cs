using System.Net;
using System.Net.Http.Json;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public partial class IntegrationTests
{

    private static async Task<Guid> CreateAndSendProposalAsync(
        HttpClient client,
        Guid opportunityId,
        int validUntilDays)
    {
        var created = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/proposals", new
        {
            validUntil = DateTime.UtcNow.AddDays(validUntilDays),
            notes = "Proposta do ciclo de vida",
            items = new[]
            {
                new { title = "Pacote", description = "Item comercial", quantity = 1m, unitPrice = 1000m }
            }
        });
        created.EnsureSuccessStatusCode();
        var id = Guid.Parse((await ReadJson(created)).GetProperty("id").GetString()!);

        var sent = await client.PostAsJsonAsync($"/api/v1/proposals/{id}/send", new { sendEmail = false });
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        return id;
    }

    private async Task<(HttpClient Client, Guid OpportunityId)> ProposalNegotiationAsync(
        string name,
        WebApplicationFactory<Program>? factory = null)
    {
        var client = factory is null ? await AdminClientAsync() : await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(client, $"{name} Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"{name} {Guid.NewGuid():N}"[..18], 97);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, $"Negocio {name}");
        return (client, opportunityId);
    }

    [Fact]
    public async Task Proposta_vencida_aparece_vencida_sem_mudar_o_status_gravado()
    {

        var (client, opportunityId) = await ProposalNegotiationAsync("Vencida");
        var proposalId = await CreateAndSendProposalAsync(client, opportunityId, validUntilDays: -3);

        var json = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));

        Assert.Equal("Sent", json.GetProperty("status").GetString());
        Assert.Equal("Expired", json.GetProperty("effectiveStatus").GetString());
        Assert.True(json.GetProperty("isExpired").GetBoolean());
    }

    [Fact]
    public async Task Proposta_dentro_da_validade_nao_aparece_vencida()
    {
        var (client, opportunityId) = await ProposalNegotiationAsync("Valida");
        var proposalId = await CreateAndSendProposalAsync(client, opportunityId, validUntilDays: 10);

        var json = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));

        Assert.Equal("Sent", json.GetProperty("status").GetString());
        Assert.Equal("Sent", json.GetProperty("effectiveStatus").GetString());
        Assert.False(json.GetProperty("isExpired").GetBoolean());
    }

    [Fact]
    public async Task Proposta_vencida_nao_e_aceita()
    {

        var (client, opportunityId) = await ProposalNegotiationAsync("AceiteTarde");
        var proposalId = await CreateAndSendProposalAsync(client, opportunityId, validUntilDays: -1);

        var resp = await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        var json = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));
        Assert.Equal("Sent", json.GetProperty("status").GetString());
        Assert.Null(json.GetProperty("acceptedAt").GetString());
    }

    [Fact]
    public async Task Proposta_vencida_nao_e_recusada()
    {

        var (client, opportunityId) = await ProposalNegotiationAsync("RecusaTarde");
        var proposalId = await CreateAndSendProposalAsync(client, opportunityId, validUntilDays: -1);

        var resp = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/reject", new
        {
            reason = "Cliente sumiu",
            markOpportunityAsLost = false
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        var json = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));
        Assert.Equal("Sent", json.GetProperty("status").GetString());
        Assert.Null(json.GetProperty("rejectedReason").GetString());
    }

    [Fact]
    public async Task Proposta_vencida_origina_versao_nova()
    {

        var (client, opportunityId) = await ProposalNegotiationAsync("Renova");
        var proposalId = await CreateAndSendProposalAsync(client, opportunityId, validUntilDays: -5);

        var resp = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/revisions", new
        {
            reason = "Validade vencida; renegociado"
        });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var v2 = await ReadJson(resp);
        Assert.Equal(2, v2.GetProperty("version").GetInt32());
        Assert.Equal("Draft", v2.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Aceite_encerra_a_negociacao_para_as_outras_versoes()
    {

        var (client, opportunityId) = await ProposalNegotiationAsync("Encerra");
        var v1 = await CreateAndSendProposalAsync(client, opportunityId, validUntilDays: 30);

        var v2Json = await ReadJson(await client.PostAsJsonAsync(
            $"/api/v1/proposals/{v1}/revisions",
            new { reason = "Escopo revisado" }));
        var v2 = Guid.Parse(v2Json.GetProperty("id").GetString()!);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{v2}/send", new { sendEmail = false })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{v2}/accept", null)).StatusCode);

        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PostAsync($"/api/v1/proposals/{v1}/accept", null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{v1}/reject", new
            {
                reason = "Tentativa tardia",
                markOpportunityAsLost = false
            })).StatusCode);
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{v1}/revisions", new
            {
                reason = "Mais uma rodada"
            })).StatusCode);

        var v1Depois = await ReadJson(await client.GetAsync($"/api/v1/proposals/{v1}"));
        Assert.Equal("Sent", v1Depois.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Aceite_repetido_na_mesma_versao_nao_reabre_a_decisao()
    {

        var (client, opportunityId) = await ProposalNegotiationAsync("Retry");
        var proposalId = await CreateAndSendProposalAsync(client, opportunityId, validUntilDays: 20);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null)).StatusCode);
        var primeiro = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));

        var repetido = await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null);
        Assert.Equal(HttpStatusCode.BadRequest, repetido.StatusCode);

        var depois = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));
        Assert.Equal("Accepted", depois.GetProperty("status").GetString());
        Assert.Equal(
            primeiro.GetProperty("acceptedAt").GetString(),
            depois.GetProperty("acceptedAt").GetString());
    }

    [Fact]
    public async Task Um_rascunho_aberto_por_vez()
    {

        var (client, opportunityId) = await ProposalNegotiationAsync("Rascunho");
        var v1 = await CreateAndSendProposalAsync(client, opportunityId, validUntilDays: 30);

        Assert.Equal(
            HttpStatusCode.Created,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{v1}/revisions", new { reason = "Rodada 2" })).StatusCode);

        var segunda = await client.PostAsJsonAsync($"/api/v1/proposals/{v1}/revisions", new { reason = "Rodada 3" });

        Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);

        var versoes = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}/proposals/versions"));
        Assert.Equal(2, versoes.GetArrayLength());
    }

    [Fact]
    public async Task Rascunho_enviado_libera_a_proxima_rodada()
    {

        var (client, opportunityId) = await ProposalNegotiationAsync("Libera");
        var v1 = await CreateAndSendProposalAsync(client, opportunityId, validUntilDays: 30);

        var v2Json = await ReadJson(await client.PostAsJsonAsync(
            $"/api/v1/proposals/{v1}/revisions",
            new { reason = "Rodada 2" }));
        var v2 = Guid.Parse(v2Json.GetProperty("id").GetString()!);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{v2}/send", new { sendEmail = false })).StatusCode);

        var v3 = await client.PostAsJsonAsync($"/api/v1/proposals/{v2}/revisions", new { reason = "Rodada 3" });

        Assert.Equal(HttpStatusCode.Created, v3.StatusCode);
        Assert.Equal(3, (await ReadJson(v3)).GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task Versoes_do_negocio_mostram_o_status_que_vale_hoje()
    {
        var (client, opportunityId) = await ProposalNegotiationAsync("Resumo");
        await CreateAndSendProposalAsync(client, opportunityId, validUntilDays: -2);

        var versoes = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}/proposals/versions"));

        Assert.Equal(1, versoes.GetArrayLength());
        Assert.Equal("Sent", versoes[0].GetProperty("status").GetString());
        Assert.Equal("Expired", versoes[0].GetProperty("effectiveStatus").GetString());
    }

    [Fact]
    public async Task Marcos_da_proposta_entram_na_timeline()
    {

        var factory = CreateFactory();
        var (client, opportunityId) = await ProposalNegotiationAsync("Marcos", factory);
        var proposalId = await CreateAndSendProposalAsync(client, opportunityId, validUntilDays: 30);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var tipos = await db.TimelineEvents.AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId)
            .Select(x => x.Type)
            .ToListAsync();

        Assert.Contains(TimelineEventTypes.ProposalCreated, tipos);
        Assert.Contains(TimelineEventTypes.ProposalSent, tipos);
        Assert.Contains(TimelineEventTypes.ProposalAccepted, tipos);

        Assert.DoesNotContain(TimelineEventTypes.ProposalUpdated, tipos);
    }

    [Fact]
    public async Task Marco_nao_se_repete_quando_a_chamada_se_repete()
    {

        var factory = CreateFactory();
        var (client, opportunityId) = await ProposalNegotiationAsync("Idem", factory);
        var proposalId = await CreateAndSendProposalAsync(client, opportunityId, validUntilDays: 30);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var aceites = await db.TimelineEvents.AsNoTracking()
            .CountAsync(x => x.OpportunityId == opportunityId && x.Type == TimelineEventTypes.ProposalAccepted);

        Assert.Equal(1, aceites);
    }

    [Fact]
    public async Task Marco_da_proposta_carrega_a_empresa_do_negocio()
    {

        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Marco Empresa");
        var stageId = await CreateOpportunityStageAsync(client, $"MrcE {Guid.NewGuid():N}"[..18], 98);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio com proposta");
        var proposalId = await CreateAndSendProposalAsync(client, opportunityId, validUntilDays: 30);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

        Assert.True(await db.TimelineEvents.AsNoTracking().AnyAsync(x =>
            x.Type == TimelineEventTypes.ProposalSent &&
            x.SubjectId == proposalId &&
            x.CompanyId == companyId));
    }

    [Fact]
    public async Task A_regra_do_rascunho_vale_para_os_tres_caminhos_de_criacao()
    {

        var (client, opportunityId) = await ProposalNegotiationAsync("Portas");
        var roleId = await CreateLaborRoleAsync(client, $"Prt {Guid.NewGuid():N}"[..20], "Pleno");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 200m);

        await CreateProposalAsync(client, opportunityId);

        var aMao = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/proposals", new
        {
            validUntil = DateTime.UtcNow.AddDays(10),
            items = new[] { new { title = "Segundo rascunho", quantity = 1m, unitPrice = 10m } }
        });
        Assert.Equal(HttpStatusCode.Conflict, aMao.StatusCode);

        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId, hours: 4m);
        var daEstimativa = await client.PostAsJsonAsync("/api/v1/proposals/from-estimate", new { estimateId });
        Assert.Equal(HttpStatusCode.Conflict, daEstimativa.StatusCode);

        var versoes = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}/proposals/versions"));
        Assert.Equal(1, versoes.GetArrayLength());
    }
}
