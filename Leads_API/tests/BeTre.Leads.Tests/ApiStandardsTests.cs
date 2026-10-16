using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;

public partial class IntegrationTests
{

    private static void AssertIsApiError(JsonElement json, int expectedStatus, string? expectedCode = null)
    {
        Assert.Equal(expectedStatus, json.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("message").GetString()));

        Assert.False(json.TryGetProperty("title", out _), "Resposta de erro voltou como ProblemDetails, nao como ApiError.");
        Assert.False(json.TryGetProperty("type", out _), "Resposta de erro voltou como ProblemDetails, nao como ApiError.");

        if (expectedCode is not null)
            Assert.Equal(expectedCode, json.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Erro_404_usa_shape_ApiError_e_nao_ProblemDetails()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = await client.GetAsync($"/api/v1/companies/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
        Assert.Equal("application/json", resp.Content.Headers.ContentType?.MediaType);
        AssertIsApiError(await ReadJson(resp), 404, "not_found");
    }

    [Fact]
    public async Task Erro_401_usa_shape_ApiError_e_nao_ProblemDetails()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();

        var resp = await client.GetAsync("/api/v1/companies");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        AssertIsApiError(await ReadJson(resp), 401, "unauthorized");
    }

    [Fact]
    public async Task Erro_403_usa_shape_ApiError_e_nao_ProblemDetails()
    {
        var factory = CreateFactory();
        var adminClient = factory.CreateClient();
        var adminToken = await LoginAndGetToken(adminClient);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "api-standards-read@example.com", "Read123!test");

        var readClient = factory.CreateClient();
        var readToken = await LoginAndGetToken(readClient, "api-standards-read@example.com", "Read123!test");
        readClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", readToken);

        var resp = await readClient.PostAsJsonAsync("/api/v1/companies", new { name = "Blocked Company" });

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
        AssertIsApiError(await ReadJson(resp), 403, "forbidden");
    }

    [Fact]
    public async Task Erro_de_validacao_traz_code_estavel_e_lista_de_campos()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = await client.PostAsJsonAsync("/api/v1/companies", new { name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var json = await ReadJson(resp);
        AssertIsApiError(json, 400, "validation_error");
        Assert.True(json.GetProperty("errors").GetArrayLength() > 0);
    }

    public static TheoryData<string> PagedEndpoints =>
    [
        "/api/v1/companies",
        "/api/v1/contacts",
        "/api/v1/opportunities",
        "/api/v1/activities",
        "/api/v1/service-catalog",
    ];

    [Theory]
    [MemberData(nameof(PagedEndpoints))]
    public async Task Paginacao_aplica_o_mesmo_teto_em_todos_os_endpoints(string endpoint)
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var above = await ReadJson(await client.GetAsync($"{endpoint}?page=1&pageSize={Pagination.MaxPageSize + 1}"));
        Assert.Equal(Pagination.DefaultPageSize, above.GetProperty("pageSize").GetInt32());

        var atLimit = await ReadJson(await client.GetAsync($"{endpoint}?page=1&pageSize={Pagination.MaxPageSize}"));
        Assert.Equal(Pagination.MaxPageSize, atLimit.GetProperty("pageSize").GetInt32());

        var nonPositive = await ReadJson(await client.GetAsync($"{endpoint}?page=0&pageSize=0"));
        Assert.Equal(1, nonPositive.GetProperty("page").GetInt32());
        Assert.Equal(Pagination.DefaultPageSize, nonPositive.GetProperty("pageSize").GetInt32());
    }

    private static readonly byte[] StaleRowVersion = [9, 9, 9, 9, 9, 9, 9, 9];

    private static async Task AssertConcurrencyConflictAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var json = await ReadJson(response);
        AssertIsApiError(json, 409, "concurrency_conflict");
    }

    [Fact]
    public async Task Contacts_update_com_rowversion_obsoleta_retorna_conflito()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Concurrency Contact Company");
        var contactId = await CreateContactAsync(client, companyId, "Concurrency Contact");

        var resp = await client.PutAsJsonAsync($"/api/v1/contacts/{contactId}", new
        {
            companyId,
            name = "Concurrency Contact Updated",
            isPrimary = true,
            rowVersion = StaleRowVersion
        });

        await AssertConcurrencyConflictAsync(resp);
    }

    [Fact]
    public async Task Opportunities_update_com_rowversion_obsoleta_retorna_conflito()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Concurrency Opportunity Company");
        var stageId = await CreateOpportunityStageAsync(client, $"Concurrency Stage {Guid.NewGuid():N}", 900);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Concurrency Opportunity");

        var resp = await client.PutAsJsonAsync($"/api/v1/opportunities/{opportunityId}", new
        {
            title = "Concurrency Opportunity Updated",
            companyId,
            stageId,
            revenueRecurrence = "OneTime",
            rowVersion = StaleRowVersion
        });

        await AssertConcurrencyConflictAsync(resp);
    }

    [Fact]
    public async Task Estimates_update_com_rowversion_obsoleta_retorna_conflito()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Concurrency Estimate Company");
        var stageId = await CreateOpportunityStageAsync(client, $"Concurrency Estimate Stage {Guid.NewGuid():N}", 901);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Concurrency Estimate Opportunity");
        var laborRoleId = await CreateLaborRoleAsync(client, $"Concurrency Role {Guid.NewGuid():N}");
        await CreateRateCardRateAsync(client, laborRoleId);
        var estimateId = await CreateEstimateAsync(client, opportunityId, laborRoleId);

        var resp = await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}", new
        {
            notes = "Concurrency estimate updated",
            lines = new[] { new { laborRoleId, description = "Delivery", hours = 12m } },
            rowVersion = StaleRowVersion
        });

        await AssertConcurrencyConflictAsync(resp);
    }

    [Fact]
    public async Task Proposals_update_com_rowversion_obsoleta_retorna_conflito()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Concurrency Proposal Company");
        var stageId = await CreateOpportunityStageAsync(client, $"Concurrency Proposal Stage {Guid.NewGuid():N}", 902);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Concurrency Proposal Opportunity");
        var proposalId = await CreateProposalAsync(client, opportunityId);

        var resp = await client.PutAsJsonAsync($"/api/v1/proposals/{proposalId}", new
        {
            notes = "Concurrency proposal updated",
            items = new[]
            {
                new { title = "Implementation package", description = "Commercial item", quantity = 2m, unitPrice = 500m }
            },
            rowVersion = StaleRowVersion
        });

        await AssertConcurrencyConflictAsync(resp);
    }
}
