using System.Net;
using System.Net.Http.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public partial class IntegrationTests
{
    [Fact]
    public async Task Papel_inativo_pode_ser_reativado()
    {
        var client = await AdminClientAsync();
        var id = await CreateLaborRoleAsync(client, $"Reativa {Guid.NewGuid():N}"[..20], "Pleno");

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsync($"/api/v1/labor-roles/{id}/deactivate", null)).StatusCode);
        Assert.False((await ReadJson(await client.GetAsync($"/api/v1/labor-roles/{id}")))
            .GetProperty("isActive").GetBoolean());

        var reativado = await client.PostAsync($"/api/v1/labor-roles/{id}/activate", null);
        Assert.Equal(HttpStatusCode.OK, reativado.StatusCode);
        Assert.True((await ReadJson(reativado)).GetProperty("isActive").GetBoolean());

        var ativos = await ReadJson(await client.GetAsync("/api/v1/labor-roles?isActive=true&pageSize=200"));
        Assert.Contains(
            id.ToString(),
            ativos.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetString()));
    }

    [Fact]
    public async Task Papel_nunca_usado_pode_ser_removido_com_motivo()
    {
        var client = await AdminClientAsync();
        var id = await CreateLaborRoleAsync(client, $"Engano {Guid.NewGuid():N}"[..20], "Junior");

        var resp = await client.DeleteAsync($"/api/v1/labor-roles/{id}?reason=Cadastrado por engano");
        Assert.Equal(HttpStatusCode.NoContent, resp.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/labor-roles/{id}")).StatusCode);
    }

    [Fact]
    public async Task Remocao_de_papel_sem_motivo_e_recusada()
    {
        var client = await AdminClientAsync();
        var id = await CreateLaborRoleAsync(client, $"SemMotivo {Guid.NewGuid():N}"[..20], "Pleno");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.DeleteAsync($"/api/v1/labor-roles/{id}")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/labor-roles/{id}")).StatusCode);
    }

    [Fact]
    public async Task Papel_usado_em_estimativa_nao_e_removido_e_o_conflito_diz_onde_ele_esta()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Papel Em Uso");
        var stageId = await CreateOpportunityStageAsync(client, $"Papel {Guid.NewGuid():N}"[..18], 71);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio com estimativa");

        var id = await CreateLaborRoleAsync(client, $"EmUso {Guid.NewGuid():N}"[..20], "Senior");
        await CreateRateCardRateAsync(client, id, hourlyRate: 210m);
        await CreateEstimateAsync(client, opportunityId, id);

        var resp = await client.DeleteAsync($"/api/v1/labor-roles/{id}?reason=Nao quero mais");
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);

        var message = (await ReadJson(resp)).GetProperty("message").GetString() ?? string.Empty;

        Assert.Contains("linhas de estimativa", message);
        Assert.Contains("faixas de preco/hora", message);
        Assert.Contains("Inative-o", message);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/labor-roles/{id}")).StatusCode);
    }

    [Fact]
    public async Task Papel_citado_por_faixa_de_preco_tambem_esta_protegido()
    {

        var client = await AdminClientAsync();
        var id = await CreateLaborRoleAsync(client, $"SoPreco {Guid.NewGuid():N}"[..20], "Pleno");
        await CreateRateCardRateAsync(client, id, hourlyRate: 155m);

        var resp = await client.DeleteAsync($"/api/v1/labor-roles/{id}?reason=Limpeza de cadastro");
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        Assert.Contains(
            "faixas de preco/hora",
            (await ReadJson(resp)).GetProperty("message").GetString() ?? string.Empty);
    }

    [Fact]
    public async Task Estimativa_apagada_ainda_protege_o_papel_que_ela_cita()
    {

        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Papel Soft Delete");
        var stageId = await CreateOpportunityStageAsync(client, $"PapSD {Guid.NewGuid():N}"[..18], 72);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio apagado");

        var id = await CreateLaborRoleAsync(client, $"Apagado {Guid.NewGuid():N}"[..20], "Senior");
        await CreateRateCardRateAsync(client, id, hourlyRate: 175m);
        var estimateId = await CreateEstimateAsync(client, opportunityId, id);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var estimate = await db.Estimates.SingleAsync(x => x.Id == estimateId);
            estimate.SoftDelete();
            await db.SaveChangesAsync();
        }

        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.DeleteAsync($"/api/v1/labor-roles/{id}?reason=Limpeza")).StatusCode);
    }

    [Fact]
    public async Task Estimativa_historica_continua_legivel_depois_de_renomear_e_inativar_o_papel()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Papel Historico");
        var stageId = await CreateOpportunityStageAsync(client, $"PapH {Guid.NewGuid():N}"[..18], 73);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio historico");

        var id = await CreateLaborRoleAsync(client, $"Historico {Guid.NewGuid():N}"[..20], "Senior");
        await CreateRateCardRateAsync(client, id, hourlyRate: 240m);
        var estimateId = await CreateEstimateAsync(client, opportunityId, id, hours: 8m);

        var antes = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/v1/labor-roles/{id}", new { name = "Papel Renomeado", level = "Especialista" })).StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsync($"/api/v1/labor-roles/{id}/deactivate", null)).StatusCode);

        var depois = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));

        Assert.Equal(
            antes.GetProperty("lines")[0].GetProperty("description").GetString(),
            depois.GetProperty("lines")[0].GetProperty("description").GetString());
        Assert.Equal(
            antes.GetProperty("lines")[0].GetProperty("hourlyRateSnapshot").GetDecimal(),
            depois.GetProperty("lines")[0].GetProperty("hourlyRateSnapshot").GetDecimal());
        Assert.Equal(
            antes.GetProperty("totalPrice").GetDecimal(),
            depois.GetProperty("totalPrice").GetDecimal());

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/labor-roles/{id}")).StatusCode);
    }

    [Fact]
    public async Task Papel_inativo_nao_entra_em_estimativa_nova_nem_em_preco_novo()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Papel Fora De Linha");
        var stageId = await CreateOpportunityStageAsync(client, $"PapF {Guid.NewGuid():N}"[..18], 74);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio novo");

        var id = await CreateLaborRoleAsync(client, $"ForaLinha {Guid.NewGuid():N}"[..20], "Pleno");
        await CreateRateCardRateAsync(client, id, hourlyRate: 160m);
        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsync($"/api/v1/labor-roles/{id}/deactivate", null)).StatusCode);

        var estimativa = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/estimates", new
        {
            notes = "Composicao nova",
            lines = new[] { new { laborRoleId = id, description = "Entrega", hours = 4m } }
        });

        Assert.Equal(HttpStatusCode.BadRequest, estimativa.StatusCode);
        Assert.Contains(
            "indisponivel",
            (await ReadJson(estimativa)).GetProperty("message").GetString() ?? string.Empty);

        var preco = await client.PostAsJsonAsync("/api/v1/rate-card", new
        {
            laborRoleId = id,
            hourlyRate = 400m,
            currency = "BRL",
            validFrom = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            notes = "Reajuste de papel inativo"
        });

        Assert.Equal(HttpStatusCode.BadRequest, preco.StatusCode);
    }

    [Fact]
    public async Task Remocao_de_papel_gera_auditoria_com_o_motivo()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var id = await CreateLaborRoleAsync(client, "Papel Auditado", "Pleno");

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.DeleteAsync($"/api/v1/labor-roles/{id}?reason=Duplicado do Dev Pleno")).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var log = await db.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.Action == AuditActions.LaborRoleDelete && x.EntityId == id.ToString());

        Assert.Contains("Duplicado do Dev Pleno", log.MetadataJson ?? string.Empty);

        Assert.Contains("Papel Auditado", log.OldValuesJson ?? string.Empty);
    }

    [Fact]
    public async Task Quem_escreve_no_catalogo_de_papeis_nao_apaga_papel()
    {

        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var id = await CreateLaborRoleAsync(adminClient, "Papel Protegido", "Pleno");

        var comercial = await ClientForRoleAsync(factory, AuthRoles.Comercial, "labor-role-delete@example.com");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await comercial.DeleteAsync($"/api/v1/labor-roles/{id}?reason=Tentativa")).StatusCode);

        Assert.Equal(
            HttpStatusCode.OK,
            (await comercial.PostAsync($"/api/v1/labor-roles/{id}/deactivate", null)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync($"/api/v1/labor-roles/{id}")).StatusCode);
    }
}
