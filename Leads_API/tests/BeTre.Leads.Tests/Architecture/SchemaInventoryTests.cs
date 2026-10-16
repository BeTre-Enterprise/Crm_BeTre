using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Tests.Architecture;

public sealed class SchemaInventoryTests
{
    private const string InventoryRelativePath = "docs/data/schema-inventory.md";

    private static string FindRepositoryFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Nao foi possivel localizar {relativePath} a partir de {AppContext.BaseDirectory}.");
    }

    private static LeadsDbContext CreateRelationalModelContext()
    {
        var options = new DbContextOptionsBuilder<LeadsDbContext>()
            .UseNpgsql("Host=127.0.0.1;Database=schema_inventory;Username=crm_betre;Password=crm_betre")
            .Options;

        return new LeadsDbContext(options);
    }

    [Fact]
    public void Inventario_descreve_todas_as_tabelas_do_modelo()
    {
        using var ctx = CreateRelationalModelContext();
        var inventory = File.ReadAllText(FindRepositoryFile(InventoryRelativePath));

        var missing = ctx.Model.GetEntityTypes()
            .Where(e => !e.IsOwned())
            .Select(e => e.GetTableName())
            .Where(table => !string.IsNullOrEmpty(table))
            .Distinct()
            .Where(table => !inventory.Contains($"### `{table}`", StringComparison.Ordinal))
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            missing.Length == 0,
            $"Tabelas ausentes em {InventoryRelativePath}: {string.Join(", ", missing)}. "
            + "Regere o inventario e revise o mapa de compatibilidade antes de mergear a migration.");
    }

    [Fact]
    public void Inventario_descreve_todas_as_colunas_do_modelo()
    {
        using var ctx = CreateRelationalModelContext();
        var inventory = File.ReadAllText(FindRepositoryFile(InventoryRelativePath));

        var missing = new List<string>();

        foreach (var entity in ctx.Model.GetEntityTypes().Where(e => !e.IsOwned()))
        {
            var table = entity.GetTableName();
            if (string.IsNullOrEmpty(table))
                continue;

            var sectionStart = inventory.IndexOf($"### `{table}`", StringComparison.Ordinal);
            if (sectionStart < 0)
                continue;

            var nextSection = inventory.IndexOf("\n### ", sectionStart + 1, StringComparison.Ordinal);
            var section = nextSection < 0 ? inventory[sectionStart..] : inventory[sectionStart..nextSection];

            foreach (var property in entity.GetProperties())
            {
                var column = property.GetColumnName();
                if (string.IsNullOrEmpty(column))
                    continue;

                if (!section.Contains($"| `{column}` |", StringComparison.Ordinal))
                    missing.Add($"{table}.{column}");
            }
        }

        Assert.True(
            missing.Count == 0,
            $"Colunas ausentes em {InventoryRelativePath}: {string.Join(", ", missing.OrderBy(x => x, StringComparer.Ordinal))}.");
    }

    [Fact]
    public void Inventario_referencia_a_migration_mais_recente()
    {
        var inventory = File.ReadAllText(FindRepositoryFile(InventoryRelativePath));
        var migrationsDirectory = Path.GetDirectoryName(
            FindRepositoryFile("src/BeTre.Leads.Infrastructure/Persistence/Migrations/LeadsDbContextModelSnapshot.cs"))!;

        var latest = Directory.GetFiles(migrationsDirectory, "*.cs")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => name is not null
                           && !name.EndsWith(".Designer", StringComparison.Ordinal)
                           && !name.Contains("ModelSnapshot", StringComparison.Ordinal))
            .OrderBy(name => name, StringComparer.Ordinal)
            .Last()!;

        Assert.True(
            inventory.Contains(latest, StringComparison.Ordinal),
            $"O inventario aponta para uma migration desatualizada; a mais recente e '{latest}'.");
    }
}
