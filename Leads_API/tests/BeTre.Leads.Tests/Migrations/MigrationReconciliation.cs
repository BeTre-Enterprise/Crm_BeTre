namespace BeTre.Leads.Tests.Migrations;

/// <summary>
/// Asserts de reconciliacao reutilizaveis por qualquer teste de migration estrutural
/// (Issue #18, criterios da secao 17 de docs/data/compatibility-map.md).
///
/// Uma migration so esta pronta quando prova, com numero, que preservou o historico:
/// "rodou sem erro" nao e reconciliacao.
/// </summary>
public static class MigrationReconciliation
{
    public static async Task AssertRowCountAsync(
        PostgresMigrationHarness harness,
        string table,
        int expected,
        string because)
    {
        var actual = await harness.ScalarAsync<int>($"SELECT COUNT(*) FROM {table}");
        Assert.True(
            expected == actual,
            $"Contagem divergente em {table}: esperado {expected}, encontrado {actual}. {because}");
    }

    public static async Task AssertSumAsync(
        PostgresMigrationHarness harness,
        string table,
        string column,
        decimal expected,
        string because)
    {
        var actual = await harness.ScalarAsync<decimal>($"SELECT COALESCE(SUM({column}), 0) FROM {table}");
        Assert.True(
            expected == actual,
            $"Soma divergente em {table}.{column}: esperado {expected}, encontrado {actual}. {because}");
    }

    public static async Task AssertNoNullsAsync(
        PostgresMigrationHarness harness,
        string table,
        string column)
    {
        var nulls = await harness.ScalarAsync<int>($"SELECT COUNT(*) FROM {table} WHERE {column} IS NULL");
        Assert.True(
            nulls == 0,
            $"{table}.{column} tem {nulls} nulo(s); a coluna nao pode virar obrigatoria antes do backfill completo (ADR-0008).");
    }

    /// <summary>
    /// Falha quando existe linha em <paramref name="childTable"/> cuja FK nao resolve na tabela pai.
    /// </summary>
    public static async Task AssertNoOrphansAsync(
        PostgresMigrationHarness harness,
        string childTable,
        string foreignKeyColumn,
        string parentTable,
        string parentKeyColumn = "Id")
    {
        var orphans = await harness.ScalarAsync<int>(
            $"""
            SELECT COUNT(*)
            FROM {childTable} AS child
            WHERE child.{foreignKeyColumn} IS NOT NULL
              AND NOT EXISTS (
                  SELECT 1 FROM {parentTable} AS parent
                  WHERE parent.{parentKeyColumn} = child.{foreignKeyColumn});
            """);

        Assert.True(
            orphans == 0,
            $"{childTable}.{foreignKeyColumn} tem {orphans} referencia(s) orfa(s) para {parentTable}.");
    }

    /// <summary>
    /// Falha quando alguma linha viola a igualdade esperada entre colunas apos um backfill.
    /// </summary>
    public static async Task AssertBackfillAsync(
        PostgresMigrationHarness harness,
        string table,
        string violationPredicate,
        string because)
    {
        var violations = await harness.ScalarAsync<int>(
            $"SELECT COUNT(*) FROM {table} WHERE {violationPredicate}");

        Assert.True(
            violations == 0,
            $"{violations} linha(s) de {table} violam o backfill esperado ({violationPredicate}). {because}");
    }
}
