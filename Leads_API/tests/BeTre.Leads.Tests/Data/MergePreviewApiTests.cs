using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    private static JsonElement FieldOf(JsonElement preview, string field) =>
        preview.GetProperty("fields").EnumerateArray()
            .Single(x => x.GetProperty("field").GetString() == field);

    [Fact]
    public async Task O_preview_mostra_o_que_muda_no_vencedor()
    {
        var client = await AdminClientAsync();
        var winner = await CreateCompanyAsync(client, $"Vencedora {Guid.NewGuid():N}"[..26]);
        var loser = await CreateCompanyAsync(client, $"Perdedora {Guid.NewGuid():N}"[..26]);

        var response = await client.PostAsJsonAsync(
            $"/api/v1/companies/{winner}/merge/preview",
            new { loserId = loser, fieldStrategy = new Dictionary<string, string> { ["name"] = "loser" } });

        response.EnsureSuccessStatusCode();
        var preview = await ReadJson(response);

        var name = FieldOf(preview, "name");
        Assert.Equal("loser", name.GetProperty("strategy").GetString());

        Assert.True(name.GetProperty("wouldChangeWinner").GetBoolean());
        Assert.Equal(
            name.GetProperty("loserValue").GetString(),
            name.GetProperty("resultingValue").GetString());
        Assert.True(preview.GetProperty("canMerge").GetBoolean());
    }

    [Fact]
    public async Task O_preview_nao_altera_estado()
    {
        var client = await AdminClientAsync();
        var winner = await CreateCompanyAsync(client, $"Intacta A {Guid.NewGuid():N}"[..26]);
        var loser = await CreateCompanyAsync(client, $"Intacta B {Guid.NewGuid():N}"[..26]);

        var before = await ReadJson(await client.GetAsync($"/api/v1/companies/{winner}"));

        (await client.PostAsJsonAsync(
            $"/api/v1/companies/{winner}/merge/preview",
            new { loserId = loser, fieldStrategy = new Dictionary<string, string> { ["name"] = "loser" } }))
            .EnsureSuccessStatusCode();

        var after = await ReadJson(await client.GetAsync($"/api/v1/companies/{winner}"));
        Assert.Equal(before.GetProperty("name").GetString(), after.GetProperty("name").GetString());

        var stillThere = await client.GetAsync($"/api/v1/companies/{loser}");
        stillThere.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task O_preview_conta_as_relacoes_que_mudam_de_dono()
    {
        var client = await AdminClientAsync();
        var winner = await CreateCompanyAsync(client, $"Densa Vencedora {Guid.NewGuid():N}"[..30]);
        var loser = await CreateCompanyAsync(client, $"Densa Perdedora {Guid.NewGuid():N}"[..30]);
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa Merge {Guid.NewGuid():N}"[..26], 830);

        await CreateContactAsync(client, loser, "Contato Um");
        await CreateContactAsync(client, loser, "Contato Dois");
        await CreateOpportunityAsync(client, loser, stageId, "Negocio da perdedora");

        var response = await client.PostAsJsonAsync(
            $"/api/v1/companies/{winner}/merge/preview",
            new { loserId = loser });
        response.EnsureSuccessStatusCode();

        var relationships = (await ReadJson(response)).GetProperty("relationships");
        Assert.Equal(2, relationships.GetProperty("contacts").GetInt32());
        Assert.Equal(1, relationships.GetProperty("opportunities").GetInt32());
    }

    [Fact]
    public async Task A_contagem_do_preview_bate_com_o_que_o_merge_reassocia()
    {

        var client = await AdminClientAsync();
        var winner = await CreateCompanyAsync(client, $"Paridade A {Guid.NewGuid():N}"[..28]);
        var loser = await CreateCompanyAsync(client, $"Paridade B {Guid.NewGuid():N}"[..28]);
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa Paridade {Guid.NewGuid():N}"[..28], 831);

        await CreateContactAsync(client, loser, "Contato Paridade");
        await CreateOpportunityAsync(client, loser, stageId, "Negocio paridade");

        var preview = await ReadJson(await client.PostAsJsonAsync(
            $"/api/v1/companies/{winner}/merge/preview",
            new { loserId = loser }));

        var merge = await client.PostAsJsonAsync($"/api/v1/companies/{winner}/merge", new { loserId = loser });
        merge.EnsureSuccessStatusCode();
        var result = await ReadJson(merge);

        foreach (var expected in preview.GetProperty("relationships").EnumerateObject())
        {
            Assert.Equal(
                expected.Value.GetInt32(),
                result.GetProperty("reassignedRelationships").GetProperty(expected.Name).GetInt32());
        }
    }

    [Fact]
    public async Task O_preview_avisa_o_bloqueio_antes_da_confirmacao()
    {

        var client = await AdminClientAsync();
        var companyA = await CreateCompanyAsync(client, $"Bloqueio A {Guid.NewGuid():N}"[..28]);
        var companyB = await CreateCompanyAsync(client, $"Bloqueio B {Guid.NewGuid():N}"[..28]);
        var contactA = await CreateContactAsync(client, companyA, "Contato A");
        var contactB = await CreateContactAsync(client, companyB, "Contato B");

        var response = await client.PostAsJsonAsync(
            $"/api/v1/contacts/{contactA}/merge/preview",
            new { loserId = contactB });
        response.EnsureSuccessStatusCode();

        var preview = await ReadJson(response);
        Assert.False(preview.GetProperty("canMerge").GetBoolean());
        Assert.NotEmpty(preview.GetProperty("blockers").EnumerateArray());

        var merge = await client.PostAsJsonAsync(
            $"/api/v1/contacts/{contactA}/merge",
            new { loserId = contactB });
        Assert.Equal(HttpStatusCode.BadRequest, merge.StatusCode);
    }

    [Fact]
    public async Task Confirmar_com_o_token_do_preview_funciona()
    {
        var client = await AdminClientAsync();
        var winner = await CreateCompanyAsync(client, $"Token A {Guid.NewGuid():N}"[..26]);
        var loser = await CreateCompanyAsync(client, $"Token B {Guid.NewGuid():N}"[..26]);

        var preview = await ReadJson(await client.PostAsJsonAsync(
            $"/api/v1/companies/{winner}/merge/preview",
            new { loserId = loser }));
        var token = preview.GetProperty("previewToken").GetString();

        var merge = await client.PostAsJsonAsync(
            $"/api/v1/companies/{winner}/merge",
            new { loserId = loser, previewToken = token });

        Assert.Equal(HttpStatusCode.OK, merge.StatusCode);
    }

    [Fact]
    public async Task Merge_sem_token_continua_funcionando()
    {

        var client = await AdminClientAsync();
        var winner = await CreateCompanyAsync(client, $"Direto A {Guid.NewGuid():N}"[..26]);
        var loser = await CreateCompanyAsync(client, $"Direto B {Guid.NewGuid():N}"[..26]);

        var merge = await client.PostAsJsonAsync($"/api/v1/companies/{winner}/merge", new { loserId = loser });

        Assert.Equal(HttpStatusCode.OK, merge.StatusCode);
    }

    [Fact]
    public async Task O_preview_recusa_unir_um_registro_com_ele_mesmo()
    {
        var client = await AdminClientAsync();
        var company = await CreateCompanyAsync(client, $"Sozinha {Guid.NewGuid():N}"[..26]);

        var response = await client.PostAsJsonAsync(
            $"/api/v1/companies/{company}/merge/preview",
            new { loserId = company });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task O_preview_exige_a_mesma_capability_do_merge()
    {

        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var readClient = await ClientForRoleAsync(
            factory,
            BeTre.Leads.Application.Auth.AuthRoles.Leitura,
            $"preview-leitura-{Guid.NewGuid():N}@example.com");

        var winner = await CreateCompanyAsync(adminClient, $"Restrita A {Guid.NewGuid():N}"[..28]);
        var loser = await CreateCompanyAsync(adminClient, $"Restrita B {Guid.NewGuid():N}"[..28]);

        var response = await readClient.PostAsJsonAsync(
            $"/api/v1/companies/{winner}/merge/preview",
            new { loserId = loser });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task O_preview_de_lead_lista_os_campos_que_o_merge_decide()
    {
        var client = await AdminClientAsync();

        var first = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Lead Vencedor",
            email = $"{Guid.NewGuid():N}@exemplo.com",
            message = "Primeiro.",
            consentAccepted = true,
        });
        first.EnsureSuccessStatusCode();
        var winner = (await ReadJson(first)).GetProperty("id").GetString();

        var second = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Lead Perdedor",
            email = $"{Guid.NewGuid():N}@exemplo.com",
            message = "Segundo.",
            consentAccepted = true,
            phone = "41999998888",
        });
        second.EnsureSuccessStatusCode();
        var loser = (await ReadJson(second)).GetProperty("id").GetString();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/admin/leads/{winner}/merge/preview",
            new { loserId = loser });
        response.EnsureSuccessStatusCode();

        var fields = (await ReadJson(response)).GetProperty("fields").EnumerateArray()
            .Select(x => x.GetProperty("field").GetString())
            .ToArray();

        Assert.Equal(new[] { "name", "email", "phone", "company" }, fields);
    }
}
