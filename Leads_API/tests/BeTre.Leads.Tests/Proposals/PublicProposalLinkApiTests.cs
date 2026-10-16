using System.Net;
using System.Net.Http.Json;
using BeTre.Leads.Domain.CommercialAgreements;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public partial class IntegrationTests
{
    private async Task<(HttpClient Client, Guid ProposalId, string Token, Guid OpportunityId)> SharedProposalAsync(
        string name,
        WebApplicationFactory<Program>? factory = null,
        object[]? items = null)
    {
        var client = factory is null ? await AdminClientAsync() : await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(client, $"{name} Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"{name} {Guid.NewGuid():N}"[..18], 105);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, $"Negocio {name}");

        var created = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/proposals", new
        {
            validUntil = DateTime.UtcNow.AddDays(30),
            notes = "Condicoes desta rodada",
            items = items ?? [new { title = "Implantacao", quantity = 2m, unitPrice = 500m }]
        });
        created.EnsureSuccessStatusCode();
        var proposalId = Guid.Parse((await ReadJson(created)).GetProperty("id").GetString()!);

        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);

        var link = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/share-link", new { });
        Assert.Equal(HttpStatusCode.Created, link.StatusCode);
        var token = (await ReadJson(link)).GetProperty("token").GetString()!;

        return (client, proposalId, token, opportunityId);
    }

    private static HttpClient Anonymous(WebApplicationFactory<Program> factory) => factory.CreateClient();

    [Fact]
    public async Task O_link_abre_a_versao_sem_expor_o_que_e_interno()
    {
        var factory = CreateFactory();
        var (_, _, token, _) = await SharedProposalAsync("Publica", factory);

        var resp = await Anonymous(factory).GetAsync($"/api/v1/public/proposals/{token}");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);

        Assert.Equal("Publica Cia", json.GetProperty("companyName").GetString());
        Assert.Equal(1, json.GetProperty("version").GetInt32());
        Assert.Equal(1000m, json.GetProperty("finalPrice").GetDecimal());
        Assert.True(json.GetProperty("canDecide").GetBoolean());

        var raw = await resp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("markupPercent", raw);
        Assert.DoesNotContain("totalCost", raw);
        Assert.DoesNotContain("grossPrice", raw);
        Assert.DoesNotContain("opportunityId", raw);
        Assert.DoesNotContain("proposalId", raw);
        Assert.DoesNotContain("ownerUserId", raw);
    }

    [Fact]
    public async Task O_documento_publico_sai_em_html()
    {
        var factory = CreateFactory();
        var (_, _, token, _) = await SharedProposalAsync("Html", factory);

        var resp = await Anonymous(factory).GetAsync($"/api/v1/public/proposals/{token}/document.html");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Contains("PROPOSTA COMERCIAL", await resp.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Token_invalido_vencido_e_revogado_respondem_a_mesma_coisa()
    {

        var factory = CreateFactory();
        var (client, proposalId, token, _) = await SharedProposalAsync("Igual", factory);
        var anonymous = Anonymous(factory);

        var inexistente = await anonymous.GetAsync($"/api/v1/public/proposals/{Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await client.DeleteAsync($"/api/v1/proposals/{proposalId}/share-link?reason=Enviado+errado")).StatusCode);

        var revogado = await anonymous.GetAsync($"/api/v1/public/proposals/{token}");
        Assert.Equal(HttpStatusCode.NotFound, revogado.StatusCode);

        static async Task<string> Shape(HttpResponseMessage response)
        {
            var json = await ReadJson(response);
            return string.Join(
                '|',
                json.EnumerateObject()
                    .Where(x => x.Name is not ("requestId" or "traceId"))
                    .OrderBy(x => x.Name, StringComparer.Ordinal)
                    .Select(x => $"{x.Name}={x.Value}"));
        }

        Assert.Equal(await Shape(inexistente), await Shape(revogado));
    }

    [Fact]
    public async Task Rascunho_nao_ganha_link()
    {

        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Rascunho Publico Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"RP {Guid.NewGuid():N}"[..18], 106);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio em rascunho");
        var proposalId = await CreateProposalAsync(client, opportunityId);

        var resp = await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/share-link", new { });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Gerar_um_link_novo_fecha_o_anterior()
    {

        var factory = CreateFactory();
        var (client, proposalId, primeiro, _) = await SharedProposalAsync("Rotacao", factory);

        var segundo = (await ReadJson(
            await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/share-link", new { })))
            .GetProperty("token").GetString()!;

        Assert.NotEqual(primeiro, segundo);

        var anonymous = Anonymous(factory);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync($"/api/v1/public/proposals/{primeiro}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync($"/api/v1/public/proposals/{segundo}")).StatusCode);
    }

    [Fact]
    public async Task O_token_nao_e_guardado_em_lugar_nenhum()
    {

        var factory = CreateFactory();
        var (_, proposalId, token, _) = await SharedProposalAsync("Hash", factory);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

        var link = await db.ProposalShareLinks.AsNoTracking().SingleAsync(x => x.ProposalId == proposalId);
        Assert.NotEqual(token, link.TokenHash);
        Assert.Equal(64, link.TokenHash.Length);

        var auditoria = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EntityId == proposalId.ToString())
            .Select(x => (x.NewValuesJson ?? "") + (x.MetadataJson ?? ""))
            .ToListAsync();

        Assert.DoesNotContain(auditoria, entry => entry.Contains(token, StringComparison.Ordinal));
    }

    [Fact]
    public async Task O_cliente_aceita_pelo_link_e_o_acordo_nasce()
    {
        var factory = CreateFactory();
        var (client, proposalId, token, opportunityId) = await SharedProposalAsync("Aceite", factory);

        var resp = await Anonymous(factory).PostAsJsonAsync($"/api/v1/public/proposals/{token}/accept", new
        {
            name = "Fulano de Compras",
            email = "Fulano@Cliente.com",
            comment = "Aprovado em comite"
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("Accepted", (await ReadJson(resp)).GetProperty("decision").GetString());

        var proposta = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));
        Assert.Equal("Accepted", proposta.GetProperty("status").GetString());

        var acordo = await ReadJson(
            await client.GetAsync($"/api/v1/opportunities/{opportunityId}/commercial-agreement"));
        Assert.Equal("PublicLink", acordo.GetProperty("acceptanceMethod").GetString());
        Assert.Contains("Fulano de Compras", acordo.GetProperty("acceptanceContext").GetString());

        var status = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}/share-link"));
        Assert.Equal("fulano@cliente.com", status.GetProperty("decidedByEmail").GetString());
    }

    [Fact]
    public async Task Aceitar_duas_vezes_devolve_a_primeira_decisao()
    {

        var factory = CreateFactory();
        var (_, proposalId, token, _) = await SharedProposalAsync("Replay", factory);
        var anonymous = Anonymous(factory);

        var primeira = await ReadJson(await anonymous.PostAsJsonAsync(
            $"/api/v1/public/proposals/{token}/accept",
            new { name = "Fulano", email = "fulano@cliente.com" }));

        var segunda = await anonymous.PostAsJsonAsync(
            $"/api/v1/public/proposals/{token}/accept",
            new { name = "Outro Nome", email = "outro@cliente.com" });

        Assert.Equal(HttpStatusCode.OK, segunda.StatusCode);
        var repetida = await ReadJson(segunda);
        Assert.Equal("Accepted", repetida.GetProperty("decision").GetString());
        Assert.Equal(
            primeira.GetProperty("decidedAt").GetString(),
            repetida.GetProperty("decidedAt").GetString());

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        Assert.Equal(1, await db.CommercialAgreements.CountAsync(x => x.ProposalId == proposalId));

        var link = await db.ProposalShareLinks.AsNoTracking().SingleAsync(x => x.ProposalId == proposalId);
        Assert.Equal("Fulano", link.DecidedByName);
    }

    [Fact]
    public async Task A_recusa_exige_motivo()
    {

        var factory = CreateFactory();
        var (_, _, token, _) = await SharedProposalAsync("Recusa", factory);
        var anonymous = Anonymous(factory);

        Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.PostAsJsonAsync(
            $"/api/v1/public/proposals/{token}/reject",
            new { name = "Fulano", email = "fulano@cliente.com" })).StatusCode);

        var resp = await anonymous.PostAsJsonAsync(
            $"/api/v1/public/proposals/{token}/reject",
            new { name = "Fulano", email = "fulano@cliente.com", comment = "Fora do orcamento deste ano" });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("Rejected", (await ReadJson(resp)).GetProperty("decision").GetString());
    }

    [Fact]
    public async Task A_decisao_exige_identificacao()
    {
        var factory = CreateFactory();
        var (_, _, token, _) = await SharedProposalAsync("Anonimo", factory);

        Assert.Equal(HttpStatusCode.BadRequest, (await Anonymous(factory).PostAsJsonAsync(
            $"/api/v1/public/proposals/{token}/accept",
            new { name = "   ", email = "  " })).StatusCode);
    }

    [Fact]
    public async Task A_decisao_pelo_link_entra_na_timeline_e_no_audit()
    {
        var factory = CreateFactory();
        var (_, proposalId, token, opportunityId) = await SharedProposalAsync("Trilha", factory);

        Assert.Equal(HttpStatusCode.OK, (await Anonymous(factory).PostAsJsonAsync(
            $"/api/v1/public/proposals/{token}/accept",
            new { name = "Fulano", email = "fulano@cliente.com" })).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

        Assert.True(await db.TimelineEvents.AsNoTracking().AnyAsync(x =>
            x.OpportunityId == opportunityId && x.Channel == "PublicLink"));

        Assert.True(await db.AuditLogs.AsNoTracking().AnyAsync(x =>
            x.EntityId == proposalId.ToString()
            && x.MetadataJson != null
            && x.MetadataJson.Contains("PublicLink")));
    }

    [Fact]
    public async Task Proposta_ja_decidida_por_dentro_nao_e_decidida_de_novo_pelo_link()
    {

        var factory = CreateFactory();
        var (client, proposalId, token, _) = await SharedProposalAsync("Dentro", factory);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null)).StatusCode);

        var resp = await Anonymous(factory).PostAsJsonAsync(
            $"/api/v1/public/proposals/{token}/reject",
            new { name = "Fulano", email = "fulano@cliente.com", comment = "Mudei de ideia" });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        var proposta = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));
        Assert.Equal("Accepted", proposta.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Quem_administra_ve_o_estado_do_link_sem_o_token()
    {
        var factory = CreateFactory();
        var (client, proposalId, token, _) = await SharedProposalAsync("Estado", factory);

        Assert.Equal(HttpStatusCode.OK, (await Anonymous(factory).GetAsync($"/api/v1/public/proposals/{token}")).StatusCode);

        var resp = await client.GetAsync($"/api/v1/proposals/{proposalId}/share-link");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var status = await ReadJson(resp);
        Assert.True(status.GetProperty("isOpen").GetBoolean());
        Assert.Equal(1, status.GetProperty("viewCount").GetInt32());
        Assert.DoesNotContain(token, await resp.Content.ReadAsStringAsync());
    }
}
