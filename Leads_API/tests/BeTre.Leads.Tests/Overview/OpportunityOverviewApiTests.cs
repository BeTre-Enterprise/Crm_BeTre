using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    [Fact]
    public async Task Overview_do_negocio_traz_termos_envolvidos_e_historico_de_etapa()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Conta negocio {Guid.NewGuid():N}"[..24]);
        var contactId = await CreateContactAsync(client, companyId, "Contato do negocio");
        var firstStage = await CreateOpportunityStageAsync(client, $"Etapa A {Guid.NewGuid():N}"[..18], 81);
        var secondStage = await CreateOpportunityStageAsync(client, $"Etapa B {Guid.NewGuid():N}"[..18], 82);

        var opportunityId = await CreateOpportunityAsync(client, companyId, firstStage, "Negocio completo");

        (await client.PutAsJsonAsync($"/api/v1/opportunities/{opportunityId}", new
        {
            title = "Negocio completo",
            companyId,
            primaryContactId = contactId,
            stageId = firstStage,
            expectedValue = 4000m,
            probability = 0.25m
        })).EnsureSuccessStatusCode();

        (await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/move-stage", new
        {
            stageId = secondStage,
            reason = "Cliente aprovou a proposta tecnica"
        })).EnsureSuccessStatusCode();

        (await client.PostAsJsonAsync("/api/v1/activities", new
        {
            type = "Meeting",
            subject = "Reuniao de fechamento",
            dueAt = DateTime.UtcNow.AddDays(4),
            opportunityId
        })).EnsureSuccessStatusCode();

        var overview = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}/overview"));

        Assert.Equal(companyId, Guid.Parse(overview.GetProperty("company").GetProperty("id").GetString()!));
        Assert.Equal(contactId, Guid.Parse(overview.GetProperty("primaryContact").GetProperty("id").GetString()!));
        Assert.Equal(secondStage, Guid.Parse(overview.GetProperty("stageId").GetString()!));

        Assert.Equal(1000m, overview.GetProperty("weightedValue").GetDecimal());

        var history = overview.GetProperty("stageHistory").EnumerateArray().ToArray();
        Assert.Single(history);
        Assert.Equal(firstStage, Guid.Parse(history[0].GetProperty("fromStageId").GetString()!));
        Assert.Equal(secondStage, Guid.Parse(history[0].GetProperty("toStageId").GetString()!));
        Assert.Equal("Cliente aprovou a proposta tecnica", history[0].GetProperty("reason").GetString());
        Assert.True(history[0].GetProperty("toStageName").GetString()!.Length > 0);

        Assert.Contains(overview.GetProperty("upcomingActivities").EnumerateArray(),
            x => x.GetProperty("subject").GetString() == "Reuniao de fechamento");
        Assert.Equal(1, overview.GetProperty("metrics").GetProperty("openActivityCount").GetInt32());

        Assert.False(overview.TryGetProperty("timeline", out _));
    }

    [Fact]
    public async Task Negocio_ganho_e_perdido_mantem_contexto_no_overview()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Conta fechada {Guid.NewGuid():N}"[..24]);
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa fechada {Guid.NewGuid():N}"[..20], 83);

        var wonId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio ganho");
        (await client.PostAsJsonAsync($"/api/v1/opportunities/{wonId}/mark-won", new { wonValue = 7000m }))
            .EnsureSuccessStatusCode();

        var lostId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio perdido");
        var lossReasonId = await CreateLossReasonAsync(client);
        (await client.PostAsJsonAsync($"/api/v1/opportunities/{lostId}/mark-lost", new
        {
            lossReasonId,
            reason = "Cliente escolheu concorrente"
        })).EnsureSuccessStatusCode();

        var won = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{wonId}/overview"));
        Assert.Equal("Won", won.GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, won.GetProperty("wonAt").ValueKind);
        Assert.Equal(companyId, Guid.Parse(won.GetProperty("company").GetProperty("id").GetString()!));

        var lost = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{lostId}/overview"));
        Assert.Equal("Lost", lost.GetProperty("status").GetString());
        Assert.Equal("Cliente escolheu concorrente", lost.GetProperty("lostReason").GetString());
        Assert.True(lost.GetProperty("lossReasonName").GetString()!.Length > 0);
    }

    [Fact]
    public async Task Negocio_recem_criado_devolve_listas_vazias_e_idade_zero()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Conta novo {Guid.NewGuid():N}"[..24]);
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa novo {Guid.NewGuid():N}"[..20], 84);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio novo");

        var overview = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}/overview"));

        Assert.Empty(overview.GetProperty("estimates").EnumerateArray());
        Assert.Empty(overview.GetProperty("proposals").EnumerateArray());
        Assert.Empty(overview.GetProperty("upcomingActivities").EnumerateArray());
        Assert.Empty(overview.GetProperty("stageHistory").EnumerateArray());

        var metrics = overview.GetProperty("metrics");
        Assert.Equal(0, metrics.GetProperty("ageInDays").GetInt32());

        Assert.Equal(0, metrics.GetProperty("daysInCurrentStage").GetInt32());
    }

    [Fact]
    public async Task Overview_do_negocio_exige_permissao_e_negocio_existente()
    {
        var client = await AdminClientAsync();

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/v1/opportunities/{Guid.NewGuid()}/overview")).StatusCode);

        var anonymous = CreateFactory().CreateClient();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync($"/api/v1/opportunities/{Guid.NewGuid()}/overview")).StatusCode);
    }
}
