using System.Net;
using System.Net.Http.Json;

public partial class IntegrationTests
{
    [Theory]
    [InlineData("opportunity-loss-reasons")]
    [InlineData("lead-disqualification-reasons")]
    public async Task Catalogo_de_motivo_recusa_codigo_duplicado_disfarcado(string route)
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        var created = await client.PostAsJsonAsync($"/api/v1/{route}", new
        {
            code = $"Sem Verba {suffix}",
            name = $"Sem verba {suffix}"
        });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal($"sem-verba-{suffix}", (await ReadJson(created)).GetProperty("code").GetString());

        var duplicate = await client.PostAsJsonAsync($"/api/v1/{route}", new
        {
            code = $"sem-verba-{suffix}",
            name = $"Sem verba {suffix} (2)"
        });

        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
    }

    [Theory]
    [InlineData("opportunity-loss-reasons")]
    [InlineData("lead-disqualification-reasons")]
    public async Task Motivo_inativado_volta_pela_propria_tela(string route)
    {
        var client = await AdminClientAsync();
        var id = await CreateReasonAsync(client, route);

        Assert.False((await ReadJson(await client.PostAsync($"/api/v1/{route}/{id}/deactivate", null)))
            .GetProperty("isActive").GetBoolean());

        Assert.True((await ReadJson(await client.PostAsync($"/api/v1/{route}/{id}/activate", null)))
            .GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Os_dois_catalogos_aceitam_o_mesmo_codigo_sem_colidir()
    {

        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        var loss = await client.PostAsJsonAsync("/api/v1/opportunity-loss-reasons", new
        {
            code = $"sem-fit-{suffix}",
            name = $"Sem fit {suffix}"
        });
        var disqualification = await client.PostAsJsonAsync("/api/v1/lead-disqualification-reasons", new
        {
            code = $"sem-fit-{suffix}",
            name = $"Sem fit {suffix}"
        });

        Assert.Equal(HttpStatusCode.Created, loss.StatusCode);
        Assert.Equal(HttpStatusCode.Created, disqualification.StatusCode);
        Assert.NotEqual(
            (await ReadJson(loss)).GetProperty("id").GetString(),
            (await ReadJson(disqualification)).GetProperty("id").GetString());
    }

    [Fact]
    public async Task Perder_oportunidade_exige_motivo_estruturado()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Empresa Motivo");
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa {Guid.NewGuid():N}"[..20], 900);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio Motivo");

        var withoutReason = await client.PostAsJsonAsync(
            $"/api/v1/opportunities/{opportunityId}/mark-lost", new { reason = "cliente sumiu" });
        Assert.Equal(HttpStatusCode.BadRequest, withoutReason.StatusCode);

        var unknownReason = await client.PostAsJsonAsync(
            $"/api/v1/opportunities/{opportunityId}/mark-lost",
            new { lossReasonId = Guid.NewGuid(), reason = "cliente sumiu" });
        Assert.Equal(HttpStatusCode.BadRequest, unknownReason.StatusCode);

        var lossReasonId = await CreateLossReasonAsync(client);
        var accepted = await client.PostAsJsonAsync(
            $"/api/v1/opportunities/{opportunityId}/mark-lost",
            new { lossReasonId, reason = "Concorrente entregou por menos" });

        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        var body = await ReadJson(accepted);

        Assert.Equal(lossReasonId.ToString(), body.GetProperty("lossReasonId").GetString());
        Assert.Equal("Concorrente entregou por menos", body.GetProperty("lostReason").GetString());
    }

    [Fact]
    public async Task Motivo_inativo_nao_fecha_oportunidade_nova()
    {

        var client = await AdminClientAsync();
        var lossReasonId = await CreateLossReasonAsync(client);
        await client.PostAsync($"/api/v1/opportunity-loss-reasons/{lossReasonId}/deactivate", null);

        var companyId = await CreateCompanyAsync(client, "Empresa Motivo Inativo");
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa {Guid.NewGuid():N}"[..20], 901);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio Inativo");

        var response = await client.PostAsJsonAsync(
            $"/api/v1/opportunities/{opportunityId}/mark-lost", new { lossReasonId, reason = "tarde demais" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Desqualificar_lead_exige_motivo_do_catalogo_de_desqualificacao()
    {
        var client = await AdminClientAsync();

        var created = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Lead Desqualificado",
            email = $"desq.{Guid.NewGuid():N}@example.com",
            message = "Mensagem",
            consentAccepted = true,
            consentVersion = "v1"
        });
        var leadId = Guid.Parse((await ReadJson(created)).GetProperty("id").GetString()!);

        var lossReasonId = await CreateLossReasonAsync(client);
        var wrongCatalog = await client.PostAsJsonAsync(
            $"/api/v1/admin/leads/{leadId}/discard",
            new { disqualificationReasonId = lossReasonId, reason = "nao serve" });
        Assert.Equal(HttpStatusCode.BadRequest, wrongCatalog.StatusCode);

        var disqualificationReasonId = await CreateDisqualificationReasonAsync(client);
        var accepted = await client.PostAsJsonAsync(
            $"/api/v1/admin/leads/{leadId}/discard",
            new { disqualificationReasonId, reason = "Contato de estudante" });

        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        var body = await ReadJson(accepted);
        Assert.Equal("Contato de estudante", body.GetProperty("discardReason").GetString());
    }
}
