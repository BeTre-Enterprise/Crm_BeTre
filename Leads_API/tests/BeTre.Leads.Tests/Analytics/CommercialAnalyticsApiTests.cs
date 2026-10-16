using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    [Fact]
    public async Task Sem_negocio_fechado_a_taxa_de_ganho_chega_nula_ao_cliente()
    {

        var client = await AdminClientAsync();

        var response = await client.GetFromJsonAsync<JsonElement>("/api/v1/analytics/conversion");
        var winRate = response.GetProperty("winRate");

        Assert.Equal(JsonValueKind.Null, winRate.GetProperty("value").ValueKind);
        Assert.Equal(0, winRate.GetProperty("denominator").GetInt32());
    }

    [Fact]
    public async Task A_taxa_carrega_numerador_e_denominador()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client);
        var stageId = await CreateOpportunityStageAsync(client, "Prospecção", 1);

        var won = await CreateOpportunityAsync(client, companyId, stageId, "Ganho");
        var lost = await CreateOpportunityAsync(client, companyId, stageId, "Perdido");

        (await client.PostAsJsonAsync($"/api/v1/opportunities/{won}/mark-won", new { wonValue = 10_000m }))
            .EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync($"/api/v1/opportunities/{lost}/mark-lost", new
        {
            lossReasonId = await CreateLossReasonAsync(client),
            reason = "Preço"
        })).EnsureSuccessStatusCode();

        var response = await client.GetFromJsonAsync<JsonElement>("/api/v1/analytics/conversion");
        var winRate = response.GetProperty("winRate");

        Assert.Equal(1, winRate.GetProperty("numerator").GetInt32());
        Assert.Equal(2, winRate.GetProperty("denominator").GetInt32());
        Assert.Equal(0.5m, winRate.GetProperty("value").GetDecimal());
    }

    [Fact]
    public async Task O_filtro_por_responsavel_muda_numerador_e_denominador_juntos()
    {

        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client);
        var stageId = await CreateOpportunityStageAsync(client, "Prospecção", 1);
        var outsider = Guid.NewGuid();

        var won = await CreateOpportunityAsync(client, companyId, stageId, "Ganho");
        (await client.PostAsJsonAsync($"/api/v1/opportunities/{won}/mark-won", new { wonValue = 10_000m }))
            .EnsureSuccessStatusCode();

        var filtered = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/analytics/conversion?ownerId={outsider}");

        Assert.Equal(0, filtered.GetProperty("winRate").GetProperty("denominator").GetInt32());
        Assert.Equal(JsonValueKind.Null, filtered.GetProperty("winRate").GetProperty("value").ValueKind);
    }

    [Fact]
    public async Task O_pipeline_declara_quantos_negocios_ficaram_fora_do_TCV()
    {

        var client = await AdminClientAsync();

        var response = await client.GetFromJsonAsync<JsonElement>("/api/v1/analytics/pipeline");

        Assert.True(response.TryGetProperty("tcvIndeterminateCount", out _));
        Assert.True(response.TryGetProperty("weightedPipeline", out _));
    }

    [Fact]
    public async Task Sem_probabilidade_estimada_o_ponderado_nao_vira_o_bruto()
    {

        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client);
        var stageId = await CreateOpportunityStageAsync(client, "Prospecção", 1);

        (await client.PostAsJsonAsync("/api/v1/opportunities", new
        {
            title = "Sem probabilidade",
            companyId,
            stageId,
            expectedValue = 50_000m
        })).EnsureSuccessStatusCode();

        var response = await client.GetFromJsonAsync<JsonElement>("/api/v1/analytics/pipeline");

        Assert.Equal(50_000m, response.GetProperty("openValue").GetDecimal());
        Assert.Equal(JsonValueKind.Null, response.GetProperty("weightedPipeline").ValueKind);
    }

    [Fact]
    public async Task O_periodo_invertido_e_recusado_em_vez_de_devolver_vazio()
    {
        var client = await AdminClientAsync();

        var response = await client.GetAsync(
            "/api/v1/analytics/pipeline?from=2026-12-31T00:00:00Z&to=2026-01-01T00:00:00Z");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_resposta_declara_o_fuso_em_que_o_periodo_foi_lido()
    {

        var client = await AdminClientAsync();

        var padrao = await client.GetFromJsonAsync<JsonElement>("/api/v1/analytics/pipeline");
        Assert.Equal("America/Sao_Paulo", padrao.GetProperty("timeZoneId").GetString());

        var pedido = await client.GetFromJsonAsync<JsonElement>(
            "/api/v1/analytics/pipeline?timeZoneId=Europe/Lisbon");
        Assert.Equal("Europe/Lisbon", pedido.GetProperty("timeZoneId").GetString());

        var invalido = await client.GetFromJsonAsync<JsonElement>(
            "/api/v1/analytics/pipeline?timeZoneId=Nao/Existe");
        Assert.Equal("America/Sao_Paulo", invalido.GetProperty("timeZoneId").GetString());
    }

    [Fact]
    public async Task Volume_representativo_nao_multiplica_consultas_por_negocio()
    {

        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client);
        var prospect = await CreateOpportunityStageAsync(client, "Prospecção", 1);
        var proposal = await CreateOpportunityStageAsync(client, "Proposta", 2);

        for (var index = 0; index < 60; index++)
        {
            var id = await CreateOpportunityAsync(client, companyId, prospect, $"Negócio {index:000}");

            if (index % 3 == 0)
            {
                (await client.PostAsJsonAsync($"/api/v1/opportunities/{id}/move-stage",
                    new { stageId = proposal })).EnsureSuccessStatusCode();
            }
        }

        var pipeline = await client.GetFromJsonAsync<JsonElement>("/api/v1/analytics/pipeline");

        Assert.Equal(60, pipeline.GetProperty("openCount").GetInt32());

        var stages = pipeline.GetProperty("stages").EnumerateArray().ToList();
        Assert.Equal(2, stages.Count);

        var prospectStage = stages.Single(stage => stage.GetProperty("stageId").GetGuid() == prospect);
        Assert.Equal(20, prospectStage.GetProperty("timeInStage").GetProperty("sampleSize").GetInt32());
        Assert.Equal(40, prospectStage.GetProperty("openCount").GetInt32());
    }
}
