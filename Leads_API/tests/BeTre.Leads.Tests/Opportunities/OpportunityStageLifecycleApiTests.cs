using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    private static async Task<Guid> CreateStageForLifecycleAsync(HttpClient client, int sortOrder)
    {
        var response = await client.PostAsJsonAsync("/api/v1/opportunity-stages", new
        {
            name = $"Ciclo {Guid.NewGuid():N}"[..20],
            sortOrder,
            isActive = true
        });

        response.EnsureSuccessStatusCode();
        return Guid.Parse((await ReadJson(response)).GetProperty("id").GetString()!);
    }

    [Fact]
    public async Task Etapa_nunca_usada_pode_ser_excluida_com_motivo()
    {
        var client = await AdminClientAsync();
        var stageId = await CreateStageForLifecycleAsync(client, 101);

        var deleted = await client.DeleteAsync(
            $"/api/v1/opportunity-stages/{stageId}?reason=Criada%20por%20engano");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/v1/opportunity-stages/{stageId}")).StatusCode);
    }

    [Fact]
    public async Task Exclusao_sem_motivo_e_recusada()
    {
        var client = await AdminClientAsync();
        var stageId = await CreateStageForLifecycleAsync(client, 102);

        var response = await client.DeleteAsync($"/api/v1/opportunity-stages/{stageId}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.GetAsync($"/api/v1/opportunity-stages/{stageId}")).StatusCode);
    }

    [Fact]
    public async Task Etapa_com_oportunidade_nao_e_apagada_e_o_conflito_diz_onde_ela_esta()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Ciclo {Guid.NewGuid():N}"[..24]);
        var stageId = await CreateStageForLifecycleAsync(client, 103);
        await CreateOpportunityAsync(client, companyId, stageId, "Negocio na etapa");

        var response = await client.DeleteAsync($"/api/v1/opportunity-stages/{stageId}?reason=Limpeza");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var error = await ReadJson(response);
        var message = error.GetProperty("message").GetString() ?? string.Empty;
        Assert.Contains("oportunidades", message);
        Assert.Contains("Inative-o", message);
    }

    [Fact]
    public async Task Oportunidade_excluida_logicamente_continua_impedindo_a_exclusao()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Ciclo {Guid.NewGuid():N}"[..24]);
        var stageId = await CreateStageForLifecycleAsync(client, 104);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio apagado");

        (await client.DeleteAsync($"/api/v1/opportunities/{opportunityId}")).EnsureSuccessStatusCode();

        var response = await client.DeleteAsync($"/api/v1/opportunity-stages/{stageId}?reason=Limpeza");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Etapa_que_so_aparece_no_historico_nao_e_apagada()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Ciclo {Guid.NewGuid():N}"[..24]);
        var origem = await CreateStageForLifecycleAsync(client, 105);
        var destino = await CreateStageForLifecycleAsync(client, 106);
        var opportunityId = await CreateOpportunityAsync(client, companyId, origem, "Negocio que andou");

        (await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/move-stage", new
        {
            stageId = destino,
            reason = "Avancou"
        })).EnsureSuccessStatusCode();

        var response = await client.DeleteAsync($"/api/v1/opportunity-stages/{origem}?reason=Nao%20uso%20mais");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(
            "historico de movimentacao",
            (await ReadJson(response)).GetProperty("message").GetString() ?? string.Empty);
    }

    [Fact]
    public async Task Etapa_inativa_sai_da_oferta_mas_continua_no_historico()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Ciclo {Guid.NewGuid():N}"[..24]);
        var stageId = await CreateStageForLifecycleAsync(client, 107);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio na etapa antiga");

        (await client.PostAsync($"/api/v1/opportunity-stages/{stageId}/deactivate", null))
            .EnsureSuccessStatusCode();

        var ativas = await ReadJson(await client.GetAsync("/api/v1/opportunity-stages?activeOnly=true"));
        Assert.DoesNotContain(
            ativas.EnumerateArray(),
            x => Guid.Parse(x.GetProperty("id").GetString()!) == stageId);

        var criacao = await client.PostAsJsonAsync("/api/v1/opportunities", new
        {
            title = "Negocio novo em etapa inativa",
            companyId,
            stageId,
            expectedValue = 1000m,
            probability = 0.5m
        });
        Assert.Equal(HttpStatusCode.BadRequest, criacao.StatusCode);

        var overview = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}/overview"));
        Assert.Equal(stageId, Guid.Parse(overview.GetProperty("stageId").GetString()!));
        Assert.False(string.IsNullOrWhiteSpace(overview.GetProperty("stageName").GetString()));
    }

    [Fact]
    public async Task Motivo_da_exclusao_fica_registrado_na_auditoria()
    {
        var client = await AdminClientAsync();
        var stageId = await CreateStageForLifecycleAsync(client, 108);

        (await client.DeleteAsync($"/api/v1/opportunity-stages/{stageId}?reason=Duplicada%20do%20funil%20novo"))
            .EnsureSuccessStatusCode();

        var audit = await client.GetAsync($"/api/v1/audit-logs?entityType=OpportunityStage&entityId={stageId}");
        audit.EnsureSuccessStatusCode();

        var deletion = (await ReadJson(audit)).GetProperty("items").EnumerateArray()
            .Single(x => x.GetProperty("action").GetString() == "OpportunityStageDelete");

        Assert.Contains("Duplicada do funil novo", deletion.GetProperty("metadataJson").GetString() ?? string.Empty);
    }
}
