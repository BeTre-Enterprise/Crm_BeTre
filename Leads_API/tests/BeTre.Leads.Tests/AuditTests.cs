using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BeTre.Leads.Application.Audit;

public partial class IntegrationTests
{
    private static async Task<JsonElement> FindAuditEntryAsync(
        HttpClient adminClient,
        string action,
        string entityId)
    {
        var response = await adminClient.GetAsync(
            $"/api/v1/audit-logs?action={action}&entityId={entityId}&pageSize=50");

        response.EnsureSuccessStatusCode();
        var json = await ReadJson(response);

        var entry = json.GetProperty("items").EnumerateArray().FirstOrDefault();
        Assert.True(entry.ValueKind == JsonValueKind.Object, $"Nenhum audit `{action}` para {entityId}.");
        return entry;
    }

    [Fact]
    public async Task Audit_carrega_o_mesmo_correlation_id_da_requisicao()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add(RequestIdHeader, "audit-correlacao-1");

        var companyId = await CreateCompanyAsync(client, "Empresa Correlacao");

        var entry = await FindAuditEntryAsync(client, AuditActions.CompanyCreate, companyId.ToString());

        Assert.Equal("audit-correlacao-1", entry.GetProperty("requestId").GetString());
        Assert.False(string.IsNullOrWhiteSpace(entry.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task Audit_de_update_guarda_so_o_campo_que_mudou()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var companyId = await CreateCompanyAsync(client, "Empresa Antes");

        var update = await client.PutAsJsonAsync($"/api/v1/companies/{companyId}", new
        {
            name = "Empresa Depois"
        });
        update.EnsureSuccessStatusCode();

        var entry = await FindAuditEntryAsync(client, AuditActions.CompanyUpdate, companyId.ToString());
        using var before = JsonDocument.Parse(entry.GetProperty("oldValuesJson").GetString()!);
        using var after = JsonDocument.Parse(entry.GetProperty("newValuesJson").GetString()!);

        Assert.Equal("Empresa Antes", before.RootElement.GetProperty("name").GetString());
        Assert.Equal("Empresa Depois", after.RootElement.GetProperty("name").GetString());

        Assert.False(before.RootElement.TryGetProperty("id", out _));
        Assert.False(after.RootElement.TryGetProperty("id", out _));
    }

    [Fact]
    public async Task Audit_de_acao_comercial_rotineira_nao_guarda_user_agent()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("BeTreTests/1.0");

        var companyId = await CreateCompanyAsync(client, "Empresa Sem Origem");

        var entry = await FindAuditEntryAsync(client, AuditActions.CompanyCreate, companyId.ToString());

        Assert.Equal(JsonValueKind.Null, entry.GetProperty("userAgent").ValueKind);
    }

    [Fact]
    public async Task Audit_de_acao_de_seguranca_guarda_user_agent()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        var adminToken = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("BeTreTests/1.0");

        var created = await client.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Usuario Origem",
            email = "origem@example.com",
            password = "Origem123!test",
            roles = new[] { "Leitura" }
        });
        created.EnsureSuccessStatusCode();
        var userId = (await ReadJson(created)).GetProperty("id").GetString()!;

        var entry = await FindAuditEntryAsync(client, AuditActions.UserCreate, userId);

        Assert.Equal("BeTreTests/1.0", entry.GetProperty("userAgent").GetString());
    }

    [Fact]
    public async Task Audit_nunca_guarda_segredo_mesmo_quando_o_payload_vem_pronto()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        var token = await LoginAndGetToken(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var created = await client.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Usuario Segredo",
            email = "segredo@example.com",
            password = "Segredo123!test",
            roles = new[] { "Leitura" }
        });
        created.EnsureSuccessStatusCode();
        var userId = (await ReadJson(created)).GetProperty("id").GetString()!;

        var entry = await FindAuditEntryAsync(client, AuditActions.UserCreate, userId);
        var payload = entry.GetProperty("newValuesJson").GetString() ?? string.Empty;

        Assert.DoesNotContain("Segredo123!test", payload, StringComparison.Ordinal);
    }
}
