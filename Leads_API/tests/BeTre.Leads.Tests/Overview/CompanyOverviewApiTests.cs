using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    private async Task<(HttpClient Client, Guid CompanyId)> CompanyWithHistoryAsync()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Conta 360 {Guid.NewGuid():N}"[..24]);
        return (client, companyId);
    }

    [Fact]
    public async Task Overview_da_conta_responde_a_primeira_pintura_de_uma_vez()
    {
        var (client, companyId) = await CompanyWithHistoryAsync();

        var contactId = await CreateContactAsync(client, companyId, "Decisor Principal");
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa 360 {Guid.NewGuid():N}"[..20], 61);
        var openId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio em aberto");
        var wonId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio ganho");

        (await client.PostAsJsonAsync($"/api/v1/opportunities/{wonId}/mark-won", new { }))
            .EnsureSuccessStatusCode();

        (await client.PostAsJsonAsync("/api/v1/activities", new
        {
            type = "Call",
            subject = "Follow-up da conta",
            dueAt = DateTime.UtcNow.AddDays(2),
            companyId
        })).EnsureSuccessStatusCode();

        var response = await client.GetAsync($"/api/v1/companies/{companyId}/overview");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var overview = await ReadJson(response);

        Assert.Equal(companyId, Guid.Parse(overview.GetProperty("id").GetString()!));

        var metrics = overview.GetProperty("metrics");
        Assert.Equal(1, metrics.GetProperty("contactCount").GetInt32());
        Assert.Equal(1, metrics.GetProperty("openOpportunityCount").GetInt32());
        Assert.Equal(1, metrics.GetProperty("wonOpportunityCount").GetInt32());
        Assert.Equal(1000m, metrics.GetProperty("openOpportunityValue").GetDecimal());
        Assert.Equal(1, metrics.GetProperty("openActivityCount").GetInt32());

        Assert.Contains(overview.GetProperty("contacts").EnumerateArray(),
            x => Guid.Parse(x.GetProperty("id").GetString()!) == contactId);
        Assert.Contains(overview.GetProperty("openOpportunities").EnumerateArray(),
            x => Guid.Parse(x.GetProperty("id").GetString()!) == openId);
        Assert.Contains(overview.GetProperty("closedOpportunities").EnumerateArray(),
            x => Guid.Parse(x.GetProperty("id").GetString()!) == wonId);
        Assert.Contains(overview.GetProperty("upcomingActivities").EnumerateArray(),
            x => x.GetProperty("subject").GetString() == "Follow-up da conta");

        Assert.Contains(overview.GetProperty("openOpportunities").EnumerateArray(),
            x => x.GetProperty("stageName").GetString() is { Length: > 0 });

        Assert.False(overview.TryGetProperty("timeline", out _));
    }

    [Fact]
    public async Task Overview_de_conta_sem_relacoes_devolve_zeros_e_listas_vazias()
    {
        var (client, companyId) = await CompanyWithHistoryAsync();

        var overview = await ReadJson(await client.GetAsync($"/api/v1/companies/{companyId}/overview"));
        var metrics = overview.GetProperty("metrics");

        Assert.Equal(0, metrics.GetProperty("contactCount").GetInt32());
        Assert.Equal(0m, metrics.GetProperty("openOpportunityValue").GetDecimal());

        Assert.NotEqual(JsonValueKind.Null, metrics.GetProperty("lastInteractionAt").ValueKind);

        Assert.Equal(JsonValueKind.Null, metrics.GetProperty("nextActivityAt").ValueKind);
        Assert.Empty(overview.GetProperty("contacts").EnumerateArray());
        Assert.Empty(overview.GetProperty("openOpportunities").EnumerateArray());
        Assert.Empty(overview.GetProperty("recentProposals").EnumerateArray());
    }

    [Fact]
    public async Task Overview_de_conta_densa_encurta_a_lista_sem_mentir_na_contagem()
    {
        var (client, companyId) = await CompanyWithHistoryAsync();
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa densa {Guid.NewGuid():N}"[..20], 62);

        for (var i = 0; i < 8; i++)
            await CreateOpportunityAsync(client, companyId, stageId, $"Negocio {i}");

        var overview = await ReadJson(await client.GetAsync($"/api/v1/companies/{companyId}/overview"));

        Assert.Equal(5, overview.GetProperty("openOpportunities").EnumerateArray().Count());
        Assert.Equal(8, overview.GetProperty("metrics").GetProperty("openOpportunityCount").GetInt32());
    }

    [Fact]
    public async Task Ultima_interacao_da_conta_inclui_o_que_aconteceu_no_negocio()
    {
        var (client, companyId) = await CompanyWithHistoryAsync();
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa rollup {Guid.NewGuid():N}"[..20], 63);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio com reuniao");

        (await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/timeline-events", new
        {
            type = "Meeting",
            channel = "Meeting",
            title = "Reuniao semanal",
            occurredAt = DateTime.UtcNow.AddMinutes(-10)
        })).EnsureSuccessStatusCode();

        var overview = await ReadJson(await client.GetAsync($"/api/v1/companies/{companyId}/overview"));

        Assert.NotEqual(
            JsonValueKind.Null,
            overview.GetProperty("metrics").GetProperty("lastInteractionAt").ValueKind);
    }

    [Fact]
    public async Task Overview_da_conta_exige_permissao_de_leitura_e_conta_existente()
    {
        var client = await AdminClientAsync();

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/v1/companies/{Guid.NewGuid()}/overview")).StatusCode);

        var anonymous = CreateFactory().CreateClient();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync($"/api/v1/companies/{Guid.NewGuid()}/overview")).StatusCode);
    }
}
