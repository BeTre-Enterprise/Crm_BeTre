using System.Net;
using System.Net.Http.Json;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public partial class IntegrationTests
{
    private async Task<(HttpClient Client, Guid OpportunityId, Guid RoleId)> EstimateContextAsync(
        string name,
        decimal hourlyRate = 100m)
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"{name} Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"{name} {Guid.NewGuid():N}"[..18], 80);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, $"Negocio {name}");
        var roleId = await CreateLaborRoleAsync(client, $"{name} {Guid.NewGuid():N}"[..20], "Pleno");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: hourlyRate);
        return (client, opportunityId, roleId);
    }

    [Fact]
    public async Task Markup_vinte_significa_vinte_por_cento()
    {

        var (client, opportunityId, roleId) = await EstimateContextAsync("Markup");

        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/estimates", new
        {
            notes = "Vinte por cento de margem",
            lines = new[] { new { laborRoleId = roleId, description = "Entrega", hours = 10m } },
            markupPercent = 20m
        });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var json = await ReadJson(resp);

        Assert.Equal(1000m, json.GetProperty("totalCost").GetDecimal());
        Assert.Equal(20m, json.GetProperty("markupPercent").GetDecimal());
        Assert.Equal(1200m, json.GetProperty("grossPrice").GetDecimal());
        Assert.Equal(1200m, json.GetProperty("finalPrice").GetDecimal());
    }

    [Fact]
    public async Task Os_totais_sao_do_servidor_e_seguem_a_cadeia_inteira()
    {
        var (client, opportunityId, roleId) = await EstimateContextAsync("Cadeia");

        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/estimates", new
        {
            notes = "Cadeia completa",
            lines = new[]
            {
                new { laborRoleId = roleId, description = "Descoberta", hours = 6m },
                new { laborRoleId = roleId, description = "Entrega", hours = 4m }
            },
            markupPercent = 20m,
            discountAmount = 200m,
            adjustmentAmount = 50m
        });

        var json = await ReadJson(resp);

        Assert.Equal(10m, json.GetProperty("totalHours").GetDecimal());
        Assert.Equal(1000m, json.GetProperty("totalCost").GetDecimal());
        Assert.Equal(1200m, json.GetProperty("grossPrice").GetDecimal());
        Assert.Equal(200m, json.GetProperty("discountAmount").GetDecimal());
        Assert.Equal(50m, json.GetProperty("adjustmentAmount").GetDecimal());
        Assert.Equal(1050m, json.GetProperty("finalPrice").GetDecimal());

        Assert.Equal(
            json.GetProperty("finalPrice").GetDecimal(),
            json.GetProperty("totalPrice").GetDecimal());
    }

    [Fact]
    public async Task As_linhas_fecham_com_o_total()
    {

        var (client, opportunityId, roleId) = await EstimateContextAsync("Fecha", hourlyRate: 33.33m);

        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/estimates", new
        {
            notes = "Centavos",
            lines = new[]
            {
                new { laborRoleId = roleId, description = "A", hours = 1.35m },
                new { laborRoleId = roleId, description = "B", hours = 2.45m },
                new { laborRoleId = roleId, description = "C", hours = 0.15m }
            }
        });

        var json = await ReadJson(resp);
        var somaDasLinhas = json.GetProperty("lines").EnumerateArray()
            .Sum(line => line.GetProperty("lineTotal").GetDecimal());

        Assert.Equal(somaDasLinhas, json.GetProperty("totalCost").GetDecimal());
    }

    [Fact]
    public async Task Desconto_maior_que_o_preco_e_recusado_mesmo_com_ajuste_compensando()
    {
        var (client, opportunityId, roleId) = await EstimateContextAsync("Desconto");

        var resp = await client.PostAsJsonAsync($"/api/v1/opportunities/{opportunityId}/estimates", new
        {
            notes = "Desconto impossivel",
            lines = new[] { new { laborRoleId = roleId, description = "Entrega", hours = 10m } },
            discountAmount = 1500m,
            adjustmentAmount = 600m
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("maior que o preco bruto", (await ReadJson(resp)).GetProperty("message").GetString());
    }

    [Fact]
    public async Task Estimativa_aprovada_nao_aceita_edicao_nem_remocao()
    {
        var (client, opportunityId, roleId) = await EstimateContextAsync("Aprovada");
        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId);

        var aprovada = await client.PostAsJsonAsync($"/api/v1/estimates/{estimateId}/approve", new { });
        Assert.Equal(HttpStatusCode.OK, aprovada.StatusCode);

        var antes = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));

        var edicao = await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}", new
        {
            notes = "Tentativa",
            lines = new[] { new { laborRoleId = roleId, description = "Outra coisa", hours = 99m } },
            rowVersion = antes.GetProperty("rowVersion").GetString()
        });
        Assert.Equal(HttpStatusCode.BadRequest, edicao.StatusCode);

        var remocao = await client.DeleteAsync($"/api/v1/estimates/{estimateId}");
        Assert.Equal(HttpStatusCode.BadRequest, remocao.StatusCode);
        Assert.Contains("aprovada", (await ReadJson(remocao)).GetProperty("message").GetString());

        var depois = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));
        Assert.Equal(
            antes.GetProperty("finalPrice").GetDecimal(),
            depois.GetProperty("finalPrice").GetDecimal());
    }

    [Fact]
    public async Task Rascunho_continua_removivel()
    {
        var (client, opportunityId, roleId) = await EstimateContextAsync("Rascunho");
        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/estimates/{estimateId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/estimates/{estimateId}")).StatusCode);
    }

    [Fact]
    public async Task Aprovacao_com_versao_obsoleta_da_conflito()
    {

        var (client, opportunityId, roleId) = await EstimateContextAsync("Conflito");
        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId);

        var conflito = await client.PostAsJsonAsync($"/api/v1/estimates/{estimateId}/approve", new
        {
            rowVersion = Convert.ToBase64String(new byte[] { 9, 9, 9, 9, 9, 9, 9, 9 })
        });

        Assert.Equal(HttpStatusCode.Conflict, conflito.StatusCode);

        Assert.Equal(
            "Draft",
            (await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}")))
                .GetProperty("status").GetString());
    }

    [Fact]
    public async Task Aprovacao_sem_versao_continua_passando()
    {

        var (client, opportunityId, roleId) = await EstimateContextAsync("VersaoAusente");
        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId);

        var resp = await client.PostAsJsonAsync($"/api/v1/estimates/{estimateId}/approve", new { });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("Approved", (await ReadJson(resp)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Criar_aprovar_e_clonar_entram_na_timeline_e_editar_nao()
    {

        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Timeline Estimativa");
        var stageId = await CreateOpportunityStageAsync(client, $"TlEst {Guid.NewGuid():N}"[..18], 81);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio com estimativa");
        var roleId = await CreateLaborRoleAsync(client, $"Tl {Guid.NewGuid():N}"[..20], "Pleno");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 100m);

        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId);
        var carregado = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));

        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}", new
        {
            notes = "Ajuste de rascunho",
            lines = new[] { new { laborRoleId = roleId, description = "Entrega", hours = 12m } },
            rowVersion = carregado.GetProperty("rowVersion").GetString()
        })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/estimates/{estimateId}/approve", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/estimates/{estimateId}/clone", null)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var tipos = await db.TimelineEvents.AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId)
            .Select(x => x.Type)
            .ToListAsync();

        Assert.Contains(TimelineEventTypes.EstimateCreated, tipos);
        Assert.Contains(TimelineEventTypes.EstimateApproved, tipos);
        Assert.Contains(TimelineEventTypes.EstimateCloned, tipos);

        Assert.DoesNotContain(TimelineEventTypes.EstimateUpdated, tipos);
    }

    [Fact]
    public async Task Evento_de_estimativa_carrega_a_empresa_do_negocio()
    {

        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Timeline Empresa");
        var stageId = await CreateOpportunityStageAsync(client, $"TlEmp {Guid.NewGuid():N}"[..18], 82);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio da empresa");
        var roleId = await CreateLaborRoleAsync(client, $"TlE {Guid.NewGuid():N}"[..20], "Pleno");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 100m);

        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/estimates/{estimateId}/approve", new { })).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();

        Assert.True(await db.TimelineEvents.AsNoTracking().AnyAsync(x =>
            x.Type == TimelineEventTypes.EstimateApproved &&
            x.SubjectId == estimateId &&
            x.CompanyId == companyId));
    }

    [Fact]
    public async Task Rascunho_editado_hoje_usa_o_preco_de_hoje()
    {

        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Recompoe Cia");
        var stageId = await CreateOpportunityStageAsync(client, $"Rec {Guid.NewGuid():N}"[..18], 83);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio recomposto");
        var roleId = await CreateLaborRoleAsync(client, $"Rec {Guid.NewGuid():N}"[..20], "Pleno");

        await CreateRateCardRateAsync(
            client, roleId, hourlyRate: 100m,
            validFrom: DateTime.UtcNow.AddDays(-60),
            validTo: DateTime.UtcNow.AddDays(-31));
        await CreateRateCardRateAsync(
            client, roleId, hourlyRate: 150m,
            validFrom: DateTime.UtcNow.AddDays(-30));

        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId, hours: 10m);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
            var estimate = await db.Estimates.SingleAsync(x => x.Id == estimateId);
            db.Entry(estimate).Property(x => x.CreatedAt).CurrentValue = DateTime.UtcNow.AddDays(-45);
            await db.SaveChangesAsync();
        }

        var carregado = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));

        var atualizado = await client.PutAsJsonAsync($"/api/v1/estimates/{estimateId}", new
        {
            notes = "Recomposto hoje",
            lines = new[] { new { laborRoleId = roleId, description = "Entrega", hours = 10m } },
            rowVersion = carregado.GetProperty("rowVersion").GetString()
        });

        Assert.Equal(HttpStatusCode.OK, atualizado.StatusCode);
        var json = await ReadJson(atualizado);

        Assert.Equal(150m, json.GetProperty("lines")[0].GetProperty("hourlyRateSnapshot").GetDecimal());
        Assert.Equal(1500m, json.GetProperty("totalCost").GetDecimal());
    }
}
