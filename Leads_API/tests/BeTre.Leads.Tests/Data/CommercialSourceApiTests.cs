using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

public partial class IntegrationTests
{
    private async Task<HttpClient> AdminClientAsync()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));
        return client;
    }

    private async Task<Guid> CreateSourceAsync(HttpClient client, string code, string? name = null)
    {
        var response = await client.PostAsJsonAsync("/api/v1/commercial-sources", new
        {
            code,
            name = name ?? code,
            description = (string?)null,
            sortOrder = 0
        });

        response.EnsureSuccessStatusCode();
        return Guid.Parse((await ReadJson(response)).GetProperty("id").GetString()!);
    }

    [Fact]
    public async Task Origem_criada_aparece_na_listagem_de_ativas()
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        var id = await CreateSourceAsync(client, $"conectapr-{suffix}", $"ConectaPR {suffix}");

        var response = await client.GetAsync("/api/v1/commercial-sources?activeOnly=true");
        response.EnsureSuccessStatusCode();

        var ids = (await ReadJson(response)).EnumerateArray()
            .Select(x => x.GetProperty("id").GetString())
            .ToList();

        Assert.Contains(id.ToString(), ids);
    }

    [Fact]
    public async Task Codigo_e_normalizado_e_nao_aceita_duplicata_disfarcada()
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        var created = await client.PostAsJsonAsync("/api/v1/commercial-sources", new
        {
            code = $"Feira Tech {suffix}",
            name = $"Feira Tech {suffix}",
            description = "Feira anual de tecnologia.",
            sortOrder = 200
        });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal($"feira-tech-{suffix}", (await ReadJson(created)).GetProperty("code").GetString());

        var duplicate = await client.PostAsJsonAsync("/api/v1/commercial-sources", new
        {
            code = $"feira-tech-{suffix}",
            name = $"Feira Tech {suffix} (2)",
            sortOrder = 210
        });

        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
    }

    [Fact]
    public async Task Nome_repetido_e_recusado_mesmo_com_codigo_diferente()
    {

        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        var first = await client.PostAsJsonAsync("/api/v1/commercial-sources", new
        {
            code = $"radio-{suffix}",
            name = $"Radio {suffix}"
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/v1/commercial-sources", new
        {
            code = $"radio-am-{suffix}",
            name = $"Radio {suffix}"
        });

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Origem_inativa_sai_da_lista_ativa_e_nao_classifica_lead_novo()
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        var created = await client.PostAsJsonAsync("/api/v1/commercial-sources", new
        {
            code = $"panfleto-{suffix}",
            name = $"Panfleto {suffix}"
        });
        var sourceId = Guid.Parse((await ReadJson(created)).GetProperty("id").GetString()!);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/commercial-sources/{sourceId}/deactivate", null)).StatusCode);

        var active = await ReadJson(await client.GetAsync("/api/v1/commercial-sources?activeOnly=true"));
        Assert.DoesNotContain(active.EnumerateArray().Select(x => x.GetProperty("id").GetString()), id => id == sourceId.ToString());

        var lead = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Lead Origem Inativa",
            email = $"inativa.{suffix}@example.com",
            message = "Mensagem",
            consentAccepted = true,
            consentVersion = "v1",
            sourceId
        });

        Assert.Equal(HttpStatusCode.BadRequest, lead.StatusCode);
    }

    [Fact]
    public async Task Lead_referencia_a_origem_sem_perder_o_texto_livre()
    {
        var client = await AdminClientAsync();

        var sourceId = await CreateSourceAsync(client, $"indicacao-{Guid.NewGuid():N}"[..24], $"Indicacao {Guid.NewGuid():N}"[..24]);

        var created = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Lead Com Origem",
            email = $"origem.{Guid.NewGuid():N}@example.com",
            message = "Mensagem",
            consentAccepted = true,
            consentVersion = "v1",
            source = "Indicação do Joao",
            sourceId
        });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await ReadJson(created);

        Assert.Equal(sourceId.ToString(), body.GetProperty("sourceId").GetString());
        Assert.Equal("Indicação do Joao", body.GetProperty("source").GetString());
    }

    [Fact]
    public async Task Reativar_devolve_a_origem_a_lista_de_escolha()
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        var created = await client.PostAsJsonAsync("/api/v1/commercial-sources", new
        {
            code = $"podcast-{suffix}",
            name = $"Podcast {suffix}"
        });
        var sourceId = Guid.Parse((await ReadJson(created)).GetProperty("id").GetString()!);

        await client.PostAsync($"/api/v1/commercial-sources/{sourceId}/deactivate", null);
        var reactivated = await client.PostAsync($"/api/v1/commercial-sources/{sourceId}/activate", null);

        Assert.Equal(HttpStatusCode.OK, reactivated.StatusCode);
        Assert.True((await ReadJson(reactivated)).GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Atualizar_nao_muda_o_codigo_da_origem()
    {

        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        var created = await client.PostAsJsonAsync("/api/v1/commercial-sources", new
        {
            code = $"tv-{suffix}",
            name = $"TV {suffix}"
        });
        var sourceId = Guid.Parse((await ReadJson(created)).GetProperty("id").GetString()!);

        var updated = await client.PutAsJsonAsync($"/api/v1/commercial-sources/{sourceId}", new
        {
            code = "codigo-que-sera-ignorado",
            name = $"TV Aberta {suffix}",
            description = "Renomeada.",
            sortOrder = 300
        });

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var body = await ReadJson(updated);
        Assert.Equal($"tv-{suffix}", body.GetProperty("code").GetString());
        Assert.Equal($"TV Aberta {suffix}", body.GetProperty("name").GetString());
    }
}
