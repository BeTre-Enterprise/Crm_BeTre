using System.Net;
using System.Net.Http.Json;

public partial class IntegrationTests
{
    private async Task<Guid> CreateConvertibleLeadAsync(HttpClient client, string name, string? company = null)
    {
        var response = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name,
            email = $"{Guid.NewGuid():N}@exemplo.com",
            message = "Quero conhecer o trabalho de voces.",
            consentAccepted = true,
            company,
        });

        response.EnsureSuccessStatusCode();
        return Guid.Parse((await ReadJson(response)).GetProperty("id").GetString()!);
    }

    [Fact]
    public async Task Conversao_sem_oportunidade_e_valida_e_rastreavel()
    {
        var client = await AdminClientAsync();
        var leadId = await CreateConvertibleLeadAsync(client, "Contato Que Se Apresentou", "Futura Cliente Ltda");

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Futura Cliente Ltda" },
            contact = new { name = "Contato Que Se Apresentou" },
            createOpportunity = false,
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await ReadJson(response);

        Assert.Null(result.GetProperty("opportunityId").GetString());
        Assert.True(result.GetProperty("companyCreated").GetBoolean());
        Assert.True(result.GetProperty("contactCreated").GetBoolean());

        var lead = await ReadJson(await client.GetAsync($"/api/v1/admin/leads/{leadId}"));
        Assert.Equal("Processed", lead.GetProperty("status").GetString());
        Assert.NotNull(lead.GetProperty("convertedCompanyId").GetString());
        Assert.NotNull(lead.GetProperty("convertedContactId").GetString());
        Assert.Null(lead.GetProperty("convertedOpportunityId").GetString());
        Assert.NotNull(lead.GetProperty("qualifiedAt").GetString());
    }

    [Fact]
    public async Task Conversao_com_oportunidade_cria_a_oportunidade_com_os_termos_informados()
    {
        var client = await AdminClientAsync();
        var leadId = await CreateConvertibleLeadAsync(client, "Cliente Com Negocio", "Negocio Certo SA");
        var closeDate = new DateTime(2027, 3, 31, 0, 0, 0, DateTimeKind.Utc);

        var stageId = await CreateOpportunityStageAsync(client, $"Etapa Conversao {Guid.NewGuid():N}"[..28], 810);

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Negocio Certo SA" },
            contact = new { name = "Cliente Com Negocio" },
            createOpportunity = true,
            opportunity = new
            {
                title = "Plataforma de vendas",
                stageId,
                expectedValue = 120000m,
                probability = 0.4m,
                expectedCloseDate = closeDate,
                revenueRecurrence = "Monthly",
            },
        });

        response.EnsureSuccessStatusCode();
        var opportunityId = (await ReadJson(response)).GetProperty("opportunityId").GetString();
        Assert.NotNull(opportunityId);

        var opportunity = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}"));
        Assert.Equal("Plataforma de vendas", opportunity.GetProperty("title").GetString());
        Assert.Equal("Monthly", opportunity.GetProperty("revenueRecurrence").GetString());
        Assert.Equal(120000m, opportunity.GetProperty("expectedValue").GetDecimal());
    }

    [Fact]
    public async Task Termos_de_oportunidade_com_create_false_sao_recusados()
    {

        var client = await AdminClientAsync();
        var leadId = await CreateConvertibleLeadAsync(client, "Lead Contraditorio", "Empresa X");

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa X" },
            contact = new { name = "Lead Contraditorio" },
            createOpportunity = false,
            opportunity = new { title = "Oportunidade que nao vai existir" },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Pedir_oportunidade_sem_os_termos_e_recusado()
    {
        var client = await AdminClientAsync();
        var leadId = await CreateConvertibleLeadAsync(client, "Lead Sem Termos", "Empresa Y");

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa Y" },
            contact = new { name = "Lead Sem Termos" },
            createOpportunity = true,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Empresa_e_contato_existentes_sao_reaproveitados_e_nao_duplicados()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Conta Existente {Guid.NewGuid():N}"[..28]);
        var contactId = await CreateContactAsync(client, companyId, "Contato Existente");
        var leadId = await CreateConvertibleLeadAsync(client, "Novo Contato Do Mesmo Cliente");

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { companyId },
            contact = new { contactId },
            createOpportunity = false,
        });

        response.EnsureSuccessStatusCode();
        var result = await ReadJson(response);

        Assert.Equal(companyId.ToString(), result.GetProperty("companyId").GetString());
        Assert.Equal(contactId.ToString(), result.GetProperty("contactId").GetString());
        Assert.False(result.GetProperty("companyCreated").GetBoolean());
        Assert.False(result.GetProperty("contactCreated").GetBoolean());
    }

    [Fact]
    public async Task Contato_de_outra_empresa_e_recusado()
    {

        var client = await AdminClientAsync();
        var companyA = await CreateCompanyAsync(client, $"Empresa A {Guid.NewGuid():N}"[..24]);
        var companyB = await CreateCompanyAsync(client, $"Empresa B {Guid.NewGuid():N}"[..24]);
        var contactOfB = await CreateContactAsync(client, companyB, "Contato da B");
        var leadId = await CreateConvertibleLeadAsync(client, "Lead Trocado");

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { companyId = companyA },
            contact = new { contactId = contactOfB },
            createOpportunity = false,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Empresa_inexistente_e_recusada_sem_deixar_rastro()
    {
        var client = await AdminClientAsync();
        var leadId = await CreateConvertibleLeadAsync(client, "Lead Com Empresa Fantasma");

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { companyId = Guid.NewGuid() },
            contact = new { name = "Alguem" },
            createOpportunity = false,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var lead = await ReadJson(await client.GetAsync($"/api/v1/admin/leads/{leadId}"));
        Assert.Equal("Created", lead.GetProperty("status").GetString());
        Assert.Null(lead.GetProperty("convertedCompanyId").GetString());
        Assert.Null(lead.GetProperty("qualifiedAt").GetString());
    }

    [Fact]
    public async Task Repetir_a_conversao_nao_cria_um_segundo_conjunto_de_registros()
    {
        var client = await AdminClientAsync();
        var leadId = await CreateConvertibleLeadAsync(client, "Lead Convertido Duas Vezes", "Empresa Unica");

        var first = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa Unica" },
            contact = new { name = "Lead Convertido Duas Vezes" },
            createOpportunity = false,
        });
        first.EnsureSuccessStatusCode();
        var companyId = (await ReadJson(first)).GetProperty("companyId").GetString();

        var second = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa Unica" },
            contact = new { name = "Lead Convertido Duas Vezes" },
            createOpportunity = false,
        });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("lead_already_qualified", (await ReadJson(second)).GetProperty("code").GetString());

        var lead = await ReadJson(await client.GetAsync($"/api/v1/admin/leads/{leadId}"));
        Assert.Equal(companyId, lead.GetProperty("convertedCompanyId").GetString());
    }

    [Fact]
    public async Task Lead_descartado_nao_e_convertido()
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var reasonId = await CreateReasonAsync(client, "lead-disqualification-reasons", $"sem-fit-{suffix}");
        var leadId = await CreateConvertibleLeadAsync(client, "Lead Descartado");

        (await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/discard", new
        {
            disqualificationReasonId = reasonId,
        })).EnsureSuccessStatusCode();

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa Qualquer" },
            contact = new { name = "Lead Descartado" },
            createOpportunity = false,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task O_endpoint_legado_continua_criando_oportunidade()
    {

        var client = await AdminClientAsync();
        var leadId = await CreateConvertibleLeadAsync(client, "Lead Pelo Caminho Antigo", "Empresa Legada");
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa Legada {Guid.NewGuid():N}"[..26], 811);

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/qualify", new
        {
            company = new { name = "Empresa Legada" },
            contact = new { name = "Lead Pelo Caminho Antigo" },
            opportunity = new { title = "Negocio pelo caminho antigo", stageId },
        });

        response.EnsureSuccessStatusCode();
        var result = await ReadJson(response);

        Assert.NotEqual(Guid.Empty.ToString(), result.GetProperty("opportunityId").GetString());
        Assert.NotNull(result.GetProperty("qualifiedAt").GetString());
    }
}
