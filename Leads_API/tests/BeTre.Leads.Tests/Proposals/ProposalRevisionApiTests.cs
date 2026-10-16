using System.Net;
using System.Net.Http.Json;
using BeTre.Leads.Application.Auth;

public partial class IntegrationTests
{
    private async Task<(HttpClient Client, Guid OpportunityId, Guid ProposalId)> SentProposalAsync(
        string name)
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"{name} Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"{name} {Guid.NewGuid():N}"[..18], 96);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, $"Negocio {name}");
        var proposalId = await CreateProposalAsync(client, opportunityId);

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);

        return (client, opportunityId, proposalId);
    }

    [Fact]
    public async Task Proposta_enviada_nao_aceita_edicao()
    {
        var (client, _, proposalId) = await SentProposalAsync("Congelada");
        var antes = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));

        var resp = await client.PutAsJsonAsync($"/api/v1/proposals/{proposalId}", new
        {
            notes = "Tentativa de reescrever o que o cliente recebeu",
            items = new[] { new { title = "Outro item", quantity = 1m, unitPrice = 99m } }
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        var depois = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));
        Assert.Equal(
            antes.GetProperty("finalPrice").GetDecimal(),
            depois.GetProperty("finalPrice").GetDecimal());
        Assert.Equal("Sent", depois.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Nova_versao_nasce_rascunho_e_preserva_a_enviada()
    {
        var (client, _, proposalId) = await SentProposalAsync("Rodada");

        var resp = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/revisions", new
        {
            reason = "Cliente pediu escopo menor"
        });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var v2 = await ReadJson(resp);

        Assert.Equal(2, v2.GetProperty("version").GetInt32());
        Assert.Equal("Draft", v2.GetProperty("status").GetString());
        Assert.NotEqual(proposalId.ToString(), v2.GetProperty("id").GetString());

        var v1 = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));
        Assert.Equal("Sent", v1.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Nova_versao_e_editavel_sem_alcancar_a_anterior()
    {
        var (client, _, proposalId) = await SentProposalAsync("Editavel");
        var v1Antes = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));

        var v2 = await ReadJson(await client.PostAsJsonAsync(
            $"/api/v1/proposals/{proposalId}/revisions",
            new { reason = "Renegociacao" }));
        var v2Id = Guid.Parse(v2.GetProperty("id").GetString()!);

        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/v1/proposals/{v2Id}", new
        {
            notes = "Escopo reduzido",
            items = new[] { new { title = "Pacote enxuto", quantity = 1m, unitPrice = 300m } }
        })).StatusCode);

        var v1Depois = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));

        Assert.Equal(
            v1Antes.GetProperty("finalPrice").GetDecimal(),
            v1Depois.GetProperty("finalPrice").GetDecimal());
        Assert.Equal(
            v1Antes.GetProperty("items").GetArrayLength(),
            v1Depois.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task Rascunho_nao_origina_versao_nova()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Rascunho Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"Rasc {Guid.NewGuid():N}"[..18], 97);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio rascunho");
        var proposalId = await CreateProposalAsync(client, opportunityId);

        var resp = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/revisions", new
        {
            reason = "Motivo"
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains(
            "ja apresentada ao cliente",
            (await ReadJson(resp)).GetProperty("message").GetString());
    }

    [Fact]
    public async Task Nova_versao_exige_motivo()
    {
        var (client, _, proposalId) = await SentProposalAsync("SemMotivo");

        var resp = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/revisions", new
        {
            reason = "   "
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Versoes_do_negocio_saem_em_resumo_e_com_a_linhagem()
    {
        var (client, opportunityId, proposalId) = await SentProposalAsync("Historico");

        var v2 = await ReadJson(await client.PostAsJsonAsync(
            $"/api/v1/proposals/{proposalId}/revisions",
            new { reason = "Segunda rodada" }));

        var versoes = await ReadJson(
            await client.GetAsync($"/api/v1/opportunities/{opportunityId}/proposals/versions"));

        var items = versoes.EnumerateArray().ToList();
        Assert.Equal(2, items.Count);

        Assert.Equal(1, items[0].GetProperty("version").GetInt32());
        Assert.Equal(2, items[1].GetProperty("version").GetInt32());
        Assert.Equal("Sent", items[0].GetProperty("status").GetString());

        Assert.Equal(proposalId.ToString(), items[1].GetProperty("derivedFromProposalId").GetString());
        Assert.Equal("Segunda rodada", items[1].GetProperty("revisionReason").GetString());
        Assert.Equal(v2.GetProperty("id").GetString(), items[1].GetProperty("id").GetString());

        Assert.False(items[0].TryGetProperty("items", out _));
        Assert.False(items[0].TryGetProperty("sections", out _));
    }

    [Fact]
    public async Task Proposta_recusada_origina_versao_nova()
    {

        var (client, _, proposalId) = await SentProposalAsync("Recusada");

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(
            $"/api/v1/proposals/{proposalId}/reject",
            new { reason = "Preco acima do orcamento" })).StatusCode);

        var resp = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/revisions", new
        {
            reason = "Proposta revisada apos recusa"
        });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);

        var v1 = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));
        Assert.Equal("Rejected", v1.GetProperty("status").GetString());
        Assert.Equal("Preco acima do orcamento", v1.GetProperty("rejectedReason").GetString());
    }

    [Fact]
    public async Task Quem_le_proposta_nao_abre_versao_nova()
    {
        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(adminClient, "Rbac Proposta");
        var stageId = await CreateOpportunityStageAsync(adminClient, $"RbacP {Guid.NewGuid():N}"[..18], 98);
        var opportunityId = await CreateOpportunityAsync(adminClient, companyId, stageId, "Negocio rbac");
        var proposalId = await CreateProposalAsync(adminClient, opportunityId);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync(
            $"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);

        var leitura = await ClientForRoleAsync(factory, AuthRoles.Leitura, "proposal-revision@example.com");

        Assert.Equal(HttpStatusCode.Forbidden, (await leitura.PostAsJsonAsync(
            $"/api/v1/proposals/{proposalId}/revisions", new { reason = "Tentativa" })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await leitura.GetAsync(
            $"/api/v1/opportunities/{opportunityId}/proposals/versions")).StatusCode);
    }
}
