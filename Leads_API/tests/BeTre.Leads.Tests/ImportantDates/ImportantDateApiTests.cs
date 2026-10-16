using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    [Fact]
    public async Task Um_aniversario_e_cadastrado_sem_pedir_o_ano()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Empresa da data");
        var contactId = await CreateContactAsync(client, companyId, "Allan Jones");

        var created = await client.PostAsJsonAsync(
            $"/api/v1/contacts/{contactId}/important-dates",
            new { type = "PersonBirthday", day = 14, month = 3 });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, body.GetProperty("year").ValueKind);
        Assert.Equal(14, body.GetProperty("day").GetInt32());
    }

    [Fact]
    public async Task A_proxima_ocorrencia_vem_resolvida_do_servidor()
    {

        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Empresa da ocorrência");
        var contactId = await CreateContactAsync(client, companyId, "Contato bissexto");

        var created = await client.PostAsJsonAsync(
            $"/api/v1/contacts/{contactId}/important-dates",
            new { type = "PersonBirthday", day = 29, month = 2 });

        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        var next = body.GetProperty("nextOccurrence").GetString();

        Assert.NotNull(next);
        Assert.Contains("-02-2", next);
    }

    [Fact]
    public async Task A_empresa_registra_a_propria_fundacao()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Empresa fundada");

        var created = await client.PostAsJsonAsync(
            $"/api/v1/companies/{companyId}/important-dates",
            new { type = "CompanyAnniversary", day = 1, month = 6, year = 2010 });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var list = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/companies/{companyId}/important-dates");

        Assert.Equal(1, list.GetArrayLength());
        Assert.Equal(2010, list[0].GetProperty("year").GetInt32());
    }

    [Fact]
    public async Task Data_que_nao_existe_no_calendario_e_recusada_na_borda()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Empresa da data inválida");
        var contactId = await CreateContactAsync(client, companyId, "Contato inválido");

        var response = await client.PostAsJsonAsync(
            $"/api/v1/contacts/{contactId}/important-dates",
            new { type = "PersonBirthday", day = 31, month = 2 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Desativar_tira_da_tela_e_mantem_no_historico()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Empresa do ciclo");
        var contactId = await CreateContactAsync(client, companyId, "Contato do ciclo");

        var created = await client.PostAsJsonAsync(
            $"/api/v1/contacts/{contactId}/important-dates",
            new { type = "PersonBirthday", day = 5, month = 5 });

        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.DeleteAsync($"/api/v1/important-dates/{id}")).StatusCode);

        var list = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/contacts/{contactId}/important-dates");

        Assert.Equal(1, list.GetArrayLength());
        Assert.False(list[0].GetProperty("isActive").GetBoolean());

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.PostAsync($"/api/v1/important-dates/{id}/reactivate", null)).StatusCode);
    }

    [Fact]
    public async Task A_exportacao_LGPD_devolve_a_data_pessoal_do_titular()
    {
        var client = await AdminClientAsync();
        var email = $"titular-{Guid.NewGuid():N}@example.com";
        var companyId = await CreateCompanyAsync(client, "Empresa do titular");

        var contactResponse = await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "Titular com data",
            email,
            isPrimary = true
        });
        contactResponse.EnsureSuccessStatusCode();
        var contactId = (await contactResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        (await client.PostAsJsonAsync(
            $"/api/v1/contacts/{contactId}/important-dates",
            new { type = "PersonBirthday", day = 14, month = 3 })).EnsureSuccessStatusCode();

        var export = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/lgpd/data-subjects/export?email={Uri.EscapeDataString(email)}");

        Assert.Equal(1, export.GetProperty("summary").GetProperty("importantDates").GetInt32());

        var entity = export.GetProperty("entities").EnumerateArray()
            .Single(x => x.GetProperty("entityType").GetString() == "ImportantDate");

        Assert.Equal("14", entity.GetProperty("personalFields").GetProperty("day").GetString());

        Assert.Equal(
            JsonValueKind.Null,
            entity.GetProperty("personalFields").GetProperty("year").ValueKind);
    }

    [Fact]
    public async Task A_anonimizacao_apaga_a_data_pessoal_junto_com_o_contato()
    {

        var client = await AdminClientAsync();
        var email = $"anonimiza-{Guid.NewGuid():N}@example.com";
        var companyId = await CreateCompanyAsync(client, "Empresa a anonimizar");

        var contactResponse = await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "Titular a anonimizar",
            email,
            isPrimary = true
        });
        contactResponse.EnsureSuccessStatusCode();
        var contactId = (await contactResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        (await client.PostAsJsonAsync(
            $"/api/v1/contacts/{contactId}/important-dates",
            new { type = "PersonBirthday", day = 14, month = 3, year = 1990 })).EnsureSuccessStatusCode();

        var anonymize = await client.PostAsJsonAsync("/api/v1/lgpd/anonymize", new
        {
            email,
            reason = "Pedido do titular registrado no chamado 4711.",
            scope = new { leads = true, contacts = true, activities = true }
        });
        anonymize.EnsureSuccessStatusCode();

        var counts = (await anonymize.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("counts");
        Assert.Equal(1, counts.GetProperty("importantDates").GetInt32());

        var list = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/contacts/{contactId}/important-dates");

        Assert.Equal(1, list.GetArrayLength());
        Assert.Equal(JsonValueKind.Null, list[0].GetProperty("year").ValueKind);
        Assert.Equal(1, list[0].GetProperty("day").GetInt32());
        Assert.False(list[0].GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task A_anonimizacao_nao_apaga_a_data_da_empresa()
    {

        var client = await AdminClientAsync();
        var email = $"empresa-preservada-{Guid.NewGuid():N}@example.com";
        var companyId = await CreateCompanyAsync(client, "Empresa preservada");

        (await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "Contato da empresa preservada",
            email,
            isPrimary = true
        })).EnsureSuccessStatusCode();

        (await client.PostAsJsonAsync(
            $"/api/v1/companies/{companyId}/important-dates",
            new { type = "CompanyAnniversary", day = 1, month = 6, year = 2010 })).EnsureSuccessStatusCode();

        (await client.PostAsJsonAsync("/api/v1/lgpd/anonymize", new
        {
            email,
            reason = "Pedido do titular registrado no chamado 4712.",
            scope = new { leads = true, contacts = true, activities = true }
        })).EnsureSuccessStatusCode();

        var list = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/companies/{companyId}/important-dates");

        Assert.Equal(2010, list[0].GetProperty("year").GetInt32());
        Assert.True(list[0].GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task A_politica_de_retencao_declara_a_data_pessoal()
    {
        var client = await AdminClientAsync();

        var policies = await client.GetFromJsonAsync<JsonElement>("/api/v1/lgpd/retention-policies");

        Assert.Contains(
            policies.EnumerateArray(),
            policy => policy.GetProperty("entityType").GetString() == "ImportantDate");
    }
}
