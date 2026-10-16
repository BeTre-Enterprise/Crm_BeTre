using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;
using BeTre.Leads.Infrastructure.Persistence;

namespace BeTre.Leads.Tests.Migrations;

/// <summary>
/// Guardrails estaticos de migration (Issue #18). Inspecionam as operacoes reais de cada
/// migration, sem banco: as regras de docs/data/migration-playbook.md deixam de depender
/// de disciplina em revisao de PR e passam a quebrar o build.
/// </summary>
public sealed class MigrationGuardrailTests
{
    /// <summary>
    /// Migrations criadas antes do programa de evolucao do CRM. Ja estao aplicadas em
    /// producao e sao imutaveis; os guardrails valem para o que vier depois delas.
    /// </summary>
    private const string LegacyCutoffMigrationId = "20260625170337_CRM033_OpportunityCommercialTimeline";

    /// <summary>
    /// Migrations de passo Contract declaradas explicitamente. Uma migration so pode
    /// remover/renomear estrutura com dados, ou criar unique constraint sobre tabela
    /// existente, se estiver aqui com a justificativa e a Issue que a autoriza.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> DeclaredContractMigrations =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // Leads_API#55. Unico de vigencia na tabela de precos. A colisao e medida antes
            // pelo proprio Up(), que falha nomeando o papel/moeda duplicado e o script de
            // reconciliacao — em vez de deixar o SQL Server responder com o nome do indice no
            // meio do upgrade. Nenhuma linha de preco e alterada: escolher qual das duas
            // faixas vale e decisao comercial, nao de migration.
            ["20260828003943_CRM051_RateCardTemporalIntegrity"] =
                "Leads_API#55 — unicidade de vigencia (faixa em aberto e inicio) na tabela de precos.",
        };

    private static IReadOnlyList<(string Id, Migration Migration)> LoadMigrations()
    {
        var options = new DbContextOptionsBuilder<LeadsDbContext>()
            .UseNpgsql("Host=127.0.0.1;Database=migration_guardrails;Username=crm_betre;Password=crm_betre")
            .Options;

        using var ctx = new LeadsDbContext(options);
        var assembly = ctx.GetService<IMigrationsAssembly>();
        var provider = ctx.GetService<IDatabaseProvider>().Name;

        return assembly.Migrations
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => (pair.Key, assembly.CreateMigration(pair.Value, provider)))
            .ToArray();
    }

    private static bool IsLegacy(string migrationId) =>
        string.CompareOrdinal(migrationId, LegacyCutoffMigrationId) <= 0;

    private static HashSet<string> TablesCreatedIn(Migration migration) =>
        migration.UpOperations
            .OfType<CreateTableOperation>()
            .Select(op => op.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Existe_pelo_menos_uma_migration_carregavel()
    {
        // Se este teste falhar, os demais guardrails passariam vacuamente.
        Assert.NotEmpty(LoadMigrations());
    }

    [Fact]
    public void Migrations_novas_nao_removem_nem_renomeiam_estrutura_sem_declarar_contract()
    {
        var violations = new List<string>();

        foreach (var (id, migration) in LoadMigrations())
        {
            if (IsLegacy(id) || DeclaredContractMigrations.ContainsKey(id))
                continue;

            foreach (var operation in migration.UpOperations)
            {
                var description = operation switch
                {
                    DropColumnOperation op => $"DropColumn {op.Table}.{op.Name}",
                    DropTableOperation op => $"DropTable {op.Name}",
                    RenameColumnOperation op => $"RenameColumn {op.Table}.{op.Name} -> {op.NewName}",
                    RenameTableOperation op => $"RenameTable {op.Name} -> {op.NewName}",
                    _ => null,
                };

                if (description is not null)
                    violations.Add($"{id}: {description}");
            }
        }

        Assert.True(
            violations.Count == 0,
            "Operacoes destrutivas em Up() exigem passo Contract declarado em "
            + $"{nameof(DeclaredContractMigrations)} (ADR-0008): {string.Join("; ", violations)}");
    }

    [Fact]
    public void Migrations_novas_nao_adicionam_coluna_obrigatoria_sem_default_em_tabela_existente()
    {
        var violations = new List<string>();

        foreach (var (id, migration) in LoadMigrations())
        {
            if (IsLegacy(id))
                continue;

            var created = TablesCreatedIn(migration);

            foreach (var op in migration.UpOperations.OfType<AddColumnOperation>())
            {
                if (created.Contains(op.Table))
                    continue;

                // rowversion e preenchida pelo proprio SQL Server em toda linha existente.
                if (string.Equals(op.ColumnType, "rowversion", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!op.IsNullable && op.DefaultValue is null && op.DefaultValueSql is null)
                    violations.Add($"{id}: {op.Table}.{op.Name}");
            }
        }

        Assert.True(
            violations.Count == 0,
            "Coluna obrigatoria em tabela existente precisa nascer nullable e virar obrigatoria "
            + $"apenas no passo Contract (ADR-0008): {string.Join("; ", violations)}");
    }

    [Fact]
    public void Migrations_novas_nao_criam_unique_constraint_sobre_tabela_existente_sem_declarar_contract()
    {
        var violations = new List<string>();

        foreach (var (id, migration) in LoadMigrations())
        {
            if (IsLegacy(id) || DeclaredContractMigrations.ContainsKey(id))
                continue;

            var created = TablesCreatedIn(migration);

            foreach (var op in migration.UpOperations.OfType<CreateIndexOperation>())
            {
                if (!op.IsUnique || created.Contains(op.Table))
                    continue;

                if (CannotCollideWithExistingRows(op, migration))
                    continue;

                violations.Add($"{id}: {op.Table} ({string.Join(", ", op.Columns)})");
            }
        }

        Assert.True(
            violations.Count == 0,
            "Unique constraint sobre tabela com dados so entra depois de medir e resolver colisoes reais "
            + $"(ADR-0008, secao 3 do mapa de compatibilidade): {string.Join("; ", violations)}");
    }

    /// <summary>
    /// Se o indice unico e incapaz de colidir com o que ja esta gravado.
    /// </summary>
    /// <remarks>
    /// A regra existe porque unique sobre tabela com dados quebra o deploy na primeira
    /// duplicata real. Ha um caso em que isso nao pode acontecer: o indice e filtrado por
    /// `coluna IS NOT NULL`, e essa coluna nasceu nesta mesma migration como nullable sem
    /// default. Toda linha anterior tem NULL ali, o filtro as exclui, e o indice so passa a
    /// valer para linhas que ainda nao existem.
    ///
    /// Fora desse caso a exigencia continua de pe: medir colisoes e declarar o Contract.
    /// </remarks>
    private static bool CannotCollideWithExistingRows(CreateIndexOperation index, Migration migration)
    {
        if (string.IsNullOrWhiteSpace(index.Filter))
            return false;

        var addedNullableWithoutDefault = migration.UpOperations
            .OfType<AddColumnOperation>()
            .Where(op =>
                string.Equals(op.Table, index.Table, StringComparison.OrdinalIgnoreCase)
                && op.IsNullable
                && op.DefaultValue is null
                && op.DefaultValueSql is null)
            .Select(op => op.Name);

        return addedNullableWithoutDefault.Any(column =>
            index.Columns.Contains(column, StringComparer.OrdinalIgnoreCase)
            && index.Filter!.Contains($"[{column}] IS NOT NULL", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Nenhuma_migration_executa_sql_destrutivo()
    {
        // Vale inclusive para as migrations legadas: nenhuma delas pode ter apagado dados em massa.
        string[] forbidden = ["DROP DATABASE", "TRUNCATE TABLE", "DROP SCHEMA", "sp_detach_db"];
        var violations = new List<string>();

        foreach (var (id, migration) in LoadMigrations())
        {
            foreach (var op in migration.UpOperations.OfType<SqlOperation>())
            {
                var sql = op.Sql.ToUpperInvariant();

                foreach (var keyword in forbidden)
                {
                    if (sql.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                        violations.Add($"{id}: {keyword}");
                }

                // DELETE sem WHERE apaga a tabela inteira.
                var deleteIndex = sql.IndexOf("DELETE FROM", StringComparison.Ordinal);
                if (deleteIndex >= 0 && !sql[deleteIndex..].Contains("WHERE", StringComparison.Ordinal))
                    violations.Add($"{id}: DELETE FROM sem WHERE");
            }
        }

        Assert.True(
            violations.Count == 0,
            $"SQL destrutivo em migration (ADR-0008): {string.Join("; ", violations)}");
    }

    [Fact]
    public void Codigo_de_producao_nao_usa_EnsureDeleted_nem_EnsureCreated()
    {
        var repositoryRoot = FindRepositoryRoot();
        var sourceRoot = Path.Combine(repositoryRoot, "src");

        var violations = Directory
            .EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                           && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(path =>
            {
                var content = File.ReadAllText(path);
                return content.Contains("EnsureDeleted", StringComparison.Ordinal)
                       || content.Contains("EnsureCreated", StringComparison.Ordinal);
            })
            .Select(path => Path.GetRelativePath(repositoryRoot, path))
            .ToArray();

        Assert.True(
            violations.Length == 0,
            "O banco de producao tem dados reais; nenhum caminho pode recriar ou apagar o schema "
            + $"(ADR-0008): {string.Join(", ", violations)}");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LeadsApi.sln")))
                return directory.FullName;

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Nao foi possivel localizar a raiz do repositorio (LeadsApi.sln).");
    }
}
