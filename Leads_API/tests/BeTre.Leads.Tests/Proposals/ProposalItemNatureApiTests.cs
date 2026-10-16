using System.Net;
using System.Net.Http.Json;

public partial class IntegrationTests
{
    private async Task<(HttpClient Client, Guid OpportunityId)> ProposalContextAsync(string name)
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"{name} Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"{name} {Guid.NewGuid():N}"[..18], 99);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, $"Negocio {name}");
        return (client, opportunityId);
    }

    [Fact]
    public async Task Setup_mensalidade_e_piloto_sem_cobranca_na_mesma_proposta()
    {
        var (client, opportunityId) = await ProposalContextAsync("Misto");

        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/proposals", new
        {
            notes = "Proposta com naturezas mistas",
            items = new object[]
            {
                new { title = "Setup e implantacao", quantity = 1m, unitPrice = 12000m },
                new
                {
                    title = "Sustentacao mensal",
                    quantity = 1m,
                    unitPrice = 3000m,
                    nature = "Recurring",
                    recurrenceFrequency = "Monthly",
                    recurrenceInterval = 1,
                    recurrenceCycleCount = 12
                },
                new
                {
                    title = "Piloto do modulo de relatorios",
                    description = "Tres meses liberados em troca do case publicado",
                    nature = "NonFinancial",
                    consideration = "Case"
                }
            }
        });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var json = await ReadJson(resp);

        var items = json.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(3, items.Count);
        Assert.Equal(new[] { "OneTime", "Recurring", "NonFinancial" },
            items.Select(x => x.GetProperty("nature").GetString()).ToArray());

        Assert.Equal(15000m, json.GetProperty("totalCost").GetDecimal());

        var recorrente = items[1];
        Assert.Equal("Monthly", recorrente.GetProperty("recurrenceFrequency").GetString());
        Assert.Equal(12, recorrente.GetProperty("recurrenceCycleCount").GetInt32());
        Assert.False(recorrente.GetProperty("isIndefinite").GetBoolean());

        var semCobranca = items[2];
        Assert.Equal("Case", semCobranca.GetProperty("consideration").GetString());
        Assert.Equal(0m, semCobranca.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task Item_sem_cobranca_nao_precisa_de_quantidade_nem_preco()
    {

        var (client, opportunityId) = await ProposalContextAsync("SemValor");

        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/proposals", new
        {
            items = new object[]
            {
                new
                {
                    title = "Workshop de descoberta",
                    description = "Sessao gratuita em troca de indicacao",
                    nature = "NonFinancial",
                    consideration = "Referral"
                }
            }
        });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        Assert.Equal(0m, (await ReadJson(resp)).GetProperty("finalPrice").GetDecimal());
    }

    [Fact]
    public async Task Item_sem_cobranca_exige_a_contrapartida()
    {
        var (client, opportunityId) = await ProposalContextAsync("SemContrapartida");

        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/proposals", new
        {
            items = new object[]
            {
                new { title = "Piloto", description = "Tres meses", nature = "NonFinancial" }
            }
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("consideration", (await ReadJson(resp)).GetProperty("message").GetString());
    }

    [Fact]
    public async Task Recorrente_exige_frequencia()
    {
        var (client, opportunityId) = await ProposalContextAsync("SemFrequencia");

        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/proposals", new
        {
            items = new object[]
            {
                new { title = "Mensalidade", quantity = 1m, unitPrice = 500m, nature = "Recurring" }
            }
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("recurrenceFrequency", (await ReadJson(resp)).GetProperty("message").GetString());
    }

    [Fact]
    public async Task Natureza_desconhecida_e_recusada_em_vez_de_virar_a_primeira()
    {

        var (client, opportunityId) = await ProposalContextAsync("NaturezaInvalida");

        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/proposals", new
        {
            items = new object[]
            {
                new { title = "Item", quantity = 1m, unitPrice = 100m, nature = "Assinatura" }
            }
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var message = (await ReadJson(resp)).GetProperty("message").GetString() ?? string.Empty;
        Assert.Contains("nature", message);
        Assert.Contains("Recurring", message);
    }

    [Fact]
    public async Task Item_sem_natureza_continua_sendo_cobranca_unica()
    {

        var (client, opportunityId) = await ProposalContextAsync("Compat");

        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/proposals", new
        {
            items = new object[] { new { title = "Consultoria", quantity = 2m, unitPrice = 1500m } }
        });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal("OneTime", json.GetProperty("items")[0].GetProperty("nature").GetString());
        Assert.Equal(3000m, json.GetProperty("totalCost").GetDecimal());
    }

    [Fact]
    public async Task A_proposta_gerada_da_estimativa_traz_o_papel_como_descritivo()
    {

        var (client, opportunityId) = await ProposalContextAsync("DaEstimativa");
        var roleId = await CreateLaborRoleAsync(client, $"Arq {Guid.NewGuid():N}"[..20], "Senior");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 300m);
        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId, hours: 4m);

        var resp = await client.PostAsJsonAsync("/api/v1/proposals/from-estimate", new { estimateId });
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);

        var item = (await ReadJson(resp)).GetProperty("items")[0];
        Assert.Equal("OneTime", item.GetProperty("nature").GetString());
        Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("serviceCatalogItemName").GetString()));
    }
}
