using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    private async Task<(HttpClient Client, Guid CompanyId, Guid StageId)> BoardFixtureAsync(int? attentionDays = null)
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Board {Guid.NewGuid():N}"[..24]);

        var stage = await client.PostAsJsonAsync("/api/v1/opportunity-stages", new
        {
            name = $"Board {Guid.NewGuid():N}"[..20],
            sortOrder = 95,
            isActive = true,
            attentionDays
        });
        stage.EnsureSuccessStatusCode();
        var stageId = Guid.Parse((await ReadJson(stage)).GetProperty("id").GetString()!);

        return (client, companyId, stageId);
    }

    private static async Task<JsonElement> BoardColumnAsync(HttpClient client, Guid stageId, string queryString = "")
    {
        var response = await client.GetAsync($"/api/v1/opportunities/board{queryString}");
        response.EnsureSuccessStatusCode();
        var board = await ReadJson(response);

        return board.GetProperty("columns").EnumerateArray()
            .Single(x => Guid.Parse(x.GetProperty("stageId").GetString()!) == stageId);
    }

    [Fact]
    public async Task Board_calcula_ponderado_e_recorrencia_no_servidor()
    {
        var (client, companyId, stageId) = await BoardFixtureAsync();

        var created = await client.PostAsJsonAsync("/api/v1/opportunities", new
        {
            title = "Negocio com termos",
            companyId,
            stageId,
            expectedValue = 10000m,
            probability = 0.5m
        });
        created.EnsureSuccessStatusCode();
        var opportunityId = Guid.Parse((await ReadJson(created)).GetProperty("id").GetString()!);

        (await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Mensalidade",
            nature = "Recurring",
            amount = 3000m,
            frequency = "Monthly",
            cycleCount = 12
        })).EnsureSuccessStatusCode();

        var column = await BoardColumnAsync(client, stageId, $"?companyId={companyId}");
        var metrics = column.GetProperty("metrics");

        Assert.Equal(1, metrics.GetProperty("count").GetInt32());
        Assert.Equal(10000m, metrics.GetProperty("expectedValueTotal").GetDecimal());
        Assert.Equal(5000m, metrics.GetProperty("weightedValueTotal").GetDecimal());

        Assert.Equal(3000m, metrics.GetProperty("mrrTotal").GetDecimal());
        Assert.Equal(36000m, metrics.GetProperty("arrTotal").GetDecimal());
        Assert.Equal(36000m, metrics.GetProperty("tcvTotal").GetDecimal());
        Assert.Equal(0, metrics.GetProperty("indeterminateTcvCount").GetInt32());
    }

    [Fact]
    public async Task Contrato_indeterminado_fica_fora_do_TCV_mas_e_contado()
    {
        var (client, companyId, stageId) = await BoardFixtureAsync();
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Assinatura sem fim");

        (await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Assinatura",
            nature = "Recurring",
            amount = 890m,
            frequency = "Monthly",
            isIndefinite = true
        })).EnsureSuccessStatusCode();

        var metrics = (await BoardColumnAsync(client, stageId, $"?companyId={companyId}")).GetProperty("metrics");

        Assert.Equal(0m, metrics.GetProperty("tcvTotal").GetDecimal());
        Assert.Equal(1, metrics.GetProperty("indeterminateTcvCount").GetInt32());
        Assert.Equal(890m, metrics.GetProperty("mrrTotal").GetDecimal());
    }

    [Fact]
    public async Task Filtro_do_board_reflete_nas_metricas_e_nao_so_nos_cartoes()
    {
        var (client, companyId, stageId) = await BoardFixtureAsync();

        var categoria = await client.PostAsJsonAsync("/api/v1/opportunity-categories", new
        {
            name = $"Cat {Guid.NewGuid():N}"[..18],
            isActive = true
        });
        categoria.EnsureSuccessStatusCode();
        var categoryId = Guid.Parse((await ReadJson(categoria)).GetProperty("id").GetString()!);

        (await client.PostAsJsonAsync("/api/v1/opportunities", new
        {
            title = "Com categoria",
            companyId,
            stageId,
            categoryId,
            expectedValue = 8000m,
            probability = 0.5m
        })).EnsureSuccessStatusCode();

        (await client.PostAsJsonAsync("/api/v1/opportunities", new
        {
            title = "Sem categoria",
            companyId,
            stageId,
            expectedValue = 2000m,
            probability = 0.5m
        })).EnsureSuccessStatusCode();

        var todos = (await BoardColumnAsync(client, stageId, $"?companyId={companyId}")).GetProperty("metrics");
        Assert.Equal(2, todos.GetProperty("count").GetInt32());
        Assert.Equal(10000m, todos.GetProperty("expectedValueTotal").GetDecimal());

        var filtrado = (await BoardColumnAsync(client, stageId, $"?companyId={companyId}&categoryId={categoryId}"))
            .GetProperty("metrics");
        Assert.Equal(1, filtrado.GetProperty("count").GetInt32());
        Assert.Equal(8000m, filtrado.GetProperty("expectedValueTotal").GetDecimal());
        Assert.Equal(4000m, filtrado.GetProperty("weightedValueTotal").GetDecimal());
    }

    [Fact]
    public async Task Limite_de_cartoes_nao_afeta_a_contagem_da_coluna()
    {
        var (client, companyId, stageId) = await BoardFixtureAsync();

        for (var i = 0; i < 5; i++)
            await CreateOpportunityAsync(client, companyId, stageId, $"Negocio {i}");

        var column = await BoardColumnAsync(client, stageId, $"?companyId={companyId}&columnLimit=2");

        Assert.Equal(2, column.GetProperty("items").GetArrayLength());
        Assert.Equal(5, column.GetProperty("totalCount").GetInt32());
        Assert.Equal(5, column.GetProperty("metrics").GetProperty("count").GetInt32());
    }

    [Fact]
    public async Task Board_traz_os_recortes_por_dono_e_por_categoria()
    {
        var (client, companyId, stageId) = await BoardFixtureAsync();
        await CreateOpportunityAsync(client, companyId, stageId, "Negocio do resumo");

        var response = await client.GetAsync($"/api/v1/opportunities/board?companyId={companyId}");
        response.EnsureSuccessStatusCode();
        var summary = (await ReadJson(response)).GetProperty("summary");

        Assert.Equal(1, summary.GetProperty("totalCount").GetInt32());
        Assert.True(summary.GetProperty("byOwner").GetArrayLength() >= 1);
        Assert.True(summary.GetProperty("byCategory").GetArrayLength() >= 1);
    }

    [Fact]
    public async Task Cartao_do_board_carrega_os_sinais_de_aging()
    {
        var (client, companyId, stageId) = await BoardFixtureAsync(attentionDays: 30);
        await CreateOpportunityAsync(client, companyId, stageId, "Negocio novo no board");

        var item = (await BoardColumnAsync(client, stageId, $"?companyId={companyId}"))
            .GetProperty("items")[0];

        Assert.Equal(0, item.GetProperty("daysInStage").GetInt32());
        Assert.False(item.GetProperty("isStalled").GetBoolean());
        Assert.True(item.GetProperty("hasNoNextStep").GetBoolean());
    }

    [Fact]
    public async Task Filtro_sem_proxima_atividade_funciona_no_board()
    {
        var (client, companyId, stageId) = await BoardFixtureAsync();
        var comAgenda = await CreateOpportunityAsync(client, companyId, stageId, "Com agenda");
        await CreateOpportunityAsync(client, companyId, stageId, "Sem agenda");

        (await client.PostAsJsonAsync("/api/v1/activities", new
        {
            type = "Call",
            subject = "Proxima conversa",
            dueAt = DateTime.UtcNow.AddDays(2),
            opportunityId = comAgenda
        })).EnsureSuccessStatusCode();

        var column = await BoardColumnAsync(
            client, stageId, $"?companyId={companyId}&withoutNextActivity=true");

        Assert.Equal(1, column.GetProperty("metrics").GetProperty("count").GetInt32());
        Assert.Equal("Sem agenda", column.GetProperty("items")[0].GetProperty("title").GetString());

        var semFiltro = await BoardColumnAsync(client, stageId, $"?companyId={companyId}");
        Assert.Equal(1, semFiltro.GetProperty("metrics").GetProperty("withoutNextStepCount").GetInt32());
    }

    [Fact]
    public async Task Board_responde_rapido_com_pipeline_grande()
    {
        var (client, companyId, stageId) = await BoardFixtureAsync();

        for (var i = 0; i < 60; i++)
        {
            (await client.PostAsJsonAsync("/api/v1/opportunities", new
            {
                title = $"Volume {i}",
                companyId,
                stageId,
                expectedValue = 1000m + i,
                probability = 0.5m
            })).EnsureSuccessStatusCode();
        }

        var stopwatch = Stopwatch.StartNew();
        var column = await BoardColumnAsync(client, stageId, $"?companyId={companyId}&columnLimit=20");
        stopwatch.Stop();

        Assert.Equal(60, column.GetProperty("metrics").GetProperty("count").GetInt32());
        Assert.Equal(20, column.GetProperty("items").GetArrayLength());

        Assert.True(
            stopwatch.ElapsedMilliseconds < 5000,
            $"Board demorou {stopwatch.ElapsedMilliseconds} ms com 60 negocios na coluna.");
    }
}
