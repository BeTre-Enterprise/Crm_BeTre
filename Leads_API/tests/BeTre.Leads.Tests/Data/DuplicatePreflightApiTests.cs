using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    private static List<string?> CandidateIds(JsonElement response) =>
        response.GetProperty("candidates").EnumerateArray()
            .Select(x => x.GetProperty("id").GetString())
            .ToList();

    [Fact]
    public async Task Preflight_de_lead_encontra_o_duplicado_antes_de_criar()
    {
        var client = await AdminClientAsync();
        var email = $"repetido-{Guid.NewGuid():N}@exemplo.com";

        var existing = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Cliente Recorrente",
            email,
            message = "Primeiro contato.",
            consentAccepted = true,
        });
        existing.EnsureSuccessStatusCode();
        var existingId = (await ReadJson(existing)).GetProperty("id").GetString();

        var response = await client.PostAsJsonAsync("/api/v1/admin/leads/duplicates/preflight", new
        {
            email,
            name = "Cliente Recorrente",
        });
        response.EnsureSuccessStatusCode();
        var preflight = await ReadJson(response);

        Assert.Contains(existingId, CandidateIds(preflight));

        Assert.Equal("Review", preflight.GetProperty("recommendedAction").GetString());
    }

    [Fact]
    public async Task Cada_candidato_explica_por_que_foi_sugerido()
    {
        var client = await AdminClientAsync();
        var phone = "41988887777";
        var name = $"Homonimo {Guid.NewGuid():N}"[..24];

        var existing = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name,
            email = $"{Guid.NewGuid():N}@exemplo.com",
            message = "Contato por telefone.",
            consentAccepted = true,
            phone,
            company = "Acme",
        });
        existing.EnsureSuccessStatusCode();

        var response = await client.PostAsJsonAsync("/api/v1/admin/leads/duplicates/preflight", new
        {
            phone,
            name,
            company = "Acme",
        });
        response.EnsureSuccessStatusCode();

        var candidate = (await ReadJson(response)).GetProperty("candidates").EnumerateArray().First();
        var reasons = candidate.GetProperty("matchReasons").EnumerateArray()
            .Select(x => x.GetString())
            .ToList();

        Assert.Contains("phone", reasons);
        Assert.Contains("name_company", reasons);
        Assert.False(string.IsNullOrWhiteSpace(candidate.GetProperty("confidence").GetString()));
    }

    [Fact]
    public async Task Sem_nenhum_sinal_o_preflight_nao_traz_a_tabela_inteira()
    {

        var client = await AdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/admin/leads/duplicates/preflight", new { });
        response.EnsureSuccessStatusCode();

        var preflight = await ReadJson(response);
        Assert.Empty(preflight.GetProperty("candidates").EnumerateArray());
        Assert.Equal("Proceed", preflight.GetProperty("recommendedAction").GetString());
    }

    [Fact]
    public async Task Preflight_e_busca_por_registro_existente_dao_a_mesma_resposta()
    {

        var client = await AdminClientAsync();
        var email = $"paridade-{Guid.NewGuid():N}@exemplo.com";

        var first = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Lead Original",
            email,
            message = "Primeiro.",
            consentAccepted = true,
        });
        first.EnsureSuccessStatusCode();
        var firstId = Guid.Parse((await ReadJson(first)).GetProperty("id").GetString()!);

        var second = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Lead Original",
            email,
            message = "Segundo.",
            consentAccepted = true,
        });
        second.EnsureSuccessStatusCode();
        var secondId = Guid.Parse((await ReadJson(second)).GetProperty("id").GetString()!);

        var byRecord = await client.GetAsync($"/api/v1/admin/leads/duplicates?leadId={secondId}");
        byRecord.EnsureSuccessStatusCode();

        var byValues = await client.PostAsJsonAsync("/api/v1/admin/leads/duplicates/preflight", new
        {
            email,
            name = "Lead Original",
            excludeId = secondId,
        });
        byValues.EnsureSuccessStatusCode();

        var fromRecord = CandidateIds(await ReadJson(byRecord)).Order().ToArray();
        var fromValues = CandidateIds(await ReadJson(byValues)).Order().ToArray();

        Assert.Equal(fromRecord, fromValues);
        Assert.Contains(firstId.ToString(), fromRecord);
    }

    [Fact]
    public async Task Preflight_de_empresa_trata_cnpj_como_identidade()
    {
        var client = await AdminClientAsync();
        var cnpj = "11222333000181";

        var existing = await client.PostAsJsonAsync("/api/v1/companies", new
        {
            name = $"Empresa CNPJ {Guid.NewGuid():N}"[..28],
            cnpj,
        });
        existing.EnsureSuccessStatusCode();

        var response = await client.PostAsJsonAsync("/api/v1/companies/duplicates/preflight", new
        {
            cnpj,
            name = "Outro Nome Qualquer",
        });
        response.EnsureSuccessStatusCode();
        var preflight = await ReadJson(response);

        var candidate = preflight.GetProperty("candidates").EnumerateArray().First();
        Assert.Equal("Exact", candidate.GetProperty("confidence").GetString());
        Assert.Equal("Block", candidate.GetProperty("recommendedAction").GetString());
        Assert.Equal("Block", preflight.GetProperty("recommendedAction").GetString());
    }

    [Fact]
    public async Task Empresas_do_mesmo_grupo_com_o_mesmo_dominio_apenas_alertam()
    {

        var client = await AdminClientAsync();
        var domain = $"grupo{Guid.NewGuid():N}"[..16] + ".com.br";

        (await client.PostAsJsonAsync("/api/v1/companies", new
        {
            name = "Holding do Grupo",
            website = $"https://{domain}",
        })).EnsureSuccessStatusCode();

        var response = await client.PostAsJsonAsync("/api/v1/companies/duplicates/preflight", new
        {
            name = "Operadora do Grupo",
            website = $"https://www.{domain}/contato",
        });
        response.EnsureSuccessStatusCode();
        var preflight = await ReadJson(response);

        Assert.NotEmpty(preflight.GetProperty("candidates").EnumerateArray());
        Assert.NotEqual("Block", preflight.GetProperty("recommendedAction").GetString());
    }

    [Fact]
    public async Task Preflight_de_contato_exige_a_empresa()
    {

        var client = await AdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/contacts/duplicates/preflight", new
        {
            companyId = Guid.Empty,
            name = "Fulano",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Email_repetido_dentro_da_empresa_e_identidade_e_o_banco_recusa()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Empresa Contato {Guid.NewGuid():N}"[..30]);
        var email = $"contato-{Guid.NewGuid():N}@exemplo.com";

        (await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "Contato Original",
            email,
        })).EnsureSuccessStatusCode();

        var preflight = await client.PostAsJsonAsync("/api/v1/contacts/duplicates/preflight", new
        {
            companyId,
            email,
            name = "Outro Nome",
        });
        preflight.EnsureSuccessStatusCode();
        Assert.Equal("Block", (await ReadJson(preflight)).GetProperty("recommendedAction").GetString());

        var creation = await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "Contato Repetido",
            email,
        });
        Assert.Equal(HttpStatusCode.BadRequest, creation.StatusCode);
    }

    [Fact]
    public async Task A_conversao_sugere_a_empresa_ja_cadastrada_pelo_dominio_do_email()
    {

        var client = await AdminClientAsync();
        var domain = $"acme{Guid.NewGuid():N}"[..14] + ".com.br";

        var company = await client.PostAsJsonAsync("/api/v1/companies", new
        {
            name = "Acme Industria",
            website = $"https://{domain}",
        });
        company.EnsureSuccessStatusCode();
        var companyId = (await ReadJson(company)).GetProperty("id").GetString();

        var lead = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Joao da Acme",
            email = $"joao@{domain}",
            message = "Quero um orcamento.",
            consentAccepted = true,
            company = "Acme Industria",
        });
        lead.EnsureSuccessStatusCode();
        var leadId = (await ReadJson(lead)).GetProperty("id").GetString();

        var response = await client.GetAsync($"/api/v1/admin/leads/{leadId}/conversion-suggestions");
        response.EnsureSuccessStatusCode();

        var suggestions = await ReadJson(response);
        var suggested = suggestions.GetProperty("companies").EnumerateArray()
            .Select(x => x.GetProperty("id").GetString())
            .ToList();

        Assert.Contains(companyId, suggested);
    }

    [Fact]
    public async Task Sem_nada_parecido_a_conversao_nao_sugere_nada()
    {
        var client = await AdminClientAsync();

        var lead = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Lead Sem Par",
            email = $"{Guid.NewGuid():N}@dominio-que-nao-existe-{Guid.NewGuid():N}.com",
            message = "Primeiro contato do mundo.",
            consentAccepted = true,
        });
        lead.EnsureSuccessStatusCode();
        var leadId = (await ReadJson(lead)).GetProperty("id").GetString();

        var response = await client.GetAsync($"/api/v1/admin/leads/{leadId}/conversion-suggestions");
        response.EnsureSuccessStatusCode();

        var suggestions = await ReadJson(response);
        Assert.Empty(suggestions.GetProperty("companies").EnumerateArray());
        Assert.Empty(suggestions.GetProperty("contacts").EnumerateArray());
    }

    [Fact]
    public async Task Ignorar_um_falso_positivo_fica_registrado()
    {

        var client = await AdminClientAsync();
        var email = $"falso-positivo-{Guid.NewGuid():N}@exemplo.com";

        var first = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Cliente Que Voltou",
            email,
            message = "Primeiro contato.",
            consentAccepted = true,
        });
        first.EnsureSuccessStatusCode();
        var firstId = (await ReadJson(first)).GetProperty("id").GetString();

        var second = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Cliente Que Voltou",
            email,
            message = "Segundo contato, tres meses depois.",
            consentAccepted = true,
            acknowledgedDuplicateOf = firstId,
        });
        second.EnsureSuccessStatusCode();
        var secondId = (await ReadJson(second)).GetProperty("id").GetString();

        var audit = await client.GetAsync($"/api/v1/audit-logs?entityType=Lead&entityId={secondId}");
        audit.EnsureSuccessStatusCode();

        var actions = (await ReadJson(audit)).GetProperty("items").EnumerateArray()
            .Select(x => x.GetProperty("action").GetString())
            .ToList();

        Assert.Contains("LeadDuplicateAcknowledged", actions);
    }
}
