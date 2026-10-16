using System.Net;
using System.Net.Http.Json;

public partial class IntegrationTests
{
    private async Task<(HttpClient Client, Guid EstimateId, Guid[] RoleIds)> CompositionAsync(string name)
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"{name} Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"{name} {Guid.NewGuid():N}"[..18], 95);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, $"Negocio {name}");

        var roles = new Guid[3];
        for (var i = 0; i < roles.Length; i++)
        {
            roles[i] = await CreateLaborRoleAsync(client, $"{name}{i} {Guid.NewGuid():N}"[..20], "Pleno");
            await CreateRateCardRateAsync(client, roles[i], hourlyRate: 100m + (i * 10));
        }

        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/estimates", new
        {
            notes = "Composicao ordenada",
            lines = new[]
            {
                new { laborRoleId = roles[0], description = "Descoberta", hours = 4m },
                new { laborRoleId = roles[1], description = "Entrega", hours = 8m },
                new { laborRoleId = roles[2], description = "Suporte", hours = 2m }
            }
        });

        resp.EnsureSuccessStatusCode();
        var estimateId = Guid.Parse((await ReadJson(resp)).GetProperty("id").GetString()!);
        return (client, estimateId, roles);
    }

    private static string[] Descriptions(System.Text.Json.JsonElement estimate) =>
        estimate.GetProperty("lines").EnumerateArray()
            .Select(x => x.GetProperty("description").GetString() ?? string.Empty)
            .ToArray();

    [Fact]
    public async Task A_composicao_e_lida_na_ordem_em_que_foi_montada()
    {
        var (client, estimateId, _) = await CompositionAsync("Ordem");

        var lido = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));
        Assert.Equal(new[] { "Descoberta", "Entrega", "Suporte" }, Descriptions(lido));
    }

    [Fact]
    public async Task Reordenar_muda_a_sequencia_e_nao_toca_em_preco_nem_horas()
    {
        var (client, estimateId, _) = await CompositionAsync("Arrasta");
        var antes = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));

        var ids = antes.GetProperty("lines").EnumerateArray()
            .Select(x => Guid.Parse(x.GetProperty("id").GetString()!))
            .ToArray();

        var resp = await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}/lines/order", new
        {
            lineIds = new[] { ids[2], ids[0], ids[1] },
            rowVersion = antes.GetProperty("rowVersion").GetString()
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var depois = await ReadJson(resp);

        Assert.Equal(new[] { "Suporte", "Descoberta", "Entrega" }, Descriptions(depois));

        Assert.Equal(
            antes.GetProperty("totalHours").GetDecimal(),
            depois.GetProperty("totalHours").GetDecimal());
        Assert.Equal(
            antes.GetProperty("finalPrice").GetDecimal(),
            depois.GetProperty("finalPrice").GetDecimal());

        Assert.Equal(
            new[] { "Suporte", "Descoberta", "Entrega" },
            Descriptions(await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"))));
    }

    [Fact]
    public async Task Ordem_incompleta_e_recusada()
    {

        var (client, estimateId, _) = await CompositionAsync("Parcial");
        var antes = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));
        var ids = antes.GetProperty("lines").EnumerateArray()
            .Select(x => Guid.Parse(x.GetProperty("id").GetString()!))
            .ToArray();

        var resp = await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}/lines/order", new
        {
            lineIds = new[] { ids[1], ids[0] },
            rowVersion = antes.GetProperty("rowVersion").GetString()
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("exatamente as linhas", (await ReadJson(resp)).GetProperty("message").GetString());

        Assert.Equal(
            new[] { "Descoberta", "Entrega", "Suporte" },
            Descriptions(await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"))));
    }

    [Fact]
    public async Task Id_de_outra_estimativa_e_recusado()
    {

        var (client, estimateId, _) = await CompositionAsync("Alheia");

        var outra = await ReadJson(await client.PostAsync($"/api/v1/estimates/{estimateId}/clone", null));
        var alheio = Guid.Parse(outra.GetProperty("lines")[0].GetProperty("id").GetString()!);

        var antes = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));
        var ids = antes.GetProperty("lines").EnumerateArray()
            .Select(x => Guid.Parse(x.GetProperty("id").GetString()!))
            .ToArray();

        var resp = await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}/lines/order", new
        {
            lineIds = new[] { ids[0], ids[1], alheio },
            rowVersion = antes.GetProperty("rowVersion").GetString()
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("exatamente as linhas", (await ReadJson(resp)).GetProperty("message").GetString());
    }

    [Fact]
    public async Task Ordem_com_id_repetido_e_recusada()
    {
        var (client, estimateId, _) = await CompositionAsync("Repetida");
        var antes = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));
        var ids = antes.GetProperty("lines").EnumerateArray()
            .Select(x => Guid.Parse(x.GetProperty("id").GetString()!))
            .ToArray();

        var resp = await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}/lines/order", new
        {
            lineIds = new[] { ids[0], ids[0], ids[1] },
            rowVersion = antes.GetProperty("rowVersion").GetString()
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("repetidos", (await ReadJson(resp)).GetProperty("message").GetString());
    }

    [Fact]
    public async Task Reordenar_sem_versao_e_recusado()
    {

        var (client, estimateId, _) = await CompositionAsync("SemVersao");
        var antes = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));
        var ids = antes.GetProperty("lines").EnumerateArray()
            .Select(x => Guid.Parse(x.GetProperty("id").GetString()!))
            .ToArray();

        var resp = await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}/lines/order", new
        {
            lineIds = new[] { ids[2], ids[1], ids[0] }
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("rowVersion", (await ReadJson(resp)).GetProperty("message").GetString());
    }

    [Fact]
    public async Task Reordenar_com_versao_obsoleta_da_conflito()
    {
        var (client, estimateId, _) = await CompositionAsync("Conflito");
        var antes = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));
        var ids = antes.GetProperty("lines").EnumerateArray()
            .Select(x => Guid.Parse(x.GetProperty("id").GetString()!))
            .ToArray();

        var resp = await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}/lines/order", new
        {
            lineIds = new[] { ids[2], ids[1], ids[0] },
            rowVersion = Convert.ToBase64String(new byte[] { 7, 7, 7, 7, 7, 7, 7, 7 })
        });

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);

        Assert.Equal(
            new[] { "Descoberta", "Entrega", "Suporte" },
            Descriptions(await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"))));
    }

    [Fact]
    public async Task Estimativa_aprovada_nao_e_reordenada()
    {

        var (client, estimateId, _) = await CompositionAsync("Aprovada");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/estimates/{estimateId}/approve", new { })).StatusCode);

        var atual = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));
        var ids = atual.GetProperty("lines").EnumerateArray()
            .Select(x => Guid.Parse(x.GetProperty("id").GetString()!))
            .ToArray();

        var resp = await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}/lines/order", new
        {
            lineIds = new[] { ids[2], ids[1], ids[0] },
            rowVersion = atual.GetProperty("rowVersion").GetString()
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Clone_e_proposta_herdam_a_ordem_da_composicao()
    {
        var (client, estimateId, _) = await CompositionAsync("Herda");
        var antes = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));
        var ids = antes.GetProperty("lines").EnumerateArray()
            .Select(x => Guid.Parse(x.GetProperty("id").GetString()!))
            .ToArray();

        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}/lines/order", new
        {
            lineIds = new[] { ids[1], ids[2], ids[0] },
            rowVersion = antes.GetProperty("rowVersion").GetString()
        })).StatusCode);

        var clone = await ReadJson(await client.PostAsync($"/api/v1/estimates/{estimateId}/clone", null));
        Assert.Equal(new[] { "Entrega", "Suporte", "Descoberta" }, Descriptions(clone));

        var proposta = await ReadJson(await client.PostAsJsonAsync("/api/v1/proposals/from-estimate", new { estimateId }));
        var titulos = proposta.GetProperty("items").EnumerateArray()
            .Select(x => x.GetProperty("title").GetString())
            .ToArray();

        Assert.Equal(new[] { "Entrega", "Suporte", "Descoberta" }, titulos);
    }
}
