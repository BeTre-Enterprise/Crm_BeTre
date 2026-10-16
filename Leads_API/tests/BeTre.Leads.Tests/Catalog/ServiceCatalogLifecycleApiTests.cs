using System.Net;
using System.Net.Http.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public partial class IntegrationTests
{
    private async Task<(HttpClient Client, Guid CompanyId, Guid OpportunityId)> CatalogContextAsync()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Catalogo {Guid.NewGuid():N}"[..24]);
        var stageId = await CreateOpportunityStageAsync(client, $"Cat {Guid.NewGuid():N}"[..18], 61);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio do catalogo");
        return (client, companyId, opportunityId);
    }

    [Fact]
    public async Task Item_nunca_usado_pode_ser_removido_com_motivo()
    {
        var client = await AdminClientAsync();
        var id = await CreateServiceCatalogItemAsync(client, $"DEL-{Guid.NewGuid():N}"[..12], "Item descartavel");

        var resp = await client.DeleteAsync($"/api/v1/service-catalog/{id}?reason=Cadastrado por engano");
        Assert.Equal(HttpStatusCode.NoContent, resp.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/service-catalog/{id}")).StatusCode);
    }

    [Fact]
    public async Task Remocao_sem_motivo_e_recusada()
    {

        var client = await AdminClientAsync();
        var id = await CreateServiceCatalogItemAsync(client, $"NOR-{Guid.NewGuid():N}"[..12], "Sem motivo");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.DeleteAsync($"/api/v1/service-catalog/{id}")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/service-catalog/{id}")).StatusCode);
    }

    [Fact]
    public async Task Item_usado_em_proposta_nao_e_removido_e_o_conflito_diz_onde_ele_esta()
    {
        var (client, _, opportunityId) = await CatalogContextAsync();
        var id = await CreateServiceCatalogItemAsync(client, $"USE-{Guid.NewGuid():N}"[..12], "Item vendido");
        await CreateProposalAsync(client, opportunityId, serviceCatalogItemId: id);

        var resp = await client.DeleteAsync($"/api/v1/service-catalog/{id}?reason=Nao quero mais");
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);

        var error = await ReadJson(resp);
        var message = error.GetProperty("message").GetString() ?? string.Empty;

        Assert.Contains("itens de proposta", message);
        Assert.Contains("Inative", message);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/service-catalog/{id}")).StatusCode);
    }

    [Fact]
    public async Task Proposta_apagada_ainda_protege_o_item_que_ela_cita()
    {

        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Catalogo Soft Delete");
        var stageId = await CreateOpportunityStageAsync(client, $"CatSD {Guid.NewGuid():N}"[..18], 62);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio apagado");

        var id = await CreateServiceCatalogItemAsync(client, $"SFT-{Guid.NewGuid():N}"[..12], "Item de proposta apagada");
        var proposalId = await CreateProposalAsync(client, opportunityId, serviceCatalogItemId: id);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var proposal = await db.Proposals.SingleAsync(x => x.Id == proposalId);
            proposal.SoftDelete("Teste: proposta fora das listas");
            await db.SaveChangesAsync();
        }

        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.DeleteAsync($"/api/v1/service-catalog/{id}?reason=Limpeza")).StatusCode);
    }

    [Fact]
    public async Task Inativar_nao_altera_a_proposta_que_ja_citava_o_item()
    {
        var (client, _, opportunityId) = await CatalogContextAsync();
        var id = await CreateServiceCatalogItemAsync(client, $"INA-{Guid.NewGuid():N}"[..12], "Item que sai de linha");
        var proposalId = await CreateProposalAsync(client, opportunityId, serviceCatalogItemId: id);

        var before = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsync($"/api/v1/service-catalog/{id}/deactivate", null)).StatusCode);

        var after = await ReadJson(await client.GetAsync($"/api/v1/proposals/{proposalId}"));

        Assert.Equal(
            before.GetProperty("total").GetDecimal(),
            after.GetProperty("total").GetDecimal());
        Assert.Equal(
            before.GetProperty("items")[0].GetProperty("title").GetString(),
            after.GetProperty("items")[0].GetProperty("title").GetString());

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/service-catalog/{id}")).StatusCode);
    }

    [Fact]
    public async Task Item_inativo_nao_e_oferecido_para_composicao_nova()
    {
        var client = await AdminClientAsync();
        var code = $"OFF-{Guid.NewGuid():N}"[..12];
        var id = await CreateServiceCatalogItemAsync(client, code, "Item fora de linha");

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsync($"/api/v1/service-catalog/{id}/deactivate", null)).StatusCode);

        var ativos = await ReadJson(await client.GetAsync("/api/v1/service-catalog?isActive=true&pageSize=100"));
        var ids = ativos.GetProperty("items").EnumerateArray()
            .Select(x => x.GetProperty("id").GetString())
            .ToList();

        Assert.DoesNotContain(id.ToString(), ids);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/service-catalog/{id}")).StatusCode);
    }

    [Fact]
    public async Task Remocao_gera_auditoria_com_o_motivo()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var id = await CreateServiceCatalogItemAsync(client, $"AUD-{Guid.NewGuid():N}"[..12], "Item auditado");

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.DeleteAsync($"/api/v1/service-catalog/{id}?reason=Duplicado do DEV-001")).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var log = await db.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.Action == AuditActions.ServiceCatalogDelete && x.EntityId == id.ToString());

        Assert.Contains("Duplicado do DEV-001", log.MetadataJson ?? string.Empty);

        Assert.Contains("Item auditado", log.OldValuesJson ?? string.Empty);
    }

    [Fact]
    public async Task Quem_escreve_no_catalogo_nao_apaga_do_catalogo()
    {

        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var id = await CreateServiceCatalogItemAsync(adminClient, $"RBA-{Guid.NewGuid():N}"[..12], "Item protegido");

        var comercial = await ClientForRoleAsync(factory, AuthRoles.Comercial, "catalog-delete@example.com");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await comercial.DeleteAsync($"/api/v1/service-catalog/{id}?reason=Tentativa")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync($"/api/v1/service-catalog/{id}")).StatusCode);
    }
}
