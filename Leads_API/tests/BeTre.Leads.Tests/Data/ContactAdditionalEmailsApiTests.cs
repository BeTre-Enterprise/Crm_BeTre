using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    [Fact]
    public async Task Os_enderecos_extras_voltam_na_leitura()
    {
        var client = await AdminClientAsync();

        var companyId = await CreateCompanyAsync(client, "ONIUM Engenharia");
        var created = await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "Allan Jones",
            email = "allan@onium.com.br",
            additionalEmails = new[] { "allan.jones@onium.com.br", "financeiro@onium.com.br" },
            isPrimary = true
        });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var id = (await created.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetString();

        var read = await client.GetFromJsonAsync<JsonElement>($"/api/v1/contacts/{id}");
        var emails = read.GetProperty("additionalEmails")
            .EnumerateArray()
            .Select(item => item.GetString())
            .ToArray();

        Assert.Equal(
            new[] { "allan.jones@onium.com.br", "financeiro@onium.com.br" },
            emails);
    }

    [Fact]
    public async Task Um_endereco_extra_invalido_e_recusado_no_cadastro()
    {

        var client = await AdminClientAsync();

        var companyId = await CreateCompanyAsync(client, "ONIUM Engenharia");
        var response = await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "Allan Jones",
            additionalEmails = new[] { "nao é um e-mail" }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
