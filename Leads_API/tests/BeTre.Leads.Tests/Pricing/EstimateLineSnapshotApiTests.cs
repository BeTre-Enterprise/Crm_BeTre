using System.Net;
using System.Net.Http.Json;

public partial class IntegrationTests
{
    [Fact]
    public async Task Renomear_o_papel_nao_muda_a_estimativa_ja_montada()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Snapshot Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"Snap {Guid.NewGuid():N}"[..18], 90);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio com snapshot");
        var roleId = await CreateLaborRoleAsync(client, "Dev Pleno Original", "Pleno");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 180m);

        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId, hours: 10m);

        var antes = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));
        Assert.Equal("Dev Pleno Original", antes.GetProperty("lines")[0].GetProperty("laborRoleName").GetString());
        Assert.Equal("Pleno", antes.GetProperty("lines")[0].GetProperty("laborRoleLevel").GetString());

        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/v1/labor-roles/{roleId}", new
        {
            name = "Engenheiro de Software II",
            level = "Especialista"
        })).StatusCode);

        var depois = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));
        var linha = depois.GetProperty("lines")[0];

        Assert.Equal("Dev Pleno Original", linha.GetProperty("laborRoleName").GetString());
        Assert.Equal("Pleno", linha.GetProperty("laborRoleLevel").GetString());

        Assert.Equal(roleId, Guid.Parse(linha.GetProperty("laborRoleId").GetString()!));
    }

    [Fact]
    public async Task Inativar_o_papel_nao_muda_a_estimativa_aprovada()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Snapshot Inativo");
        var stageId = await CreateOpportunityStageAsync(client, $"SnapI {Guid.NewGuid():N}"[..18], 91);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio aprovado");
        var roleId = await CreateLaborRoleAsync(client, $"Sai {Guid.NewGuid():N}"[..20], "Senior");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 250m);

        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId, hours: 8m);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/estimates/{estimateId}/approve", new { })).StatusCode);

        var antes = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/labor-roles/{roleId}/deactivate", null)).StatusCode);

        var depois = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));

        Assert.Equal(
            antes.GetProperty("lines")[0].GetProperty("laborRoleName").GetString(),
            depois.GetProperty("lines")[0].GetProperty("laborRoleName").GetString());
        Assert.Equal(250m, depois.GetProperty("lines")[0].GetProperty("hourlyRateSnapshot").GetDecimal());
        Assert.Equal(2000m, depois.GetProperty("finalPrice").GetDecimal());
    }

    [Fact]
    public async Task Clone_herda_o_snapshot_e_nao_reconsulta_o_cadastro()
    {

        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Snapshot Clone");
        var stageId = await CreateOpportunityStageAsync(client, $"SnapC {Guid.NewGuid():N}"[..18], 92);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio clonado");
        var roleId = await CreateLaborRoleAsync(client, "Analista Original", "Junior");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 120m);

        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId, hours: 5m);

        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/v1/labor-roles/{roleId}", new
        {
            name = "Analista Renomeado",
            level = "Pleno"
        })).StatusCode);

        var clone = await ReadJson(await client.PostAsync($"/api/v1/estimates/{estimateId}/clone", null));

        Assert.Equal("Analista Original", clone.GetProperty("lines")[0].GetProperty("laborRoleName").GetString());
        Assert.Equal("Junior", clone.GetProperty("lines")[0].GetProperty("laborRoleLevel").GetString());
        Assert.Equal(120m, clone.GetProperty("lines")[0].GetProperty("hourlyRateSnapshot").GetDecimal());
    }

    [Fact]
    public async Task Recompor_o_rascunho_atualiza_o_snapshot_para_o_cadastro_de_hoje()
    {

        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Snapshot Recompoe");
        var stageId = await CreateOpportunityStageAsync(client, $"SnapR {Guid.NewGuid():N}"[..18], 93);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio recomposto");
        var roleId = await CreateLaborRoleAsync(client, "Consultor Antigo", "Pleno");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 150m);

        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId, hours: 6m);
        var carregado = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));

        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/v1/labor-roles/{roleId}", new
        {
            name = "Consultor Novo",
            level = "Senior"
        })).StatusCode);

        var atualizado = await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}", new
        {
            notes = "Recomposto",
            lines = new[] { new { laborRoleId = roleId, description = "Entrega", hours = 6m } },
            rowVersion = carregado.GetProperty("rowVersion").GetString()
        });

        Assert.Equal(HttpStatusCode.OK, atualizado.StatusCode);
        Assert.Equal(
            "Consultor Novo",
            (await ReadJson(atualizado)).GetProperty("lines")[0].GetProperty("laborRoleName").GetString());
    }

    [Fact]
    public async Task Proposta_gerada_da_estimativa_usa_o_titulo_do_snapshot()
    {

        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Snapshot Proposta");
        var stageId = await CreateOpportunityStageAsync(client, $"SnapP {Guid.NewGuid():N}"[..18], 94);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio proposto");
        var roleId = await CreateLaborRoleAsync(client, "Arquiteto de Solucoes", "Senior");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 300m);

        var criada = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/estimates", new
        {
            notes = "Sem descricao nas linhas",
            lines = new[] { new { laborRoleId = roleId, description = (string?)null, hours = 4m } }
        });
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var estimateId = Guid.Parse((await ReadJson(criada)).GetProperty("id").GetString()!);

        var proposta = await client.PostAsJsonAsync("/api/v1/proposals/from-estimate", new { estimateId });
        Assert.Equal(HttpStatusCode.Created, proposta.StatusCode);

        var json = await ReadJson(proposta);
        Assert.Equal("Arquiteto de Solucoes", json.GetProperty("items")[0].GetProperty("title").GetString());
        Assert.Equal(300m, json.GetProperty("items")[0].GetProperty("unitPrice").GetDecimal());
    }
}
