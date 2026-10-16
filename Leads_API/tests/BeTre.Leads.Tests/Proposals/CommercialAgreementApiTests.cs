using System.Net;
using System.Net.Http.Json;
using BeTre.Leads.Domain.CommercialAgreements;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public partial class IntegrationTests
{
    private static async Task<Guid> UploadAttachmentAsync(
        HttpClient client,
        string entityType,
        Guid entityId,
        string fileName)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/attachments/metadata", new
        {
            entityType,
            entityId,
            fileName,
            contentType = "application/pdf",
            sizeBytes = 2048,
            storageKey = $"agreements/{Guid.NewGuid():N}/{fileName}"
        });

        resp.EnsureSuccessStatusCode();
        return Guid.Parse((await ReadJson(resp)).GetProperty("id").GetString()!);
    }

    private async Task<(HttpClient Client, Guid OpportunityId, Guid ProposalId)> AcceptedProposalAsync(
        string name,
        WebApplicationFactory<Program>? factory = null,
        object[]? items = null)
    {
        var client = factory is null ? await AdminClientAsync() : await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(client, $"{name} Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"{name} {Guid.NewGuid():N}"[..18], 101);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, $"Negocio {name}");

        var created = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/proposals", new
        {
            validUntil = DateTime.UtcNow.AddDays(30),
            notes = "Condicoes acordadas nesta rodada",
            items = items ?? [new { title = "Implantacao", quantity = 2m, unitPrice = 500m }]
        });
        created.EnsureSuccessStatusCode();
        var proposalId = Guid.Parse((await ReadJson(created)).GetProperty("id").GetString()!);

        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null)).StatusCode);

        return (client, opportunityId, proposalId);
    }

    [Fact]
    public async Task Aceite_congela_a_condicao_fechada()
    {
        var (client, opportunityId, proposalId) = await AcceptedProposalAsync("Acordo");

        var resp = await client.GetAsync($"/api/v1/opportunities/{opportunityId}/commercial-agreement");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var agreement = await ReadJson(resp);

        Assert.Equal(proposalId.ToString(), agreement.GetProperty("proposalId").GetString());
        Assert.Equal(1, agreement.GetProperty("versionNumber").GetInt32());
        Assert.Equal("Acordo Cia", agreement.GetProperty("companyName").GetString());
        Assert.Equal(1000m, agreement.GetProperty("finalPrice").GetDecimal());
        Assert.Equal("RecordedInternally", agreement.GetProperty("acceptanceMethod").GetString());
        Assert.NotNull(agreement.GetProperty("acceptedAt").GetString());
        Assert.Equal(1, agreement.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task O_acordo_nao_muda_quando_o_CRM_muda_em_volta()
    {

        var (client, opportunityId, _) = await AcceptedProposalAsync("Congelado");
        var antes = await ReadJson(
            await client.GetAsync($"/api/v1/opportunities/{opportunityId}/commercial-agreement"));

        var oportunidade = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}"));
        var companyId = Guid.Parse(oportunidade.GetProperty("companyId").GetString()!);
        var empresa = await ReadJson(await client.GetAsync($"/api/v1/companies/{companyId}"));

        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/v1/companies/{companyId}", new
        {
            name = "Outro Nome Depois do Fechamento SA",
            rowVersion = empresa.GetProperty("rowVersion").GetString()
        })).StatusCode);

        var depois = await ReadJson(
            await client.GetAsync($"/api/v1/opportunities/{opportunityId}/commercial-agreement"));

        Assert.Equal("Congelado Cia", depois.GetProperty("companyName").GetString());
        Assert.Equal(
            antes.GetProperty("finalPrice").GetDecimal(),
            depois.GetProperty("finalPrice").GetDecimal());
    }

    [Fact]
    public async Task Aceite_repetido_nao_cria_um_segundo_acordo()
    {

        var factory = CreateFactory();
        var (client, _, proposalId) = await AcceptedProposalAsync("Retry", factory);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsync($"/api/v1/proposals/{proposalId}/accept", null)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

        Assert.Equal(1, await db.CommercialAgreements.CountAsync(x => x.ProposalId == proposalId));
    }

    [Fact]
    public async Task O_acordo_guarda_termos_financeiros_e_nao_financeiros()
    {

        var (client, opportunityId, _) = await AcceptedProposalAsync("Misto", items:
        [
            new { title = "Setup", quantity = 1m, unitPrice = 3000m },
            new
            {
                title = "Sustentacao",
                quantity = 1m,
                unitPrice = 900m,
                nature = "Recurring",
                recurrenceFrequency = "Monthly",
                recurrenceInterval = 1
            },
            new
            {
                title = "Piloto assistido",
                description = "Acompanhamento do piloto durante 60 dias",
                quantity = 0m,
                unitPrice = 0m,
                nature = "NonFinancial",
                consideration = "Case"
            }
        ]);

        var agreement = await ReadJson(
            await client.GetAsync($"/api/v1/opportunities/{opportunityId}/commercial-agreement"));

        Assert.Equal(3, agreement.GetProperty("items").GetArrayLength());
        Assert.Equal(3000m, agreement.GetProperty("oneTimeTotal").GetDecimal());
        Assert.Equal(900m, agreement.GetProperty("recurringTotalPerCycle").GetDecimal());

        Assert.Equal(3900m, agreement.GetProperty("finalPrice").GetDecimal());

        var naoFinanceiro = agreement.GetProperty("items").EnumerateArray()
            .Single(x => x.GetProperty("nature").GetString() == "NonFinancial");
        Assert.Equal("Case", naoFinanceiro.GetProperty("consideration").GetString());
        Assert.Equal(0m, naoFinanceiro.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task O_acordo_aponta_para_a_versao_aceita_e_nao_para_a_primeira()
    {

        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Rodadas Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"Rod {Guid.NewGuid():N}"[..18], 102);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio de rodadas");

        var v1 = await CreateProposalAsync(client, opportunityId);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{v1}/send", new { sendEmail = false })).StatusCode);

        var v2Json = await ReadJson(await client.PostAsJsonAsync(
            $"/api/v1/proposals/{v1}/revisions", new { reason = "Rodada 2" }));
        var v2 = Guid.Parse(v2Json.GetProperty("id").GetString()!);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{v2}/send", new { sendEmail = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/proposals/{v2}/accept", null)).StatusCode);

        var agreement = await ReadJson(
            await client.GetAsync($"/api/v1/opportunities/{opportunityId}/commercial-agreement"));

        Assert.Equal(v2.ToString(), agreement.GetProperty("proposalId").GetString());
        Assert.Equal(2, agreement.GetProperty("versionNumber").GetInt32());
        Assert.Equal(v1.ToString(), agreement.GetProperty("proposalIdentityId").GetString());
    }

    [Fact]
    public async Task Negocio_sem_aceite_nao_tem_acordo()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Aberto Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"Ab {Guid.NewGuid():N}"[..18], 103);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio em aberto");
        var proposalId = await CreateProposalAsync(client, opportunityId);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/proposals/{proposalId}/send", new { sendEmail = false })).StatusCode);

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/v1/opportunities/{opportunityId}/commercial-agreement")).StatusCode);
    }

    [Fact]
    public async Task O_acordo_nao_tem_caminho_de_edicao()
    {

        var (client, opportunityId, _) = await AcceptedProposalAsync("SemEdicao");
        var agreement = await ReadJson(
            await client.GetAsync($"/api/v1/opportunities/{opportunityId}/commercial-agreement"));
        var id = Guid.Parse(agreement.GetProperty("id").GetString()!);

        Assert.Equal(
            HttpStatusCode.MethodNotAllowed,
            (await client.PutAsJsonAsync($"/api/v1/commercial-agreements/{id}", new { finalPrice = 1m })).StatusCode);
        Assert.Equal(
            HttpStatusCode.MethodNotAllowed,
            (await client.DeleteAsync($"/api/v1/commercial-agreements/{id}")).StatusCode);
    }

    [Fact]
    public async Task O_contrato_assinado_e_apontado_e_nao_substituido()
    {
        var factory = CreateFactory();
        var (client, opportunityId, _) = await AcceptedProposalAsync("Contrato", factory);
        var agreement = await ReadJson(
            await client.GetAsync($"/api/v1/opportunities/{opportunityId}/commercial-agreement"));
        var id = Guid.Parse(agreement.GetProperty("id").GetString()!);

        var attachmentId = await UploadAttachmentAsync(client, "Opportunity", opportunityId, "contrato.pdf");

        var vinculado = await client.PutAsJsonAsync(
            $"/api/v1/commercial-agreements/{id}/legal-document",
            new { attachmentId });
        Assert.Equal(HttpStatusCode.OK, vinculado.StatusCode);
        Assert.Equal(
            attachmentId.ToString(),
            (await ReadJson(vinculado)).GetProperty("legalDocumentAttachmentId").GetString());

        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync(
            $"/api/v1/commercial-agreements/{id}/legal-document", new { attachmentId })).StatusCode);

        var outro = await UploadAttachmentAsync(client, "Opportunity", opportunityId, "outro-contrato.pdf");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(
            $"/api/v1/commercial-agreements/{id}/legal-document", new { attachmentId = outro })).StatusCode);
    }

    [Fact]
    public async Task Anexo_de_outro_negocio_nao_e_vinculado_ao_acordo()
    {

        var factory = CreateFactory();
        var (client, opportunityId, _) = await AcceptedProposalAsync("Idor", factory);
        var agreement = await ReadJson(
            await client.GetAsync($"/api/v1/opportunities/{opportunityId}/commercial-agreement"));
        var id = Guid.Parse(agreement.GetProperty("id").GetString()!);

        var outraCompanyId = await CreateCompanyAsync(client, "Alheia Cia");
        var outroStageId = await CreateOpportunityStageAsync(client, $"Al {Guid.NewGuid():N}"[..18], 104);
        var outraOportunidade = await CreateOpportunityAsync(client, outraCompanyId, outroStageId, "Negocio alheio");
        var anexoAlheio = await UploadAttachmentAsync(client, "Opportunity", outraOportunidade, "alheio.pdf");

        var resp = await client.PutAsJsonAsync(
            $"/api/v1/commercial-agreements/{id}/legal-document",
            new { attachmentId = anexoAlheio });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        var depois = await ReadJson(await client.GetAsync($"/api/v1/commercial-agreements/{id}"));
        Assert.Null(depois.GetProperty("legalDocumentAttachmentId").GetString());
    }
}
