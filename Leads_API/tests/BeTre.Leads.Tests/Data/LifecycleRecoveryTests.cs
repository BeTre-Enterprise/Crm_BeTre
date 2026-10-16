using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

public partial class IntegrationTests
{
    [Theory]
    [InlineData("labor-roles")]
    [InlineData("pricing-templates")]
    [InlineData("opportunity-categories")]
    public async Task Inativar_e_reativar_devolve_o_registro_a_operacao(string resource)
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));

        var id = await CreateReferenceAsync(client, resource);

        var deactivated = await client.PostAsync($"/api/v1/{resource}/{id}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
        Assert.False((await ReadJson(deactivated)).GetProperty("isActive").GetBoolean());

        var reactivated = await client.PostAsync($"/api/v1/{resource}/{id}/activate", null);
        Assert.Equal(HttpStatusCode.OK, reactivated.StatusCode);
        Assert.True((await ReadJson(reactivated)).GetProperty("isActive").GetBoolean());
    }

    [Theory]
    [InlineData("labor-roles")]
    [InlineData("pricing-templates")]
    [InlineData("opportunity-categories")]
    public async Task Reativar_o_que_ja_esta_ativo_nao_e_erro(string resource)
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));

        var id = await CreateReferenceAsync(client, resource);

        var response = await client.PostAsync($"/api/v1/{resource}/{id}/activate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await ReadJson(response)).GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Registro_com_soft_delete_continua_alcancavel_pela_LGPD()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));

        var email = $"titular.{Guid.NewGuid():N}@example.com";

        var created = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Titular Soft Delete",
            email,
            message = "Mensagem",
            consentAccepted = true,
            consentVersion = "v1"
        });
        created.EnsureSuccessStatusCode();
        var leadId = Guid.Parse((await ReadJson(created)).GetProperty("id").GetString()!);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/admin/leads/{leadId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/admin/leads/{leadId}")).StatusCode);

        var export = await client.GetAsync($"/api/v1/lgpd/data-subjects/export?email={Uri.EscapeDataString(email)}");
        export.EnsureSuccessStatusCode();

        Assert.Contains(email, await export.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<Guid> CreateReferenceAsync(HttpClient client, string resource)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];

        object body = resource switch
        {
            "labor-roles" => new { name = $"Cargo {suffix}", level = "Pleno", description = (string?)null },
            "pricing-templates" => new { name = $"Template {suffix}", markupPercent = 0.2m, discountPercent = 0m, notes = (string?)null },
            "opportunity-categories" => new { name = $"Categoria {suffix}", description = (string?)null },
            _ => throw new ArgumentOutOfRangeException(nameof(resource), resource, "Recurso sem fabrica no teste.")
        };

        var response = await client.PostAsJsonAsync($"/api/v1/{resource}", body);
        response.EnsureSuccessStatusCode();

        return Guid.Parse((await ReadJson(response)).GetProperty("id").GetString()!);
    }
}
