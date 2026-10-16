using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BeTre.Leads.Application.Auth;
using Microsoft.AspNetCore.Mvc.Testing;

public partial class IntegrationTests
{
    private static async Task<HttpClient> ClientForRoleAsync(
        WebApplicationFactory<Program> factory,
        string role,
        string email,
        string password = "Role123!test")
    {
        await CreateUserAsync(factory.Services, role, email, password);

        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client, email, password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<HttpClient> AdminClientAsync(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task Papel_de_leitura_nao_executa_mutation_de_dominio()
    {

        var factory = CreateFactory();
        var readClient = await ClientForRoleAsync(factory, AuthRoles.Leitura, "authz-read@example.com");

        var attempts = new (string Description, Task<HttpResponseMessage> Call)[]
        {
            ("criar empresa", readClient.PostAsJsonAsync("/api/v1/companies", new { name = "Bloqueada" })),
            ("criar contato", readClient.PostAsJsonAsync("/api/v1/contacts", new { name = "Bloqueado" })),
            ("criar atividade", readClient.PostAsJsonAsync("/api/v1/activities", new
            {
                type = "Call",
                subject = "Bloqueada",
                dueAt = DateTime.UtcNow.AddDays(1)
            })),
            ("criar nota", readClient.PostAsJsonAsync("/api/v1/notes", new
            {
                entityType = "Company",
                entityId = Guid.NewGuid(),
                body = "Bloqueada"
            })),
        };

        foreach (var (description, call) in attempts)
        {
            var response = await call;
            Assert.True(
                response.StatusCode == HttpStatusCode.Forbidden,
                $"`Leitura` conseguiu {description}: {(int)response.StatusCode}.");
        }
    }

    [Fact]
    public async Task Papel_de_leitura_marca_a_propria_notificacao_como_lida()
    {

        var factory = CreateFactory();
        var readClient = await ClientForRoleAsync(factory, AuthRoles.Leitura, "authz-read-notify@example.com");

        var response = await readClient.PostAsync($"/api/v1/notifications/{Guid.NewGuid()}/mark-read", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Papel_comercial_nao_alcanca_capability_sensivel()
    {
        var factory = CreateFactory();
        var salesClient = await ClientForRoleAsync(factory, AuthRoles.Comercial, "authz-sales@example.com");

        var sensitive = new (string Description, Task<HttpResponseMessage> Call)[]
        {
            ("listar usuarios", salesClient.GetAsync("/api/v1/users")),
            ("ler auditoria", salesClient.GetAsync("/api/v1/audit-logs")),
            ("exportar dados LGPD", salesClient.GetAsync("/api/v1/lgpd/data-subjects/export?email=alvo@example.com")),
            ("anonimizar", salesClient.PostAsJsonAsync("/api/v1/lgpd/anonymize", new { email = "alvo@example.com" })),
            ("ler politica de retencao", salesClient.GetAsync("/api/v1/lgpd/retention-policies")),
        };

        foreach (var (description, call) in sensitive)
        {
            var response = await call;
            Assert.True(
                response.StatusCode == HttpStatusCode.Forbidden,
                $"`Comercial` conseguiu {description}: {(int)response.StatusCode}.");
        }
    }

    [Fact]
    public async Task Papel_comercial_nao_configura_o_funil()
    {

        var factory = CreateFactory();
        var salesClient = await ClientForRoleAsync(factory, AuthRoles.Comercial, "authz-sales-config@example.com");

        var stage = await salesClient.PostAsJsonAsync("/api/v1/opportunity-stages", new
        {
            name = "Etapa nao autorizada",
            sortOrder = 99
        });
        Assert.Equal(HttpStatusCode.Forbidden, stage.StatusCode);

        var category = await salesClient.PostAsJsonAsync("/api/v1/opportunity-categories", new
        {
            name = "Categoria nao autorizada"
        });
        Assert.Equal(HttpStatusCode.Forbidden, category.StatusCode);

        var list = await salesClient.GetAsync("/api/v1/opportunity-stages");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
    }

    [Fact]
    public async Task Papel_comercial_nao_consolida_registros()
    {

        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var salesClient = await ClientForRoleAsync(factory, AuthRoles.Comercial, "authz-sales-merge@example.com");

        var winner = await CreateCompanyAsync(adminClient, "Vencedora Autorizacao");
        var loser = await CreateCompanyAsync(adminClient, "Perdedora Autorizacao");

        var response = await salesClient.PostAsJsonAsync(
            $"/api/v1/companies/{winner}/merge",
            new { loserId = loser });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Gestor_comercial_le_auditoria_e_papel_de_leitura_nao()
    {

        var factory = CreateFactory();

        var managerClient = await ClientForRoleAsync(factory, AuthRoles.GestorComercial, "authz-manager@example.com");
        var readClient = await ClientForRoleAsync(factory, AuthRoles.Leitura, "authz-read-audit@example.com");

        Assert.Equal(HttpStatusCode.OK, (await managerClient.GetAsync("/api/v1/audit-logs")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readClient.GetAsync("/api/v1/audit-logs")).StatusCode);
    }

    [Fact]
    public async Task Documento_da_proposta_exige_a_mesma_permissao_em_html_e_em_pdf()
    {

        var factory = CreateFactory();
        var readClient = await ClientForRoleAsync(factory, AuthRoles.Leitura, "authz-read-proposal@example.com");

        var id = Guid.NewGuid();

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await readClient.GetAsync($"/api/v1/proposals/{id}/document.html")).StatusCode);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await readClient.GetAsync($"/api/v1/proposals/{id}/document.pdf")).StatusCode);
    }

    [Fact]
    public async Task Comercial_nao_apaga_oportunidade_de_outro_responsavel()
    {

        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);

        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "authz-owner@example.com", "Role123!test");
        var intruderClient = await ClientForRoleAsync(factory, AuthRoles.Comercial, "authz-intruder@example.com");

        var companyId = await CreateCompanyAsync(adminClient, "Empresa Ownership");
        var stageId = await CreateOpportunityStageAsync(adminClient, "Etapa Ownership", 1);
        var opportunityId = await CreateOpportunityAsync(adminClient, companyId, stageId, "Oportunidade de outro");

        var assign = await adminClient.PutAsJsonAsync($"/api/v1/opportunities/{opportunityId}", new
        {
            title = "Oportunidade de outro",
            companyId,
            stageId,
            expectedValue = 1000m,
            probability = 0.5m,
            ownerUserId = owner.Id
        });
        assign.EnsureSuccessStatusCode();

        var response = await intruderClient.DeleteAsync($"/api/v1/opportunities/{opportunityId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var json = await ReadJson(response);
        Assert.Equal("forbidden_outside_ownership", json.GetProperty("code").GetString());

        Assert.Equal(
            HttpStatusCode.OK,
            (await adminClient.GetAsync($"/api/v1/opportunities/{opportunityId}")).StatusCode);
    }

    [Fact]
    public async Task Comercial_apaga_a_propria_oportunidade()
    {

        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "authz-self-owner@example.com", "Role123!test");

        var ownerClient = factory.CreateClient();
        var ownerToken = await LoginAndGetToken(ownerClient, "authz-self-owner@example.com", "Role123!test");
        ownerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);

        var companyId = await CreateCompanyAsync(adminClient, "Empresa Ownership Propria");
        var stageId = await CreateOpportunityStageAsync(adminClient, "Etapa Ownership Propria", 1);
        var opportunityId = await CreateOpportunityAsync(adminClient, companyId, stageId, "Oportunidade propria");

        var assign = await adminClient.PutAsJsonAsync($"/api/v1/opportunities/{opportunityId}", new
        {
            title = "Oportunidade propria",
            companyId,
            stageId,
            expectedValue = 1000m,
            probability = 0.5m,
            ownerUserId = owner.Id
        });
        assign.EnsureSuccessStatusCode();

        var response = await ownerClient.DeleteAsync($"/api/v1/opportunities/{opportunityId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Gestor_apaga_oportunidade_de_qualquer_responsavel()
    {
        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "authz-manager-target@example.com", "Role123!test");
        var managerClient = await ClientForRoleAsync(factory, AuthRoles.GestorComercial, "authz-manager-delete@example.com");

        var companyId = await CreateCompanyAsync(adminClient, "Empresa Ownership Gestor");
        var stageId = await CreateOpportunityStageAsync(adminClient, "Etapa Ownership Gestor", 1);
        var opportunityId = await CreateOpportunityAsync(adminClient, companyId, stageId, "Oportunidade do time");

        var assign = await adminClient.PutAsJsonAsync($"/api/v1/opportunities/{opportunityId}", new
        {
            title = "Oportunidade do time",
            companyId,
            stageId,
            expectedValue = 1000m,
            probability = 0.5m,
            ownerUserId = owner.Id
        });
        assign.EnsureSuccessStatusCode();

        var response = await managerClient.DeleteAsync($"/api/v1/opportunities/{opportunityId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Oportunidade_inexistente_responde_404_mesmo_com_escopo_estreito()
    {

        var factory = CreateFactory();
        var salesClient = await ClientForRoleAsync(factory, AuthRoles.Comercial, "authz-missing@example.com");

        var response = await salesClient.DeleteAsync($"/api/v1/opportunities/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Comercial_nao_apaga_atividade_de_outro_responsavel()
    {
        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var intruderClient = await ClientForRoleAsync(factory, AuthRoles.Comercial, "authz-activity-intruder@example.com");
        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "authz-activity-owner@example.com", "Role123!test");

        var companyId = await CreateCompanyAsync(adminClient, "Authz Activity Company");
        var activityId = await CreateActivityAsync(adminClient, "Atividade de outro", new
        {
            type = "Call",
            subject = "Atividade de outro",
            body = "Corpo",
            dueAt = DateTime.UtcNow.AddDays(1),
            companyId,
            ownerUserId = owner.Id
        });

        var response = await intruderClient.DeleteAsync($"/api/v1/activities/{activityId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Comercial_nao_apaga_estimativa_de_oportunidade_alheia()
    {

        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var intruderClient = await ClientForRoleAsync(factory, AuthRoles.Comercial, "authz-estimate-intruder@example.com");
        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "authz-estimate-owner@example.com", "Role123!test");

        var companyId = await CreateCompanyAsync(adminClient, "Empresa Estimativa Ownership");
        var stageId = await CreateOpportunityStageAsync(adminClient, "Etapa Estimativa Ownership", 1);
        var opportunityId = await CreateOpportunityAsync(adminClient, companyId, stageId, "Oportunidade com estimativa");

        var assign = await adminClient.PutAsJsonAsync($"/api/v1/opportunities/{opportunityId}", new
        {
            title = "Oportunidade com estimativa",
            companyId,
            stageId,
            expectedValue = 1000m,
            probability = 0.5m,
            ownerUserId = owner.Id
        });
        assign.EnsureSuccessStatusCode();

        var laborRoleId = await CreateLaborRoleAsync(adminClient, "Dev Estimativa Ownership");
        await CreateRateCardRateAsync(adminClient, laborRoleId);
        var estimateId = await CreateEstimateAsync(adminClient, opportunityId, laborRoleId);

        var response = await intruderClient.DeleteAsync($"/api/v1/estimates/{estimateId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

}
