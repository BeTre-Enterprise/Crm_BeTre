using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    [Fact]
    public async Task Overview_do_contato_traz_vinculo_negocios_e_trabalho_aberto()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Conta contato {Guid.NewGuid():N}"[..24]);
        var contactId = await CreateContactAsync(client, companyId, "Maria Decisora");
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa contato {Guid.NewGuid():N}"[..20], 71);

        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio da Maria");
        (await client.PutAsJsonAsync($"/api/v1/opportunities/{opportunityId}", new
        {
            title = "Negocio da Maria",
            companyId,
            primaryContactId = contactId,
            stageId,
            expectedValue = 2500m,
            probability = 0.4m
        })).EnsureSuccessStatusCode();

        (await client.PostAsJsonAsync("/api/v1/activities", new
        {
            type = "Call",
            subject = "Ligar para Maria",
            dueAt = DateTime.UtcNow.AddDays(1),
            contactId
        })).EnsureSuccessStatusCode();

        var overview = await ReadJson(await client.GetAsync($"/api/v1/contacts/{contactId}/overview"));

        Assert.Equal(contactId, Guid.Parse(overview.GetProperty("id").GetString()!));
        Assert.Equal(companyId, Guid.Parse(overview.GetProperty("company").GetProperty("id").GetString()!));

        var metrics = overview.GetProperty("metrics");
        Assert.Equal(1, metrics.GetProperty("openOpportunityCount").GetInt32());
        Assert.Equal(2500m, metrics.GetProperty("openOpportunityValue").GetDecimal());
        Assert.Equal(1, metrics.GetProperty("openActivityCount").GetInt32());

        Assert.Contains(overview.GetProperty("openOpportunities").EnumerateArray(),
            x => Guid.Parse(x.GetProperty("id").GetString()!) == opportunityId);
        Assert.Contains(overview.GetProperty("upcomingActivities").EnumerateArray(),
            x => x.GetProperty("subject").GetString() == "Ligar para Maria");

        Assert.False(overview.GetProperty("company").TryGetProperty("metrics", out _));
        Assert.False(overview.GetProperty("company").TryGetProperty("contacts", out _));
    }

    [Fact]
    public async Task Contato_aparece_no_negocio_em_que_so_participou_por_atividade()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Conta tecnica {Guid.NewGuid():N}"[..24]);
        var contactId = await CreateContactAsync(client, companyId, "Joao Tecnico");
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa tecnica {Guid.NewGuid():N}"[..20], 72);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Projeto com time tecnico");

        (await client.PostAsJsonAsync("/api/v1/activities", new
        {
            type = "Meeting",
            subject = "Reuniao tecnica",
            dueAt = DateTime.UtcNow.AddDays(3),
            contactId,
            opportunityId
        })).EnsureSuccessStatusCode();

        var overview = await ReadJson(await client.GetAsync($"/api/v1/contacts/{contactId}/overview"));

        Assert.Contains(overview.GetProperty("openOpportunities").EnumerateArray(),
            x => Guid.Parse(x.GetProperty("id").GetString()!) == opportunityId);
    }

    [Fact]
    public async Task Overview_do_contato_recem_criado_nao_inventa_relacao()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Conta nova {Guid.NewGuid():N}"[..24]);
        var contactId = await CreateContactAsync(client, companyId, "Contato Novo");

        var overview = await ReadJson(await client.GetAsync($"/api/v1/contacts/{contactId}/overview"));

        Assert.Empty(overview.GetProperty("openOpportunities").EnumerateArray());
        Assert.Empty(overview.GetProperty("upcomingActivities").EnumerateArray());
        Assert.Equal(0, overview.GetProperty("metrics").GetProperty("openOpportunityCount").GetInt32());
        Assert.Equal(
            JsonValueKind.Null,
            overview.GetProperty("metrics").GetProperty("nextActivityAt").ValueKind);
    }

    [Fact]
    public async Task Overview_do_contato_exige_permissao_e_contato_existente()
    {
        var client = await AdminClientAsync();

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/v1/contacts/{Guid.NewGuid()}/overview")).StatusCode);

        var anonymous = CreateFactory().CreateClient();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync($"/api/v1/contacts/{Guid.NewGuid()}/overview")).StatusCode);
    }
}
