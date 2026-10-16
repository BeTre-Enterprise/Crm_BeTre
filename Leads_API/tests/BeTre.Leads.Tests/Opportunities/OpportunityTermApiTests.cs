using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    private async Task<(HttpClient Client, Guid OpportunityId)> DealForTermsAsync()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Termos {Guid.NewGuid():N}"[..24]);
        var stageId = await CreateOpportunityStageAsync(client, $"Termos {Guid.NewGuid():N}"[..20], 71);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio com termos");
        return (client, opportunityId);
    }

    [Fact]
    public async Task Setup_mais_mensalidade_convivem_no_mesmo_negocio()
    {
        var (client, opportunityId) = await DealForTermsAsync();

        var setup = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Setup",
            nature = 0,
            amount = 15000m,
            sortOrder = 0
        });
        Assert.Equal(HttpStatusCode.Created, setup.StatusCode);

        var monthly = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Mensalidade",
            nature = 1,
            amount = 3000m,
            frequency = 0,
            cycleCount = 12,
            sortOrder = 1
        });
        Assert.Equal(HttpStatusCode.Created, monthly.StatusCode);

        var list = await client.GetAsync($"/api/v1/opportunities/{opportunityId}/terms");
        list.EnsureSuccessStatusCode();
        var terms = await ReadJson(list);

        Assert.Equal(2, terms.GetArrayLength());
        Assert.Equal("Setup", terms[0].GetProperty("label").GetString());
        Assert.Equal("Mensalidade", terms[1].GetProperty("label").GetString());
        Assert.Equal(1, terms[1].GetProperty("periodInMonths").GetInt32());
        Assert.Equal("BRL", terms[0].GetProperty("currency").GetString());
    }

    [Fact]
    public async Task Piloto_sem_cobranca_nao_vira_valor_zero()
    {
        var (client, opportunityId) = await DealForTermsAsync();

        var created = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Piloto",
            nature = 2,
            counterpart = 0,
            description = "Prova de conceito de 60 dias sem cobranca."
        });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var term = await ReadJson(created);

        Assert.Equal(JsonValueKind.Null, term.GetProperty("amount").ValueKind);
        Assert.Equal(JsonValueKind.Null, term.GetProperty("currency").ValueKind);
        Assert.Equal("Pilot", term.GetProperty("counterpart").GetString());
    }

    [Fact]
    public async Task Recorrente_sem_duracao_e_recusado()
    {
        var (client, opportunityId) = await DealForTermsAsync();

        var response = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Mensalidade",
            nature = 1,
            amount = 3000m,
            frequency = 0
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Editar_troca_a_natureza_sem_deixar_campo_orfao()
    {
        var (client, opportunityId) = await DealForTermsAsync();

        var created = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Mensalidade",
            nature = 1,
            amount = 3000m,
            frequency = 0,
            isIndefinite = true
        });
        created.EnsureSuccessStatusCode();
        var termId = (await ReadJson(created)).GetProperty("id").GetString();

        var updated = await client.PutAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms/{termId}", new
        {
            label = "Setup",
            nature = 0,
            amount = 15000m
        });
        updated.EnsureSuccessStatusCode();
        var term = await ReadJson(updated);

        Assert.Equal("OneTime", term.GetProperty("nature").GetString());
        Assert.Equal(JsonValueKind.Null, term.GetProperty("frequency").ValueKind);
        Assert.False(term.GetProperty("isIndefinite").GetBoolean());
    }

    [Fact]
    public async Task Termo_de_outro_negocio_nao_e_encontrado()
    {
        var (client, opportunityId) = await DealForTermsAsync();
        var (_, otherOpportunityId) = await DealForTermsAsync();

        var created = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Setup",
            nature = 0,
            amount = 15000m
        });
        created.EnsureSuccessStatusCode();
        var termId = (await ReadJson(created)).GetProperty("id").GetString();

        var crossRead = await client.PutAsJsonAsync($"/api/v1/opportunities/{otherOpportunityId}/terms/{termId}", new
        {
            label = "Setup",
            nature = 0,
            amount = 1m
        });

        Assert.Equal(HttpStatusCode.NotFound, crossRead.StatusCode);
    }

    [Fact]
    public async Task Excluir_termo_some_da_lista()
    {
        var (client, opportunityId) = await DealForTermsAsync();

        var created = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Setup",
            nature = 0,
            amount = 15000m
        });
        created.EnsureSuccessStatusCode();
        var termId = (await ReadJson(created)).GetProperty("id").GetString();

        var deleted = await client.DeleteAsync($"/api/v1/opportunities/{opportunityId}/terms/{termId}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var list = await client.GetAsync($"/api/v1/opportunities/{opportunityId}/terms");
        list.EnsureSuccessStatusCode();
        Assert.Equal(0, (await ReadJson(list)).GetArrayLength());
    }

    [Fact]
    public async Task Negocio_inexistente_nao_recebe_termo()
    {
        var client = await AdminClientAsync();

        var response = await client.PostAsJsonAsync($"/api/v1/opportunities/{Guid.NewGuid()}/terms", new
        {
            label = "Setup",
            nature = 0,
            amount = 15000m
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Termos_novos_convivem_com_os_campos_legados_do_negocio()
    {
        var (client, opportunityId) = await DealForTermsAsync();

        (await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Mensalidade",
            nature = 1,
            amount = 3000m,
            frequency = 0,
            cycleCount = 12
        })).EnsureSuccessStatusCode();

        var deal = await client.GetAsync($"/api/v1/opportunities/{opportunityId}");
        deal.EnsureSuccessStatusCode();
        var json = await ReadJson(deal);

        Assert.Equal(1000m, json.GetProperty("expectedValue").GetDecimal());
        Assert.Equal("OneTime", json.GetProperty("revenueRecurrence").GetString());
    }
}

public partial class IntegrationTests
{
    [Fact]
    public async Task Resumo_comercial_sai_calculado_do_servidor()
    {
        var (client, opportunityId) = await DealForTermsAsync();

        (await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Setup",
            nature = "OneTime",
            amount = 15000m
        })).EnsureSuccessStatusCode();

        (await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Mensalidade",
            nature = "Recurring",
            amount = 3000m,
            frequency = "Monthly",
            cycleCount = 12
        })).EnsureSuccessStatusCode();

        var response = await client.GetAsync($"/api/v1/opportunities/{opportunityId}/commercial-summary");
        response.EnsureSuccessStatusCode();
        var summary = await ReadJson(response);

        Assert.Equal(15000m, summary.GetProperty("oneTimeTotal").GetDecimal());
        Assert.Equal(3000m, summary.GetProperty("mrr").GetDecimal());
        Assert.Equal(36000m, summary.GetProperty("arr").GetDecimal());
        Assert.Equal(51000m, summary.GetProperty("tcv").GetDecimal());
        Assert.False(summary.GetProperty("isTcvIndeterminate").GetBoolean());

        Assert.Equal(25500m, summary.GetProperty("weightedTcv").GetDecimal());
    }

    [Fact]
    public async Task Contrato_indeterminado_devolve_TCV_nulo_e_o_motivo()
    {
        var (client, opportunityId) = await DealForTermsAsync();

        (await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Assinatura",
            nature = "Recurring",
            amount = 890m,
            frequency = "Monthly",
            isIndefinite = true
        })).EnsureSuccessStatusCode();

        var response = await client.GetAsync($"/api/v1/opportunities/{opportunityId}/commercial-summary");
        response.EnsureSuccessStatusCode();
        var summary = await ReadJson(response);

        Assert.Equal(JsonValueKind.Null, summary.GetProperty("tcv").ValueKind);
        Assert.True(summary.GetProperty("isTcvIndeterminate").GetBoolean());
        Assert.Equal(890m, summary.GetProperty("mrr").GetDecimal());
        Assert.Equal(10680m, summary.GetProperty("arr").GetDecimal());
    }

    [Fact]
    public async Task Overview_do_negocio_traz_o_mesmo_resumo()
    {
        var (client, opportunityId) = await DealForTermsAsync();

        (await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/terms", new
        {
            label = "Setup",
            nature = "OneTime",
            amount = 15000m
        })).EnsureSuccessStatusCode();

        var overview = await client.GetAsync($"/api/v1/opportunities/{opportunityId}/overview");
        overview.EnsureSuccessStatusCode();
        var json = await ReadJson(overview);

        var summary = json.GetProperty("commercialSummary");
        Assert.Equal(15000m, summary.GetProperty("tcv").GetDecimal());
        Assert.Equal(1, json.GetProperty("terms").GetArrayLength());
    }
}
