using System.Net;
using System.Net.Http.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public partial class IntegrationTests
{
    private async Task<(HttpClient Client, Guid OpportunityId, Guid ProposalId)> AdministrativeProposalAsync(
        string name,
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>? factory = null)
    {
        var client = factory is null ? await AdminClientAsync() : await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(client, $"{name} Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"{name} {Guid.NewGuid():N}"[..18], 99);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, $"Negocio {name}");
        var proposalId = await CreateProposalAsync(client, opportunityId);
        return (client, opportunityId, proposalId);
    }

    [Fact]
    public async Task Proposta_enviada_e_cancelada_com_motivo()
    {

        var (client, _, proposalId) = await AdministrativeProposalAsync("Cancela");
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);

        var resp = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/cancel", new
        {
            reason = "Cliente adiou o projeto para o proximo exercicio"
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal("Cancelled", json.GetProperty("status").GetString());
        Assert.Equal("Cancelled", json.GetProperty("effectiveStatus").GetString());
        Assert.Equal(
            "Cliente adiou o projeto para o proximo exercicio",
            json.GetProperty("cancelReason").GetString());
        Assert.NotNull(json.GetProperty("cancelledAt").GetString());

        Assert.False(json.GetProperty("isDeleted").GetBoolean());
    }

    [Fact]
    public async Task Cancelamento_exige_motivo()
    {
        var (client, _, proposalId) = await AdministrativeProposalAsync("SemMotivo");
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);

        var resp = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/cancel", new { reason = "  " });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var json = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));
        Assert.Equal("Sent", json.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Proposta_decidida_nao_e_cancelada()
    {

        var (client, _, proposalId) = await AdministrativeProposalAsync("Decidida");
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null)).StatusCode);

        var resp = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/cancel", new
        {
            reason = "Mudamos de ideia"
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var json = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));
        Assert.Equal("Accepted", json.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Versao_aberta_nao_e_cancelada_depois_que_outra_foi_aceita()
    {

        var (client, _, v1) = await AdministrativeProposalAsync("Encerrado");
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{v1}/send", new { sendEmail = false })).StatusCode);

        var v2Json = await ReadJson(await client.PostAsJsonAsync(
            $"/api/v1/proposals/{v1}/revisions", new { reason = "Rodada 2" }));
        var v2 = Guid.Parse(v2Json.GetProperty("id").GetString()!);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{v2}/send", new { sendEmail = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{v2}/accept", null)).StatusCode);

        var resp = await client.PostAsJsonAsync($"/api/v1/proposals/{v1}/cancel", new
        {
            reason = "Arrumando o negocio"
        });

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        Assert.Equal(
            "Sent",
            (await ReadJson(await client.GetAsync($"/api/v1/proposals/{v1}"))).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Rascunho_cancelado_ainda_origina_versao_nova()
    {

        var (client, _, proposalId) = await AdministrativeProposalAsync("Retoma");
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/cancel", new { reason = "Escopo mudou" })).StatusCode);

        var resp = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/revisions", new
        {
            reason = "Retomando com escopo novo"
        });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        Assert.Equal(2, (await ReadJson(resp)).GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task Cancelamento_entra_na_timeline()
    {
        var factory = CreateFactory();
        var (client, opportunityId, proposalId) = await AdministrativeProposalAsync("TlCancel", factory);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/cancel", new { reason = "Orcamento congelado" })).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

        Assert.True(await db.TimelineEvents.AsNoTracking().AnyAsync(x =>
            x.OpportunityId == opportunityId && x.Type == TimelineEventTypes.ProposalCancelled));
    }

    [Fact]
    public async Task Remover_tira_das_listas_e_mantem_na_tabela()
    {
        var (client, _, proposalId) = await AdministrativeProposalAsync("Remove");

        var resp = await client.DeleteAsync(
            $"/api/v1/proposals/{proposalId}?reason={Uri.EscapeDataString("Duplicada por engano")}");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.True((await ReadJson(resp)).GetProperty("isDeleted").GetBoolean());

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/proposals/{proposalId}")).StatusCode);

        var arquivada = await ReadJson(
            await client.GetAsync($"/api/v1/proposals/{proposalId}?includeRemoved=true"));
        Assert.Equal("Duplicada por engano", arquivada.GetProperty("deleteReason").GetString());
        Assert.NotNull(arquivada.GetProperty("deletedAt").GetString());
    }

    [Fact]
    public async Task Remocao_exige_motivo()
    {
        var (client, _, proposalId) = await AdministrativeProposalAsync("RemoveSemMotivo");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.DeleteAsync($"/api/v1/proposals/{proposalId}")).StatusCode);

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.GetAsync($"/api/v1/proposals/{proposalId}")).StatusCode);
    }

    [Fact]
    public async Task Proposta_removida_volta_pela_propria_tela()
    {

        var (client, _, proposalId) = await AdministrativeProposalAsync("Volta");
        Assert.Equal(HttpStatusCode.OK,
            (await client.DeleteAsync($"/api/v1/proposals/{proposalId}?reason=Engano")).StatusCode);

        var resp = await client.PostAsync($"/api/v1/proposals/{proposalId}/restore", null);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.False(json.GetProperty("isDeleted").GetBoolean());

        Assert.Null(json.GetProperty("deleteReason").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/proposals/{proposalId}")).StatusCode);
    }

    [Fact]
    public async Task Proposta_decidida_tambem_sai_das_listas_sem_perder_nada()
    {

        var (client, _, proposalId) = await AdministrativeProposalAsync("Aceita");
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null)).StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await client.DeleteAsync($"/api/v1/proposals/{proposalId}?reason=Arquivo+do+exercicio")).StatusCode);

        var arquivada = await ReadJson(
            await client.GetAsync($"/api/v1/proposals/{proposalId}?includeRemoved=true"));
        Assert.Equal("Accepted", arquivada.GetProperty("status").GetString());
        Assert.NotNull(arquivada.GetProperty("acceptedAt").GetString());
        Assert.True(arquivada.GetProperty("isDeleted").GetBoolean());
    }

    [Fact]
    public async Task A_lista_completa_e_pedida_e_nunca_herdada()
    {
        var (client, opportunityId, proposalId) = await AdministrativeProposalAsync("Lista");
        Assert.Equal(HttpStatusCode.OK,
            (await client.DeleteAsync($"/api/v1/proposals/{proposalId}?reason=Fora+de+circulacao")).StatusCode);

        var doDia = await ReadJson(
            await client.GetAsync($"/api/v1/proposals?opportunityId={opportunityId}"));
        Assert.Equal(0, doDia.GetProperty("total").GetInt32());

        var completa = await ReadJson(
            await client.GetAsync($"/api/v1/proposals?opportunityId={opportunityId}&includeRemoved=true"));
        Assert.Equal(1, completa.GetProperty("total").GetInt32());
        Assert.True(completa.GetProperty("items")[0].GetProperty("isDeleted").GetBoolean());
    }

    [Fact]
    public async Task Rascunho_orfao_sai_da_tabela()
    {
        var factory = CreateFactory();
        var (client, _, proposalId) = await AdministrativeProposalAsync("Orfao", factory);

        var resp = await client.DeleteAsync(
            $"/api/v1/proposals/{proposalId}?permanent=true&reason={Uri.EscapeDataString("Criada em teste de carga")}");

        Assert.Equal(HttpStatusCode.NoContent, resp.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.False(await db.Proposals.IgnoreQueryFilters().AnyAsync(x => x.Id == proposalId));

        Assert.False(await db.ProposalVersions.AnyAsync(x => x.Id == proposalId));

        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x =>
            x.Action == AuditActions.ProposalHardDelete && x.EntityId == proposalId.ToString()));
    }

    [Fact]
    public async Task Proposta_enviada_nao_sai_da_tabela_e_a_recusa_diz_por_que()
    {

        var (client, _, proposalId) = await AdministrativeProposalAsync("Enviada");
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);

        var resp = await client.DeleteAsync($"/api/v1/proposals/{proposalId}?permanent=true&reason=Limpeza");

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        var json = await ReadJson(resp);
        var blockers = json.GetProperty("blockers").EnumerateArray().Select(x => x.GetString()!).ToList();

        Assert.Contains(blockers, x => x.Contains("enviada", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(blockers, x => x.Contains("rascunho", StringComparison.OrdinalIgnoreCase));
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("alternative").GetString()));

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/proposals/{proposalId}")).StatusCode);
    }

    [Fact]
    public async Task Rascunho_que_originou_versao_nao_sai_da_tabela()
    {
        var (client, _, proposalId) = await AdministrativeProposalAsync("Origem");
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Created,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/revisions", new { reason = "Rodada 2" })).StatusCode);

        var resp = await client.DeleteAsync($"/api/v1/proposals/{proposalId}?permanent=true&reason=Limpeza");

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        var blockers = (await ReadJson(resp)).GetProperty("blockers")
            .EnumerateArray().Select(x => x.GetString()!).ToList();
        Assert.Contains(blockers, x => x.Contains("versao posterior", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Exclusao_definitiva_exige_motivo()
    {
        var (client, _, proposalId) = await AdministrativeProposalAsync("DefSemMotivo");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.DeleteAsync($"/api/v1/proposals/{proposalId}?permanent=true")).StatusCode);

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.GetAsync($"/api/v1/proposals/{proposalId}")).StatusCode);
    }

    [Fact]
    public async Task Comercial_cancela_mas_nao_administra_o_ciclo_de_vida()
    {

        var factory = CreateFactory();
        var admin = await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(admin, "Papeis Cia");
        var stageId = await CreateOpportunityStageAsync(admin, $"Pap {Guid.NewGuid():N}"[..18], 100);
        var opportunityId = await CreateOpportunityAsync(admin, companyId, stageId, "Negocio de papeis");
        var proposalId = await CreateProposalAsync(admin, opportunityId);
        Assert.Equal(HttpStatusCode.OK,
            (await admin.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);

        var comercial = await ClientForRoleAsync(factory, AuthRoles.Comercial, "ciclo-comercial@example.com");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await comercial.DeleteAsync($"/api/v1/proposals/{proposalId}?reason=Tentativa")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await comercial.PostAsync($"/api/v1/proposals/{proposalId}/restore", null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await comercial.GetAsync("/api/v1/proposals?includeRemoved=true")).StatusCode);

        Assert.Equal(
            HttpStatusCode.OK,
            (await comercial.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/cancel", new
            {
                reason = "Cliente pediu para parar"
            })).StatusCode);
    }
}
