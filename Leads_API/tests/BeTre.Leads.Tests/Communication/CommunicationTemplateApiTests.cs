using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BeTre.Leads.Application.Auth;

public partial class IntegrationTests
{
    private static object BirthdayTemplate(string code) => new
    {
        code,
        name = "Aniversário da pessoa",
        category = "PersonBirthday",
        channel = "Email",
        purpose = "CommercialRelationship",
        subject = "Feliz aniversário, {{ contato.nome }}!",
        body = "Olá {{ contato.nome }}, a equipe deseja tudo de bom.",
        variables = new[] { "contato.nome" },
    };

    private async Task<Guid> CreateTemplateAsync(HttpClient client, string? code = null)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/communication-templates",
            BirthdayTemplate(code ?? $"tpl-{Guid.NewGuid():N}"));

        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task Template_criado_nasce_inativo_na_revisao_1()
    {
        var client = await AdminClientAsync();
        var id = await CreateTemplateAsync(client);

        var template = await client.GetFromJsonAsync<JsonElement>($"/api/v1/communication-templates/{id}");

        Assert.False(template.GetProperty("isActive").GetBoolean());
        Assert.Equal(1, template.GetProperty("currentRevisionNumber").GetInt32());
    }

    [Fact]
    public async Task Codigo_repetido_e_recusado()
    {
        var client = await AdminClientAsync();
        var code = $"tpl-{Guid.NewGuid():N}";
        await CreateTemplateAsync(client, code);

        var second = await client.PostAsJsonAsync("/api/v1/communication-templates", BirthdayTemplate(code));

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Variavel_nao_declarada_no_texto_e_recusada()
    {
        var client = await AdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/communication-templates", new
        {
            code = $"tpl-{Guid.NewGuid():N}",
            name = "Com erro de digitação",
            category = "PersonBirthday",
            channel = "Email",
            purpose = "CommercialRelationship",
            subject = "Oi",
            body = "Olá {{ nmoe }}",
            variables = new[] { "nome" },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Nova_revisao_nao_apaga_a_anterior()
    {
        var client = await AdminClientAsync();
        var id = await CreateTemplateAsync(client);

        var revised = await client.PostAsJsonAsync($"/api/v1/communication-templates/{id}/revisions", new
        {
            subject = "Parabéns, {{ contato.nome }}!",
            body = "Texto novo para {{ contato.nome }}.",
            variables = new[] { "contato.nome" },
        });
        revised.EnsureSuccessStatusCode();

        var revisions = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/communication-templates/{id}/revisions");

        Assert.Equal(2, revisions.GetArrayLength());

        Assert.Equal(2, revisions[0].GetProperty("number").GetInt32());
        Assert.Contains("tudo de bom", revisions[1].GetProperty("body").GetString());
    }

    [Fact]
    public async Task Preview_devolve_a_falha_em_vez_de_esconde_la_num_erro()
    {
        var client = await AdminClientAsync();
        var id = await CreateTemplateAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/api/v1/communication-templates/{id}/preview",
            new { values = new Dictionary<string, string>() });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var preview = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(preview.GetProperty("rendered").GetBoolean());
        Assert.Equal("MissingVariable", preview.GetProperty("failure").GetString());
        Assert.Equal("contato.nome", preview.GetProperty("offending")[0].GetString());
    }

    [Fact]
    public async Task Preview_escapa_o_valor_antes_de_virar_html()
    {
        var client = await AdminClientAsync();
        var id = await CreateTemplateAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/api/v1/communication-templates/{id}/preview",
            new { values = new Dictionary<string, string> { ["contato.nome"] = "<script>alert(1)</script>" } });

        var preview = await response.Content.ReadFromJsonAsync<JsonElement>();
        var html = preview.GetProperty("htmlBody").GetString()!;

        Assert.True(preview.GetProperty("rendered").GetBoolean());
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Ativar_e_desativar_nao_apagam_o_template()
    {
        var client = await AdminClientAsync();
        var id = await CreateTemplateAsync(client);

        (await client.PostAsync($"/api/v1/communication-templates/{id}/activate", null))
            .EnsureSuccessStatusCode();

        var active = await client.GetFromJsonAsync<JsonElement>($"/api/v1/communication-templates/{id}");
        Assert.True(active.GetProperty("isActive").GetBoolean());

        (await client.PostAsync($"/api/v1/communication-templates/{id}/deactivate", null))
            .EnsureSuccessStatusCode();

        var inactive = await client.GetFromJsonAsync<JsonElement>($"/api/v1/communication-templates/{id}");
        Assert.False(inactive.GetProperty("isActive").GetBoolean());
        Assert.Equal(1, inactive.GetProperty("currentRevisionNumber").GetInt32());
    }

    [Fact]
    public async Task Filtro_onlyActive_separa_o_que_a_automacao_pode_usar()
    {
        var client = await AdminClientAsync();
        var active = await CreateTemplateAsync(client);
        var inactive = await CreateTemplateAsync(client);

        (await client.PostAsync($"/api/v1/communication-templates/{active}/activate", null))
            .EnsureSuccessStatusCode();

        var onlyActive = await client.GetFromJsonAsync<JsonElement>(
            "/api/v1/communication-templates?onlyActive=true");

        var ids = onlyActive.EnumerateArray().Select(x => x.GetProperty("id").GetGuid()).ToArray();

        Assert.Contains(active, ids);
        Assert.DoesNotContain(inactive, ids);
    }

    [Fact]
    public async Task Comercial_le_template_e_nao_escreve()
    {
        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var id = await CreateTemplateAsync(adminClient);

        var sales = await ClientForRoleAsync(
            factory, AuthRoles.Comercial, $"tpl-sales-{Guid.NewGuid():N}@example.com");

        Assert.Equal(
            HttpStatusCode.OK,
            (await sales.GetAsync($"/api/v1/communication-templates/{id}")).StatusCode);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await sales.PostAsync($"/api/v1/communication-templates/{id}/activate", null)).StatusCode);
    }

    [Fact]
    public async Task Leitura_nao_ativa_template()
    {
        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var id = await CreateTemplateAsync(adminClient);

        var reader = await ClientForRoleAsync(
            factory, AuthRoles.Leitura, $"tpl-read-{Guid.NewGuid():N}@example.com");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await reader.PostAsync($"/api/v1/communication-templates/{id}/activate", null)).StatusCode);
    }
}
