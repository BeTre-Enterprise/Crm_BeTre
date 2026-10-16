using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace BeTre.Leads.Tests.Migrations;

/// <summary>
/// Cria um banco PostgreSQL descartavel e aplica a baseline.
/// So roda quando MIGRATION_TESTS_POSTGRES aponta para um servidor descartavel.
/// </summary>
public sealed class PostgresMigrationHarness : IAsyncDisposable
{
    public const string ConnectionStringVariable = "MIGRATION_TESTS_POSTGRES";
    public const string RequiredVariable = "MIGRATION_TESTS_REQUIRED";

    private readonly string _databaseName;
    private readonly string _adminConnectionString;

    public string ConnectionString { get; }

    private PostgresMigrationHarness(string serverConnectionString, string databaseName)
    {
        _databaseName = databaseName;

        var builder = new NpgsqlConnectionStringBuilder(serverConnectionString)
        {
            Database = databaseName,
        };
        ConnectionString = builder.ConnectionString;

        builder.Database = "postgres";
        _adminConnectionString = builder.ConnectionString;
    }

    public static PostgresMigrationHarness? TryCreate(string purpose)
    {
        var server = Environment.GetEnvironmentVariable(ConnectionStringVariable);
        if (string.IsNullOrWhiteSpace(server))
            return null;

        var name = $"leads_migration_test_{purpose}_{Guid.NewGuid():N}";
        return new PostgresMigrationHarness(server, name);
    }

    public static string SkipReason =>
        $"Defina {ConnectionStringVariable} apontando para um PostgreSQL descartavel para executar os testes de migration.";

    public static void AssertSkipIsAllowed()
    {
        var required = Environment.GetEnvironmentVariable(RequiredVariable);
        var isRequired = string.Equals(required, "true", StringComparison.OrdinalIgnoreCase)
                         || string.Equals(required, "1", StringComparison.Ordinal);

        Assert.False(isRequired, $"{RequiredVariable} esta ligado, mas {SkipReason}");
    }

    public LeadsDbContext CreateContext(IInterceptor? interceptor = null)
    {
        var builder = new DbContextOptionsBuilder<LeadsDbContext>()
            .UseNpgsql(ConnectionString, sql => sql.CommandTimeout(180));

        if (interceptor is not null)
            builder = builder.AddInterceptors(interceptor);

        return new LeadsDbContext(builder.Options);
    }

    public async Task MigrateToAsync(string? targetMigration = null)
    {
        await using var ctx = CreateContext();
        var migrator = ctx.GetService<IMigrator>();
        await migrator.MigrateAsync(targetMigration);
    }

    public async Task<IReadOnlyList<string>> AppliedMigrationsAsync()
    {
        await using var ctx = CreateContext();
        return (await ctx.Database.GetAppliedMigrationsAsync()).ToArray();
    }

    public async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection) { CommandTimeout = 180 };
        await command.ExecuteNonQueryAsync();
    }

    public async Task<T?> ScalarAsync<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection) { CommandTimeout = 180 };
        var value = await command.ExecuteScalarAsync();
        return value is null or DBNull ? default : (T)Convert.ChangeType(value, typeof(T));
    }

    public async Task<IReadOnlyList<string>> QueryStringsAsync(string sql)
    {
        var rows = new List<string>();
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection) { CommandTimeout = 180 };
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var values = new string[reader.FieldCount];
            for (var i = 0; i < reader.FieldCount; i++)
                values[i] = reader.IsDBNull(i) ? "NULL" : reader.GetValue(i).ToString() ?? string.Empty;
            rows.Add(string.Join(" | ", values));
        }

        return rows;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await using var connection = new NpgsqlConnection(_adminConnectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                $"""
                SELECT pg_terminate_backend(pid)
                FROM pg_stat_activity
                WHERE datname = '{_databaseName}' AND pid <> pg_backend_pid();
                DROP DATABASE IF EXISTS "{_databaseName}";
                """,
                connection)
            { CommandTimeout = 180 };
            await command.ExecuteNonQueryAsync();
        }
        catch
        {
        }
    }
}
