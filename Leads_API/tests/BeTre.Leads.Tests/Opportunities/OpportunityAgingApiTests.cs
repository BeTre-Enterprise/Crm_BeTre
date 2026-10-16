using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    private async Task<(HttpClient Client, Guid CompanyId, Guid StageId)> PipelineForAgingAsync(int? attentionDays)
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Aging {Guid.NewGuid():N}"[..24]);

        var stage = await client.PostAsJsonAsync("/api/v1/opportunity-stages", new
        {
            name = $"Aging {Guid.NewGuid():N}"[..20],
            sortOrder = 91,
            isActive = true,
            attentionDays
        });
        stage.EnsureSuccessStatusCode();
        var stageId = Guid.Parse((await ReadJson(stage)).GetProperty("id").GetString()!);

        return (client, companyId, stageId);
    }

    [Fact]
    public async Task Etapa_guarda_o_prazo_de_atencao_configurado()
    {
        var (client, _, stageId) = await PipelineForAgingAsync(30);

        var stages = await ReadJson(await client.GetAsync("/api/v1/opportunity-stages"));
        var stage = stages.EnumerateArray().Single(x => Guid.Parse(x.GetProperty("id").GetString()!) == stageId);

        Assert.Equal(30, stage.GetProperty("attentionDays").GetInt32());
    }

    [Fact]
    public async Task Etapa_sem_prazo_nao_produz_negocio_parado()
    {
        var (client, companyId, stageId) = await PipelineForAgingAsync(attentionDays: null);
        await CreateOpportunityAsync(client, companyId, stageId, "Negocio sem prazo de etapa");

        var stalled = await ReadJson(await client.GetAsync($"/api/v1/opportunities?companyId={companyId}&stalled=true"));

        Assert.Equal(0, stalled.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Negocio_recem_criado_nao_esta_parado_e_carrega_os_sinais()
    {
        var (client, companyId, stageId) = await PipelineForAgingAsync(30);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio novo");

        var list = await ReadJson(await client.GetAsync($"/api/v1/opportunities?companyId={companyId}"));
        var item = list.GetProperty("items").EnumerateArray()
            .Single(x => Guid.Parse(x.GetProperty("id").GetString()!) == opportunityId);

        Assert.Equal(0, item.GetProperty("daysInStage").GetInt32());
        Assert.False(item.GetProperty("isStalled").GetBoolean());

        Assert.True(item.GetProperty("hasNoNextStep").GetBoolean());
    }

    [Fact]
    public async Task Agendar_a_proxima_conversa_apaga_o_sinal_de_sem_proximo_passo()
    {
        var (client, companyId, stageId) = await PipelineForAgingAsync(30);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio com agenda");

        var semProximo = await ReadJson(
            await client.GetAsync($"/api/v1/opportunities?companyId={companyId}&withoutNextActivity=true"));
        Assert.Equal(1, semProximo.GetProperty("total").GetInt32());

        (await client.PostAsJsonAsync("/api/v1/activities", new
        {
            type = "Call",
            subject = "Retomar negociacao",
            dueAt = DateTime.UtcNow.AddDays(3),
            opportunityId
        })).EnsureSuccessStatusCode();

        var depois = await ReadJson(
            await client.GetAsync($"/api/v1/opportunities?companyId={companyId}&withoutNextActivity=true"));
        Assert.Equal(0, depois.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Fechamento_vencido_e_filtravel_no_servidor()
    {
        var (client, companyId, stageId) = await PipelineForAgingAsync(30);

        (await client.PostAsJsonAsync("/api/v1/opportunities", new
        {
            title = "Negocio vencido",
            companyId,
            stageId,
            expectedValue = 1000m,
            probability = 0.5m,
            expectedCloseDate = DateTime.UtcNow.AddDays(-10)
        })).EnsureSuccessStatusCode();

        await CreateOpportunityAsync(client, companyId, stageId, "Negocio sem data");

        var vencidos = await ReadJson(
            await client.GetAsync($"/api/v1/opportunities?companyId={companyId}&closeDateOverdue=true"));

        Assert.Equal(1, vencidos.GetProperty("total").GetInt32());
        Assert.Equal("Negocio vencido", vencidos.GetProperty("items")[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task Prazo_de_atencao_nao_muda_o_negocio()
    {
        var (client, companyId, stageId) = await PipelineForAgingAsync(1);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio observado");

        var before = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}"));

        await client.GetAsync($"/api/v1/opportunities?companyId={companyId}&stalled=true");
        await client.GetAsync($"/api/v1/opportunities?companyId={companyId}&stalled=true");

        var after = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}"));

        Assert.Equal(before.GetProperty("status").GetString(), after.GetProperty("status").GetString());
        Assert.Equal(before.GetProperty("stageId").GetString(), after.GetProperty("stageId").GetString());
        Assert.Equal(
            before.GetProperty("updatedAt").ValueKind,
            after.GetProperty("updatedAt").ValueKind);
    }

    [Fact]
    public async Task Mover_etapa_reinicia_o_aging_de_forma_auditavel()
    {
        var (client, companyId, stageId) = await PipelineForAgingAsync(30);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio que anda");

        var outraEtapa = await client.PostAsJsonAsync("/api/v1/opportunity-stages", new
        {
            name = $"Destino {Guid.NewGuid():N}"[..20],
            sortOrder = 92,
            isActive = true,
            attentionDays = 15
        });
        outraEtapa.EnsureSuccessStatusCode();
        var destinoId = Guid.Parse((await ReadJson(outraEtapa)).GetProperty("id").GetString()!);

        (await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/move-stage", new
        {
            stageId = destinoId,
            reason = "Cliente pediu proposta"
        })).EnsureSuccessStatusCode();

        var overview = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}/overview"));
        var metrics = overview.GetProperty("metrics");

        Assert.Equal(0, metrics.GetProperty("daysInCurrentStage").GetInt32());
        Assert.Equal(15, metrics.GetProperty("stageAttentionDays").GetInt32());
        Assert.False(metrics.GetProperty("isStalled").GetBoolean());

        var history = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}/stage-history"));
        Assert.Equal("Cliente pediu proposta", history[0].GetProperty("reason").GetString());
    }

    [Fact]
    public async Task Negocio_recem_criado_tem_a_propria_criacao_como_ultima_interacao()
    {
        var (client, companyId, stageId) = await PipelineForAgingAsync(30);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio sem historia");

        var metrics = (await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}/overview")))
            .GetProperty("metrics");

        Assert.Equal(0, metrics.GetProperty("daysSinceLastActivity").GetInt32());
        Assert.True(metrics.GetProperty("hasNoNextStep").GetBoolean());
        Assert.False(metrics.GetProperty("isCloseDateOverdue").GetBoolean());
    }
}
