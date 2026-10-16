using BeTre.Leads.Application.Modules.Analytics.Dtos;
using BeTre.Leads.Infrastructure.Modules.Analytics;
using BeTre.Leads.Infrastructure.Persistence;
using BeTre.Leads.Tests.Migrations;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Tests.Analytics;

public sealed class CommercialAnalyticsSqlTests
{
    private static async Task<PostgresMigrationHarness?> ArrangeAsync(string purpose)
    {
        var harness = PostgresMigrationHarness.TryCreate(purpose);
        if (harness is null)
        {
            PostgresMigrationHarness.AssertSkipIsAllowed();
            return null;
        }

        await harness.MigrateToAsync();
        return harness;
    }

    private static LeadsDbContext ContextFor(PostgresMigrationHarness harness) =>
        new(new DbContextOptionsBuilder<LeadsDbContext>()
            .UseNpgsql(harness.ConnectionString, sql => sql.CommandTimeout(180))
            .Options);

    [Fact]
    public async Task O_pipeline_traduz_para_SQL_com_e_sem_filtros()
    {
        await using var harness = await ArrangeAsync("analyticspipeline");
        if (harness is null) return;

        await using var db = ContextFor(harness);
        var service = new CommercialAnalyticsService(db);

        var pedidos = new[]
        {
            new AnalyticsQueryRequest(),
            new AnalyticsQueryRequest(From: new DateTime(2026, 1, 1), To: new DateTime(2026, 12, 31)),
            new AnalyticsQueryRequest(OwnerId: Guid.NewGuid()),
            new AnalyticsQueryRequest(SourceId: Guid.NewGuid(), CategoryId: Guid.NewGuid()),
            new AnalyticsQueryRequest(
                From: new DateTime(2026, 6, 1),
                OwnerId: Guid.NewGuid(),
                TimeZoneId: "Europe/Lisbon"),
        };

        foreach (var pedido in pedidos)
        {
            var result = await service.GetPipelineAsync(pedido, default);
            Assert.NotNull(result);
        }
    }

    [Fact]
    public async Task A_conversao_traduz_para_SQL_com_e_sem_filtros()
    {
        await using var harness = await ArrangeAsync("analyticsconversion");
        if (harness is null) return;

        await using var db = ContextFor(harness);
        var service = new CommercialAnalyticsService(db);

        var pedidos = new[]
        {
            new AnalyticsQueryRequest(),
            new AnalyticsQueryRequest(From: new DateTime(2026, 1, 1), To: new DateTime(2026, 12, 31)),
            new AnalyticsQueryRequest(OwnerId: Guid.NewGuid(), CategoryId: Guid.NewGuid()),
        };

        foreach (var pedido in pedidos)
        {
            var result = await service.GetConversionAsync(pedido, default);

            Assert.Null(result.WinRate.Value);
            Assert.Null(result.LeadConversion.Value);
            Assert.Null(result.SalesCycle.AverageDays);
        }
    }
}
