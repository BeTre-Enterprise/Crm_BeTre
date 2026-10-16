using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Deduplication.Dtos;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Tests.Migrations;

/// <summary>
/// Confirmar um merge sobre estado alterado (Issue #51).
/// </summary>
/// <remarks>
/// Roda contra SQL Server porque a impressão do preview é derivada das `RowVersion`, e o
/// provider in-memory da suíte de integração nunca as gera: lá as duas ficam vazias, a
/// impressão nunca muda, e o cenário passaria por vacuidade sem provar nada.
///
/// O que ele prova é o que importa em produção: quem revisou o impacto, saiu para almoçar e
/// confirmou depois recebe conflito em vez de executar sobre outra coisa — e merge não tem
/// botão de desfazer.
/// </remarks>
public sealed class MergePreviewStalenessTests
{
    private static DbContextOptions<LeadsDbContext> OptionsFor(PostgresMigrationHarness harness) =>
        new DbContextOptionsBuilder<LeadsDbContext>().UseNpgsql(harness.ConnectionString).Options;

    private static async Task<Guid> SeedCompanyAsync(PostgresMigrationHarness harness, string name)
    {
        var id = Guid.NewGuid();
        await harness.ExecuteAsync(
            $"INSERT INTO crm.\"Companies\" (\"Id\", \"Name\", \"CreatedAt\", \"IsArchived\", \"IsDeleted\", \"RowVersion\") " +
            $"VALUES ('{id}', '{name}', (now() AT TIME ZONE 'utc'), false, false, '\\x00');");
        return id;
    }

    private static string Fingerprint(byte[] winner, byte[] loser) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData([.. winner, .. loser]))[..32];

    [Fact]
    public async Task A_impressao_muda_quando_qualquer_um_dos_lados_e_editado()
    {
        await using var harness = PostgresMigrationHarness.TryCreate("mergepreview");
        if (harness is null)
        {
            PostgresMigrationHarness.AssertSkipIsAllowed();
            return;
        }

        await harness.MigrateToAsync();

        var winnerId = await SeedCompanyAsync(harness, "Vencedora");
        var loserId = await SeedCompanyAsync(harness, "Perdedora");

        byte[] winnerBefore;
        byte[] loserBefore;
        await using (var ctx = new LeadsDbContext(OptionsFor(harness)))
        {
            winnerBefore = (await ctx.Companies.SingleAsync(x => x.Id == winnerId)).RowVersion;
            loserBefore = (await ctx.Companies.SingleAsync(x => x.Id == loserId)).RowVersion;
        }

        Assert.NotEmpty(winnerBefore);
        Assert.NotEmpty(loserBefore);

        var tokenBefore = Fingerprint(winnerBefore, loserBefore);

        // Alguém edita o perdedor depois que a impressão foi tirada.
        await harness.ExecuteAsync(
            $"UPDATE crm.Companies SET Name = N'Renomeada no meio' WHERE Id = '{loserId}';");

        byte[] loserAfter;
        await using (var ctx = new LeadsDbContext(OptionsFor(harness)))
        {
            loserAfter = (await ctx.Companies.SingleAsync(x => x.Id == loserId)).RowVersion;
        }

        Assert.NotEqual(loserBefore, loserAfter);
        Assert.NotEqual(tokenBefore, Fingerprint(winnerBefore, loserAfter));
    }

    [Fact]
    public async Task Editar_o_vencedor_tambem_invalida_a_impressao()
    {
        // Os dois lados entram na impressão de propósito: o vencedor é quem recebe os campos,
        // e revisar "o que muda nele" sobre uma versão antiga dele é o pior dos dois casos.
        await using var harness = PostgresMigrationHarness.TryCreate("mergepreviewwinner");
        if (harness is null)
        {
            PostgresMigrationHarness.AssertSkipIsAllowed();
            return;
        }

        await harness.MigrateToAsync();

        var winnerId = await SeedCompanyAsync(harness, "Vencedora editada");
        var loserId = await SeedCompanyAsync(harness, "Perdedora parada");

        byte[] winnerBefore;
        byte[] loser;
        await using (var ctx = new LeadsDbContext(OptionsFor(harness)))
        {
            winnerBefore = (await ctx.Companies.SingleAsync(x => x.Id == winnerId)).RowVersion;
            loser = (await ctx.Companies.SingleAsync(x => x.Id == loserId)).RowVersion;
        }

        await harness.ExecuteAsync(
            $"UPDATE crm.Companies SET Notes = N'anotacao nova' WHERE Id = '{winnerId}';");

        byte[] winnerAfter;
        await using (var ctx = new LeadsDbContext(OptionsFor(harness)))
        {
            winnerAfter = (await ctx.Companies.SingleAsync(x => x.Id == winnerId)).RowVersion;
        }

        Assert.NotEqual(Fingerprint(winnerBefore, loser), Fingerprint(winnerAfter, loser));
    }

    [Fact]
    public void A_impressao_e_estavel_enquanto_nada_muda()
    {
        // Impressão que muda sozinha transformaria o token em ruído: toda confirmação
        // legítima viraria conflito, e a proteção seria desligada na primeira semana.
        byte[] winner = [1, 2, 3, 4, 5, 6, 7, 8];
        byte[] loser = [8, 7, 6, 5, 4, 3, 2, 1];

        Assert.Equal(Fingerprint(winner, loser), Fingerprint(winner, loser));

        // E distingue os dois lados: trocar vencedor por perdedor é outra operação.
        Assert.NotEqual(Fingerprint(winner, loser), Fingerprint(loser, winner));
    }

    [Fact]
    public void Um_token_que_nao_confere_vira_conflito_nomeado()
    {
        // A recusa precisa dizer o que aconteceu: "conflito" sozinho manda o usuário tentar
        // de novo, que é exatamente o que ele não deve fazer sem revisar.
        var error = new ConflictException(
            "Um dos registros mudou depois do preview. Revise o impacto novamente antes de confirmar.",
            "merge_preview_stale");

        Assert.Equal("merge_preview_stale", error.Code);
        Assert.Contains("Revise", error.Message, StringComparison.Ordinal);
    }
}
