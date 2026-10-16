using BeTre.Leads.Application.Common.Concurrency;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Infrastructure.Persistence;
using BeTre.Leads.Tests.Migrations;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Tests.Concurrency;

public sealed class OptimisticConcurrencyTests
{
    private static DbContextOptions<LeadsDbContext> OptionsFor(PostgresMigrationHarness harness) =>
        new DbContextOptionsBuilder<LeadsDbContext>()
            .UseNpgsql(harness.ConnectionString)
            .Options;

    private static async Task<Guid> SeedCompanyAsync(PostgresMigrationHarness harness, string name)
    {
        var id = Guid.NewGuid();
        await harness.ExecuteAsync(
            $"INSERT INTO crm.\"Companies\" (\"Id\", \"Name\", \"CreatedAt\", \"IsArchived\", \"IsDeleted\", \"RowVersion\") " +
            $"VALUES ('{id}', '{name}', (now() AT TIME ZONE 'utc'), false, false, '\\x00');");
        return id;
    }

    [Fact]
    public async Task RowVersion_real_muda_a_cada_escrita_e_detecta_edicao_concorrente()
    {
        await using var harness = PostgresMigrationHarness.TryCreate("concurrency");
        if (harness is null)
        {
            PostgresMigrationHarness.AssertSkipIsAllowed();
            return;
        }

        await harness.MigrateToAsync();
        var companyId = await SeedCompanyAsync(harness, "Concorrencia Ltda");

        byte[] originalRowVersion;
        await using (var ctx = new LeadsDbContext(OptionsFor(harness)))
        {
            var company = await ctx.Companies.SingleAsync(x => x.Id == companyId);
            originalRowVersion = company.RowVersion;
            Assert.NotEmpty(originalRowVersion);

            ConcurrencyGuard.EnsureMatches(originalRowVersion, company.RowVersion);
        }

        await using (var ctx = new LeadsDbContext(OptionsFor(harness)))
        {
            var company = await ctx.Companies.SingleAsync(x => x.Id == companyId);
            company.Update(
                name: "Concorrencia Ltda (editada por outro usuario)",
                tradeName: null, cnpj: null, website: null, industry: null,
                sizeRange: null, notes: null, ownerUserId: null);
            await ctx.SaveChangesAsync();
        }

        byte[] currentRowVersion;
        await using (var ctx = new LeadsDbContext(OptionsFor(harness)))
        {
            currentRowVersion = (await ctx.Companies.SingleAsync(x => x.Id == companyId)).RowVersion;
        }

        Assert.NotEqual(originalRowVersion, currentRowVersion);

        var conflict = Assert.Throws<ConflictException>(
            () => ConcurrencyGuard.EnsureMatches(originalRowVersion, currentRowVersion));
        Assert.Equal("concurrency_conflict", conflict.Code);
    }

    [Fact]
    public async Task Escrita_com_rowversion_obsoleta_falha_no_banco_e_vira_conflito()
    {
        await using var harness = PostgresMigrationHarness.TryCreate("concurrencyuow");
        if (harness is null)
        {
            PostgresMigrationHarness.AssertSkipIsAllowed();
            return;
        }

        await harness.MigrateToAsync();
        var companyId = await SeedCompanyAsync(harness, "Corrida de Escrita Ltda");

        await using var first = new LeadsDbContext(OptionsFor(harness));
        await using var second = new LeadsDbContext(OptionsFor(harness));

        var firstCompany = await first.Companies.SingleAsync(x => x.Id == companyId);
        var secondCompany = await second.Companies.SingleAsync(x => x.Id == companyId);

        firstCompany.Update("Renomeada pelo primeiro", null, null, null, null, null, null, null);
        secondCompany.Update("Renomeada pelo segundo", null, null, null, null, null, null, null);

        var firstUnitOfWork = new UnitOfWork(first);
        var secondUnitOfWork = new UnitOfWork(second);

        await firstUnitOfWork.CommitAsync(CancellationToken.None);

        var conflict = await Assert.ThrowsAsync<ConflictException>(
            () => secondUnitOfWork.CommitAsync(CancellationToken.None));
        Assert.Equal("concurrency_conflict", conflict.Code);

        await using var verification = new LeadsDbContext(OptionsFor(harness));
        var persisted = await verification.Companies.SingleAsync(x => x.Id == companyId);
        Assert.Equal("Renomeada pelo primeiro", persisted.Name);
    }
}
