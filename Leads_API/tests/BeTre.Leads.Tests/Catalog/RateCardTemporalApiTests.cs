using System.Net;
using System.Net.Http.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public partial class IntegrationTests
{
    private static DateTime PastFrom => DateTime.UtcNow.AddMonths(-6);
    private static DateTime FutureFrom => DateTime.UtcNow.AddYears(3);

    private async Task<(HttpClient Client, Guid RoleId)> PricingContextAsync(string name)
    {
        var client = await AdminClientAsync();
        var roleId = await CreateLaborRoleAsync(client, $"{name} {Guid.NewGuid():N}"[..24], "Pleno");
        return (client, roleId);
    }

    [Fact]
    public async Task Faixa_vigente_nao_aceita_reprecificacao_nem_troca_de_papel_ou_moeda()
    {
        var (client, roleId) = await PricingContextAsync("Congelada");
        var outroPapel = await CreateLaborRoleAsync(client, $"Outro {Guid.NewGuid():N}"[..20], "Senior");
        var rateId = await CreateRateCardRateAsync(client, roleId, hourlyRate: 180m, validFrom: PastFrom);

        async Task<string> Refusa(object payload)
        {
            var resp = await client.PutAsJsonAsync($"/api/v1/rate-card/{rateId}", payload);
            Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
            return (await ReadJson(resp)).GetProperty("message").GetString() ?? string.Empty;
        }

        Assert.Contains("o valor/hora", await Refusa(new
        {
            laborRoleId = roleId, hourlyRate = 200m, currency = "BRL", validFrom = PastFrom
        }));

        Assert.Contains("a moeda", await Refusa(new
        {
            laborRoleId = roleId, hourlyRate = 180m, currency = "USD", validFrom = PastFrom
        }));

        Assert.Contains("o papel", await Refusa(new
        {
            laborRoleId = outroPapel, hourlyRate = 180m, currency = "BRL", validFrom = PastFrom
        }));

        Assert.Contains("o inicio da vigencia", await Refusa(new
        {
            laborRoleId = roleId, hourlyRate = 180m, currency = "BRL", validFrom = PastFrom.AddDays(10)
        }));

        var atual = await ReadJson(await client.GetAsync($"/api/v1/rate-card/{rateId}"));
        Assert.Equal(180m, atual.GetProperty("hourlyRate").GetDecimal());
        Assert.Equal("BRL", atual.GetProperty("currency").GetString());
        Assert.Equal(roleId, Guid.Parse(atual.GetProperty("laborRoleId").GetString()!));
    }

    [Fact]
    public async Task Reajuste_agendado_ainda_pode_ser_corrigido_antes_de_valer()
    {

        var (client, roleId) = await PricingContextAsync("Agendada");
        var rateId = await CreateRateCardRateAsync(client, roleId, hourlyRate: 210m, validFrom: FutureFrom);

        var resp = await client.PutAsJsonAsync($"/api/v1/rate-card/{rateId}", new
        {
            laborRoleId = roleId,
            hourlyRate = 240m,
            currency = "USD",
            validFrom = FutureFrom.AddDays(15),
            notes = "Data e moeda corrigidas antes de valer"
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(240m, json.GetProperty("hourlyRate").GetDecimal());
        Assert.Equal("USD", json.GetProperty("currency").GetString());
    }

    [Fact]
    public async Task Encerrar_vigencia_e_o_caminho_para_parar_de_aplicar_um_preco()
    {
        var (client, roleId) = await PricingContextAsync("Encerrada");
        var rateId = await CreateRateCardRateAsync(client, roleId, hourlyRate: 180m, validFrom: PastFrom);

        var fim = DateTime.UtcNow.AddDays(30);
        var resp = await client.PostAsJsonAsync($"/api/v1/rate-card/{rateId}/close", new
        {
            validTo = fim,
            notes = "Substituida pela tabela nova"
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal(fim.Date, json.GetProperty("validTo").GetDateTime().Date);

        Assert.Equal(180m, json.GetProperty("hourlyRate").GetDecimal());
    }

    [Fact]
    public async Task Encerrar_sem_data_para_de_valer_agora()
    {
        var (client, roleId) = await PricingContextAsync("EncerraHoje");
        var rateId = await CreateRateCardRateAsync(client, roleId, hourlyRate: 175m, validFrom: PastFrom);

        var resp = await client.PostAsJsonAsync($"/api/v1/rate-card/{rateId}/close", new { validTo = (DateTime?)null });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var validTo = (await ReadJson(resp)).GetProperty("validTo").GetDateTime();
        Assert.InRange(validTo, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(5));
    }

    [Fact]
    public async Task Encerrar_no_passado_e_recusado()
    {

        var (client, roleId) = await PricingContextAsync("Retroativa");
        var rateId = await CreateRateCardRateAsync(client, roleId, hourlyRate: 165m, validFrom: PastFrom);

        var resp = await client.PostAsJsonAsync($"/api/v1/rate-card/{rateId}/close", new
        {
            validTo = DateTime.UtcNow.AddMonths(-1)
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("no passado", (await ReadJson(resp)).GetProperty("message").GetString());

        Assert.Null(
            (await ReadJson(await client.GetAsync($"/api/v1/rate-card/{rateId}")))
                .GetProperty("validTo").GetString());
    }

    [Fact]
    public async Task Faixa_ja_encerrada_nao_e_encerrada_de_novo()
    {
        var (client, roleId) = await PricingContextAsync("Historica");
        var rateId = await CreateRateCardRateAsync(
            client,
            roleId,
            hourlyRate: 140m,
            validFrom: DateTime.UtcNow.AddYears(-2),
            validTo: DateTime.UtcNow.AddYears(-1));

        var resp = await client.PostAsJsonAsync($"/api/v1/rate-card/{rateId}/close", new
        {
            validTo = DateTime.UtcNow.AddDays(10)
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("ja foi encerrada", (await ReadJson(resp)).GetProperty("message").GetString());
    }

    [Fact]
    public async Task Faixa_encerrada_no_passado_so_aceita_anotacao()
    {
        var (client, roleId) = await PricingContextAsync("Fechada");
        var rateId = await CreateRateCardRateAsync(
            client,
            roleId,
            hourlyRate: 130m,
            validFrom: DateTime.UtcNow.AddYears(-2),
            validTo: DateTime.UtcNow.AddYears(-1));

        var gravada = await ReadJson(await client.GetAsync($"/api/v1/rate-card/{rateId}"));

        var estender = await client.PutAsJsonAsync($"/api/v1/rate-card/{rateId}", new
        {
            laborRoleId = roleId,
            hourlyRate = 130m,
            currency = "BRL",
            validFrom = gravada.GetProperty("validFrom").GetDateTime(),
            validTo = DateTime.UtcNow.AddYears(1)
        });

        Assert.Equal(HttpStatusCode.BadRequest, estender.StatusCode);
        Assert.Contains("o fim da vigencia", (await ReadJson(estender)).GetProperty("message").GetString());
    }

    [Fact]
    public async Task Reajuste_e_faixa_nova_e_o_preco_antigo_continua_respondendo_pelo_passado()
    {

        var (client, roleId) = await PricingContextAsync("Reajuste");
        var inicioAntigo = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var fronteira = new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc);

        await CreateRateCardRateAsync(client, roleId, hourlyRate: 150m, validFrom: inicioAntigo, validTo: fronteira);
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 190m, validFrom: fronteira.AddDays(1));

        async Task<decimal> PrecoEm(DateTime data)
        {
            var resp = await client.GetAsync(
                $"/api/v1/rate-card/current?laborRoleId={roleId}&referenceDate={data:yyyy-MM-ddTHH:mm:ssZ}");
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            return (await ReadJson(resp)).GetProperty("hourlyRate").GetDecimal();
        }

        Assert.Equal(150m, await PrecoEm(inicioAntigo));
        Assert.Equal(150m, await PrecoEm(fronteira));
        Assert.Equal(190m, await PrecoEm(fronteira.AddDays(1)));

        Assert.Equal(150m, await PrecoEm(new DateTime(2026, 3, 15, 0, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public async Task Consulta_sem_data_responde_o_preco_de_agora()
    {

        var (client, roleId) = await PricingContextAsync("SemData");
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 205m, validFrom: PastFrom);

        var resp = await client.GetAsync($"/api/v1/rate-card/current?laborRoleId={roleId}");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal(205m, (await ReadJson(resp)).GetProperty("hourlyRate").GetDecimal());
    }

    [Fact]
    public async Task Estimativa_montada_mantem_o_valor_aplicado_depois_do_reajuste()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(client, "Preco Historico");
        var stageId = await CreateOpportunityStageAsync(client, $"Preco {Guid.NewGuid():N}"[..18], 75);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negocio precificado");

        var roleId = await CreateLaborRoleAsync(client, $"Snapshot {Guid.NewGuid():N}"[..20], "Senior");
        var vigenteId = await CreateRateCardRateAsync(client, roleId, hourlyRate: 200m, validFrom: PastFrom);
        var estimateId = await CreateEstimateAsync(client, opportunityId, roleId, hours: 10m);

        var antes = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));
        Assert.Equal(200m, antes.GetProperty("lines")[0].GetProperty("hourlyRateSnapshot").GetDecimal());

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/rate-card/{vigenteId}/close", new { validTo = DateTime.UtcNow })).StatusCode);
        await CreateRateCardRateAsync(client, roleId, hourlyRate: 260m, validFrom: DateTime.UtcNow.AddDays(1));

        var depois = await ReadJson(await client.GetAsync($"/api/v1/estimates/{estimateId}"));

        Assert.Equal(200m, depois.GetProperty("lines")[0].GetProperty("hourlyRateSnapshot").GetDecimal());
        Assert.Equal(
            antes.GetProperty("totalPrice").GetDecimal(),
            depois.GetProperty("totalPrice").GetDecimal());
    }

    [Fact]
    public async Task Encerramento_gera_auditoria_com_o_antes_e_o_depois()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var roleId = await CreateLaborRoleAsync(client, $"Auditada {Guid.NewGuid():N}"[..20], "Pleno");
        var rateId = await CreateRateCardRateAsync(client, roleId, hourlyRate: 195m, validFrom: PastFrom);

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/rate-card/{rateId}/close", new { validTo = DateTime.UtcNow.AddDays(5) })).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var log = await db.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.Action == AuditActions.RateCardClose && x.EntityId == rateId.ToString());

        Assert.Contains("\"validTo\":null", log.OldValuesJson ?? string.Empty);
        Assert.DoesNotContain("\"validTo\":null", log.NewValuesJson ?? string.Empty);
    }

    [Fact]
    public async Task Encerrar_vigencia_e_catalog_write_e_nao_catalog_delete()
    {

        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var roleId = await CreateLaborRoleAsync(adminClient, $"Rbac {Guid.NewGuid():N}"[..20], "Pleno");
        var rateId = await CreateRateCardRateAsync(adminClient, roleId, hourlyRate: 185m, validFrom: PastFrom);

        var comercial = await ClientForRoleAsync(factory, AuthRoles.Comercial, "rate-card-close@example.com");

        Assert.Equal(
            HttpStatusCode.OK,
            (await comercial.PostAsJsonAsync($"/api/v1/rate-card/{rateId}/close", new { validTo = DateTime.UtcNow.AddDays(3) })).StatusCode);

        var leitura = await ClientForRoleAsync(factory, AuthRoles.Leitura, "rate-card-close-read@example.com");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await leitura.PostAsJsonAsync($"/api/v1/rate-card/{rateId}/close", new { validTo = DateTime.UtcNow.AddDays(4) })).StatusCode);
    }
}
