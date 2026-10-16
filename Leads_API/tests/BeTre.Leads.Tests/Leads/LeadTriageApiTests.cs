using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    private async Task<Guid> CreateTriageLeadAsync(
        HttpClient client,
        string name,
        object? extra = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["name"] = name,
            ["email"] = $"{Guid.NewGuid():N}@exemplo.com",
            ["message"] = "Preciso de um orcamento para um aplicativo.",
            ["consentAccepted"] = true,
        };

        foreach (var property in (extra ?? new { }).GetType().GetProperties())
            payload[property.Name] = property.GetValue(extra);

        var response = await client.PostAsJsonAsync("/api/v1/admin/leads", payload);
        response.EnsureSuccessStatusCode();
        return Guid.Parse((await ReadJson(response)).GetProperty("id").GetString()!);
    }

    [Fact]
    public async Task Lead_novo_nasce_em_prioridade_normal_e_ja_pontuado()
    {

        var client = await AdminClientAsync();

        var id = await CreateTriageLeadAsync(client, "Lead recem-chegado");

        var response = await client.GetAsync($"/api/v1/admin/leads/{id}");
        response.EnsureSuccessStatusCode();
        var lead = await ReadJson(response);

        Assert.Equal("Normal", lead.GetProperty("priority").GetString());
        Assert.True(lead.GetProperty("score").GetInt32() > 0);
        Assert.True(lead.GetProperty("scoreVersion").GetInt32() > 0);
    }

    [Fact]
    public async Task Prioridade_muda_por_endereco_proprio_e_nao_mexe_no_score()
    {
        var client = await AdminClientAsync();
        var id = await CreateTriageLeadAsync(client, "Lead priorizado");

        var before = (await ReadJson(await client.GetAsync($"/api/v1/admin/leads/{id}")))
            .GetProperty("score").GetInt32();

        var response = await client.PutAsJsonAsync(
            $"/api/v1/admin/leads/{id}/priority",
            new { priority = "Urgent" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await ReadJson(response);
        Assert.Equal("Urgent", updated.GetProperty("priority").GetString());
        Assert.Equal(before, updated.GetProperty("score").GetInt32());
    }

    [Fact]
    public async Task Prioridade_invalida_e_recusada()
    {
        var client = await AdminClientAsync();
        var id = await CreateTriageLeadAsync(client, "Lead com prioridade errada");

        var response = await client.PutAsJsonAsync(
            $"/api/v1/admin/leads/{id}/priority",
            new { priority = "Imediatissima" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Mudanca_de_prioridade_e_auditada_como_tal()
    {

        var client = await AdminClientAsync();
        var id = await CreateTriageLeadAsync(client, "Lead auditado");

        (await client.PutAsJsonAsync($"/api/v1/admin/leads/{id}/priority", new { priority = "High" }))
            .EnsureSuccessStatusCode();

        var audit = await client.GetAsync($"/api/v1/audit-logs?entityType=Lead&entityId={id}");
        audit.EnsureSuccessStatusCode();

        var actions = (await ReadJson(audit)).GetProperty("items").EnumerateArray()
            .Select(x => x.GetProperty("action").GetString())
            .ToList();

        Assert.Contains("LeadPriorityChange", actions);
    }

    [Fact]
    public async Task O_score_e_explicado_campo_a_campo_e_a_soma_confere()
    {
        var client = await AdminClientAsync();
        var id = await CreateTriageLeadAsync(client, "Lead explicado", new
        {
            phone = "41999999999",
            company = "Acme Ltda",
            service = "Aplicativo",
        });

        var response = await client.GetAsync($"/api/v1/admin/leads/{id}/score");
        response.EnsureSuccessStatusCode();
        var explanation = await ReadJson(response);

        var components = explanation.GetProperty("components").EnumerateArray().ToList();

        var keys = components.Select(x => x.GetProperty("component").GetString()).ToList();
        Assert.Equal(
            new[] { "fit", "intent", "interaction", "potential", "recency", "source" },
            keys.OrderBy(x => x, StringComparer.Ordinal).ToArray());

        Assert.Equal(
            components.Sum(x => x.GetProperty("points").GetInt32()),
            explanation.GetProperty("total").GetInt32());

        Assert.Equal(100, explanation.GetProperty("maxTotal").GetInt32());

        foreach (var component in components)
        {
            Assert.False(string.IsNullOrWhiteSpace(component.GetProperty("reason").GetString()));
            Assert.True(component.GetProperty("points").GetInt32() <= component.GetProperty("maxPoints").GetInt32());
        }
    }

    [Fact]
    public async Task Explicar_o_score_nao_grava_nada()
    {

        var client = await AdminClientAsync();
        var id = await CreateTriageLeadAsync(client, "Lead so de leitura");

        var before = await ReadJson(await client.GetAsync($"/api/v1/admin/leads/{id}"));

        (await client.GetAsync($"/api/v1/admin/leads/{id}/score")).EnsureSuccessStatusCode();

        var after = await ReadJson(await client.GetAsync($"/api/v1/admin/leads/{id}"));

        Assert.Equal(
            before.GetProperty("scoreUpdatedAt").GetString(),
            after.GetProperty("scoreUpdatedAt").GetString());
        Assert.Equal(before.GetProperty("score").GetInt32(), after.GetProperty("score").GetInt32());
    }

    [Fact]
    public async Task Editar_o_lead_recalcula_o_score()
    {

        var client = await AdminClientAsync();
        var id = await CreateTriageLeadAsync(client, "Lead sem empresa");

        var before = (await ReadJson(await client.GetAsync($"/api/v1/admin/leads/{id}")))
            .GetProperty("score").GetInt32();

        var detail = await ReadJson(await client.GetAsync($"/api/v1/admin/leads/{id}"));
        var update = await client.PutAsJsonAsync($"/api/v1/admin/leads/{id}", new
        {
            name = detail.GetProperty("name").GetString(),
            email = detail.GetProperty("email").GetString(),
            message = detail.GetProperty("message").GetString(),
            consentAccepted = true,
            company = "Empresa Que Apareceu",
            phone = "41999999999",
        });
        update.EnsureSuccessStatusCode();

        Assert.True((await ReadJson(update)).GetProperty("score").GetInt32() > before);
    }

    [Fact]
    public async Task A_fila_filtra_e_ordena_por_prioridade_e_score()
    {
        var client = await AdminClientAsync();

        var plain = await CreateTriageLeadAsync(client, "Lead simples");
        var rich = await CreateTriageLeadAsync(client, "Lead completo", new
        {
            phone = "41999999999",
            company = "Acme Ltda",
            service = "Aplicativo",
            subject = "Orcamento",
        });

        (await client.PutAsJsonAsync($"/api/v1/admin/leads/{plain}/priority", new { priority = "Urgent" }))
            .EnsureSuccessStatusCode();

        var byPriority = await client.GetAsync("/api/v1/admin/leads?priority=Urgent&pageSize=100");
        byPriority.EnsureSuccessStatusCode();
        var urgentIds = Ids(await ReadJson(byPriority));
        Assert.Contains(plain.ToString(), urgentIds);
        Assert.DoesNotContain(rich.ToString(), urgentIds);

        var richScore = (await ReadJson(await client.GetAsync($"/api/v1/admin/leads/{rich}")))
            .GetProperty("score").GetInt32();

        var byScore = await client.GetAsync($"/api/v1/admin/leads?minScore={richScore}&sortBy=score&sortDir=desc&pageSize=100");
        byScore.EnsureSuccessStatusCode();
        var scoredIds = Ids(await ReadJson(byScore));
        Assert.Contains(rich.ToString(), scoredIds);

        Assert.DoesNotContain(plain.ToString(), scoredIds);
    }

    [Fact]
    public async Task A_fila_filtra_por_origem_estruturada_sem_confundir_com_o_texto_bruto()
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var sourceId = await CreateSourceAsync(client, $"triagem-{suffix}", $"Triagem {suffix}");

        var classified = await CreateTriageLeadAsync(client, "Lead classificado", new { sourceId });
        var raw = await CreateTriageLeadAsync(client, "Lead com texto", new { source = $"Triagem {suffix}" });

        var response = await client.GetAsync($"/api/v1/admin/leads?sourceId={sourceId}&pageSize=100");
        response.EnsureSuccessStatusCode();
        var ids = Ids(await ReadJson(response));

        Assert.Contains(classified.ToString(), ids);
        Assert.DoesNotContain(raw.ToString(), ids);
    }

    [Fact]
    public async Task Repontuar_em_lote_diz_quanto_falta()
    {

        var client = await AdminClientAsync();
        await CreateTriageLeadAsync(client, "Lead ja pontuado");

        var response = await client.PostAsync("/api/v1/admin/leads/rescore?limit=50", null);
        response.EnsureSuccessStatusCode();
        var result = await ReadJson(response);

        Assert.Equal(0, result.GetProperty("remaining").GetInt32());
        Assert.True(result.GetProperty("version").GetInt32() > 0);
    }

    [Fact]
    public async Task Lead_convertido_recusa_edicao_dos_dados_de_captura()
    {
        var client = await AdminClientAsync();
        var id = await CreateTriageLeadAsync(client, "Lead a converter", new { company = "Cliente SA" });

        (await client.PostAsJsonAsync($"/api/v1/admin/leads/{id}/convert", new
        {
            company = new { name = "Cliente SA" },
            contact = new { name = "Fulano", email = $"{Guid.NewGuid():N}@exemplo.com" },
            createOpportunity = false,
        })).EnsureSuccessStatusCode();

        var current = await ReadJson(await client.GetAsync($"/api/v1/admin/leads/{id}"));

        var response = await client.PutAsJsonAsync($"/api/v1/admin/leads/{id}", new
        {
            name = "Nome reescrito",
            email = current.GetProperty("email").GetString(),
            message = current.GetProperty("message").GetString(),
            consentAccepted = true,
            rowVersion = current.GetProperty("rowVersion").GetString(),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var after = await ReadJson(await client.GetAsync($"/api/v1/admin/leads/{id}"));
        Assert.Equal("Lead a converter", after.GetProperty("name").GetString());
    }

    private static List<string?> Ids(JsonElement page) =>
        page.GetProperty("items").EnumerateArray()
            .Select(x => x.GetProperty("id").GetString())
            .ToList();
}
