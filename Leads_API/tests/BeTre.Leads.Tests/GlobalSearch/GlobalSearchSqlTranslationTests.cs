using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Modules.GlobalSearch.Dtos;
using BeTre.Leads.Infrastructure.Modules.GlobalSearch;
using BeTre.Leads.Tests.Migrations;

namespace BeTre.Leads.Tests.GlobalSearch;

public sealed class GlobalSearchSqlTranslationTests
{
    private static readonly Guid CompanyId = new("99994000-0000-0000-0000-000000000001");
    private static readonly Guid ContactId = new("99994000-0000-0000-0000-000000000002");
    private static readonly Guid LeadId = new("99994000-0000-0000-0000-000000000003");

    private static string SeedSql() => $"""
        INSERT INTO crm."Companies" ("Id", "Name", "IsArchived", "IsDeleted", "CreatedAt", "RowVersion") VALUES
            ('{CompanyId}', 'Silva Consultoria', false, false, '2026-01-01T10:00:00', '\x00');

        INSERT INTO crm."Contacts" ("Id", "CompanyId", "Name", "Email", "NormalizedEmail", "IsPrimary", "IsDeleted", "CreatedAt", "RowVersion")
        VALUES ('{ContactId}', '{CompanyId}', 'Ana Silva', 'ana@example.com',
                'ana@example.com', true, false, '2026-01-01T10:00:00', '\x00');

        INSERT INTO dbo."Leads"
            ("Id", "Name", "Email", "NormalizedEmail", "Message", "ConsentAccepted", "Status", "Priority",
             "Score", "ScoreVersion", "IsDeleted", "CreatedAt", "CaptchaProvider", "RowVersion")
        VALUES ('{LeadId}', 'Bruno Silva', 'bruno@example.com', 'bruno@example.com',
                'Quero um orçamento', true, 'Created', 1, 0, 0, false, '2026-01-01T10:00:00',
                'turnstile', '\x00');
        """;

    private static GlobalSearchScope FullScope() =>
        new(new HashSet<string>(Capabilities.All, StringComparer.Ordinal));

    [Fact]
    public async Task A_busca_global_inteira_vira_SQL()
    {
        await using var harness = PostgresMigrationHarness.TryCreate("searchsql");
        if (harness is null)
        {
            PostgresMigrationHarness.AssertSkipIsAllowed();
            return;
        }

        await harness.MigrateToAsync();
        await harness.ExecuteAsync(SeedSql());

        await using var ctx = harness.CreateContext();
        var service = new GlobalSearchService(ctx);

        var response = await service.SearchAsync(
            new GlobalSearchRequest("Silva", 10, FullScope()),
            CancellationToken.None);

        Assert.NotEmpty(response.Items);
    }

    [Fact]
    public async Task Cada_fonte_da_busca_vira_SQL_sozinha()
    {
        await using var harness = PostgresMigrationHarness.TryCreate("searchsqlsource");
        if (harness is null)
        {
            PostgresMigrationHarness.AssertSkipIsAllowed();
            return;
        }

        await harness.MigrateToAsync();
        await harness.ExecuteAsync(SeedSql());

        await using var ctx = harness.CreateContext();
        var service = new GlobalSearchService(ctx);

        var failures = new List<string>();

        foreach (var capability in Capabilities.All.Where(x => x.EndsWith(".read", StringComparison.Ordinal)))
        {
            var scope = new GlobalSearchScope(new HashSet<string>([capability], StringComparer.Ordinal));

            try
            {
                await service.SearchAsync(
                    new GlobalSearchRequest("Silva", 10, scope),
                    CancellationToken.None);
            }
            catch (Exception ex)
            {
                failures.Add($"{capability}: {ex.GetType().Name} — {ex.Message.Split('\n')[0]}");
            }
        }

        Assert.True(
            failures.Count == 0,
            "Fontes da busca que não viram SQL:\n" + string.Join("\n", failures));
    }

    [Fact]
    public async Task A_busca_por_email_encontra_o_lead()
    {
        await using var harness = PostgresMigrationHarness.TryCreate("searchemail");
        if (harness is null)
        {
            PostgresMigrationHarness.AssertSkipIsAllowed();
            return;
        }

        await harness.MigrateToAsync();
        await harness.ExecuteAsync(SeedSql());

        await using var ctx = harness.CreateContext();
        var service = new GlobalSearchService(ctx);

        var response = await service.SearchAsync(
            new GlobalSearchRequest("bruno@example.com", 10, FullScope()),
            CancellationToken.None);

        Assert.Contains(response.Items, hit => hit.Id == LeadId);
    }
}
