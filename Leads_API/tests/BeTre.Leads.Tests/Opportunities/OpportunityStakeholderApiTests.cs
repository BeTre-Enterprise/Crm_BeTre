using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    private async Task<(HttpClient Client, Guid CompanyId, Guid OpportunityId)> DealForStakeholdersAsync()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Stake {Guid.NewGuid():N}"[..24]);
        var stageId = await CreateOpportunityStageAsync(client, $"Stake {Guid.NewGuid():N}"[..20], 81);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio com envolvidos");
        return (client, companyId, opportunityId);
    }

    private static async Task<Guid> AddStakeholderAsync(
        HttpClient client,
        Guid opportunityId,
        Guid contactId,
        string role,
        bool isPrimary = false)
    {
        var response = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/stakeholders", new
        {
            contactId,
            role,
            isPrimary
        });

        response.EnsureSuccessStatusCode();
        return Guid.Parse((await ReadJson(response)).GetProperty("id").GetString()!);
    }

    [Fact]
    public async Task Negocio_aceita_varias_pessoas_com_papeis_diferentes()
    {
        var (client, companyId, opportunityId) = await DealForStakeholdersAsync();

        var decisor = await CreateContactAsync(client, companyId, "Diretora Decisora");
        var tecnico = await CreateContactAsync(client, companyId, "Arquiteto Tecnico");
        var compras = await CreateContactAsync(client, companyId, "Analista de Compras");

        await AddStakeholderAsync(client, opportunityId, decisor, "DecisionMaker", isPrimary: true);
        await AddStakeholderAsync(client, opportunityId, tecnico, "Technical");
        await AddStakeholderAsync(client, opportunityId, compras, "Procurement");

        var list = await client.GetAsync($"/api/v1/opportunities/{opportunityId}/stakeholders");
        list.EnsureSuccessStatusCode();
        var stakeholders = await ReadJson(list);

        Assert.Equal(3, stakeholders.GetArrayLength());

        Assert.True(stakeholders[0].GetProperty("isPrimary").GetBoolean());
        Assert.Equal("Diretora Decisora", stakeholders[0].GetProperty("contactName").GetString());
    }

    [Fact]
    public async Task Primeiro_envolvido_vira_principal_sozinho()
    {
        var (client, companyId, opportunityId) = await DealForStakeholdersAsync();
        var contactId = await CreateContactAsync(client, companyId, "Unica Pessoa");

        await AddStakeholderAsync(client, opportunityId, contactId, "User");

        var list = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}/stakeholders"));
        Assert.True(list[0].GetProperty("isPrimary").GetBoolean());
    }

    [Fact]
    public async Task Trocar_o_principal_rebaixa_o_anterior_na_mesma_operacao()
    {
        var (client, companyId, opportunityId) = await DealForStakeholdersAsync();

        var primeiro = await CreateContactAsync(client, companyId, "Primeiro Interlocutor");
        var segundo = await CreateContactAsync(client, companyId, "Segundo Interlocutor");

        await AddStakeholderAsync(client, opportunityId, primeiro, "DecisionMaker", isPrimary: true);
        var segundoId = await AddStakeholderAsync(client, opportunityId, segundo, "Sponsor");

        (await client.PutAsJsonAsync($"/api/v1/opportunities/{opportunityId}/stakeholders/{segundoId}", new
        {
            contactId = segundo,
            role = "Sponsor",
            isPrimary = true
        })).EnsureSuccessStatusCode();

        var list = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}/stakeholders"));
        var primaries = list.EnumerateArray().Where(x => x.GetProperty("isPrimary").GetBoolean()).ToList();

        Assert.Single(primaries);
        Assert.Equal("Segundo Interlocutor", primaries[0].GetProperty("contactName").GetString());

        var deal = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}"));
        Assert.Equal(segundo, Guid.Parse(deal.GetProperty("primaryContactId").GetString()!));
    }

    [Fact]
    public async Task Mesma_pessoa_nao_entra_duas_vezes()
    {
        var (client, companyId, opportunityId) = await DealForStakeholdersAsync();
        var contactId = await CreateContactAsync(client, companyId, "Pessoa Repetida");

        await AddStakeholderAsync(client, opportunityId, contactId, "User");

        var again = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/stakeholders", new
        {
            contactId,
            role = "Influencer"
        });

        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task Pessoa_de_outra_empresa_e_recusada()
    {
        var (client, _, opportunityId) = await DealForStakeholdersAsync();
        var outraEmpresa = await CreateCompanyAsync(client, $"Outra {Guid.NewGuid():N}"[..24]);
        var contactId = await CreateContactAsync(client, outraEmpresa, "Pessoa de Fora");

        var response = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/stakeholders", new
        {
            contactId,
            role = "User"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Remover_o_principal_deixa_o_negocio_sem_interlocutor_declarado()
    {
        var (client, companyId, opportunityId) = await DealForStakeholdersAsync();
        var contactId = await CreateContactAsync(client, companyId, "Interlocutor Unico");
        var stakeholderId = await AddStakeholderAsync(client, opportunityId, contactId, "DecisionMaker", isPrimary: true);

        var removed = await client.DeleteAsync($"/api/v1/opportunities/{opportunityId}/stakeholders/{stakeholderId}");
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);

        var deal = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}"));
        Assert.Equal(JsonValueKind.Null, deal.GetProperty("primaryContactId").ValueKind);
    }

    [Fact]
    public async Task Overview_e_lista_expoem_principal_e_contagem_de_envolvidos()
    {
        var (client, companyId, opportunityId) = await DealForStakeholdersAsync();

        var decisor = await CreateContactAsync(client, companyId, "Decisora do Negocio");
        var tecnico = await CreateContactAsync(client, companyId, "Tecnico do Negocio");
        await AddStakeholderAsync(client, opportunityId, decisor, "DecisionMaker", isPrimary: true);
        await AddStakeholderAsync(client, opportunityId, tecnico, "Technical");

        var overview = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}/overview"));
        Assert.Equal(2, overview.GetProperty("metrics").GetProperty("stakeholderCount").GetInt32());
        Assert.Equal("Decisora do Negocio", overview.GetProperty("primaryContact").GetProperty("name").GetString());

        var list = await ReadJson(await client.GetAsync($"/api/v1/opportunities?companyId={companyId}"));
        var item = list.GetProperty("items").EnumerateArray()
            .Single(x => Guid.Parse(x.GetProperty("id").GetString()!) == opportunityId);

        Assert.Equal(2, item.GetProperty("stakeholderCount").GetInt32());
        Assert.Equal("Decisora do Negocio", item.GetProperty("primaryContactName").GetString());
    }
}
