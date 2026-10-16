using BeTre.Leads.Application.Modules.GlobalSearch.Dtos;
using BeTre.Leads.Infrastructure.Modules.GlobalSearch;
using BeTre.Leads.Infrastructure.Modules.Overview.Repositories;
using BeTre.Leads.Infrastructure.Persistence;
using BeTre.Leads.Tests.Migrations;

namespace BeTre.Leads.Tests.Performance;

public sealed class ReadModelQueryBudgetTests
{
    private const int Small = 1;
    private const int Large = 40;

    private static readonly Guid CompanyId = new("99995000-0000-0000-0000-000000000001");
    private static readonly Guid PrimaryContactId = new("99995000-0000-0000-0000-000000000002");
    private static readonly Guid OpportunityId = new("99995000-0000-0000-0000-000000000003");
    private static readonly Guid UserId = new("99995000-0000-0000-0000-000000000005");

    private static async Task<PostgresMigrationHarness?> ArrangeAsync(string purpose, int volume)
    {
        var harness = PostgresMigrationHarness.TryCreate(purpose);
        if (harness is null)
        {
            PostgresMigrationHarness.AssertSkipIsAllowed();
            return null;
        }

        await harness.MigrateToAsync();
        await harness.ExecuteAsync(SeedSql(volume));
        return harness;
    }

    private static string SeedSql(int volume)
    {
        var sql = new System.Text.StringBuilder();

        sql.AppendLine($"""
            INSERT INTO crm."Users" ("Id", "Name", "Email", "PasswordHash") VALUES
                ('{UserId}', 'Dono da carteira', 'dono@example.com', 'x');

            INSERT INTO crm."Companies" ("Id", "Name", "IsArchived", "IsDeleted", "CreatedAt", "OwnerUserId", "RowVersion") VALUES
                ('{CompanyId}', 'Conta de volume', false, false, '2026-01-01T10:00:00', '{UserId}', '\x00');
            """);

        for (var i = 0; i < volume; i++)
        {
            var contactId = i == 0 ? PrimaryContactId : Guid.NewGuid();
            var opportunityId = i == 0 ? OpportunityId : Guid.NewGuid();

            sql.AppendLine($"""
                INSERT INTO crm."Contacts" ("Id", "CompanyId", "Name", "Email", "IsPrimary", "IsDeleted", "CreatedAt", "RowVersion")
                VALUES ('{contactId}', '{CompanyId}', 'Contato {i:000}',
                        'contato{i:000}@example.com', {(i == 0 ? "true" : "false")}, false, '2026-01-01T10:00:00', '\x00');

                INSERT INTO crm."Opportunities"
                    ("Id", "CompanyId", "PrimaryContactId", "StageId", "OwnerUserId", "Title", "Status",
                     "RevenueRecurrence", "ExpectedValue", "IsDeleted", "CreatedAt", "RowVersion")
                VALUES ('{opportunityId}', '{CompanyId}', '{contactId}',
                        (SELECT "Id" FROM crm."OpportunityStages" ORDER BY "SortOrder" LIMIT 1), '{UserId}',
                        'Negocio {i:000}', 'Open', 'OneTime', 1000.00, false,
                        '2026-01-01T10:00:00', '\x00');

                INSERT INTO crm."Activities"
                    ("Id", "CompanyId", "ContactId", "OpportunityId", "Subject", "Type", "Status", "Priority",
                     "Recurrence", "RecurrenceInterval", "SeriesSequence", "IsAllDay", "IsDeleted",
                     "DueAt", "CreatedAt", "RowVersion")
                VALUES ('{Guid.NewGuid()}', '{CompanyId}', '{contactId}', '{opportunityId}',
                        'Atividade {i:000}', 'Call', 'Open', 'Normal', 'None', 1, 0, false, false,
                        '2026-06-01T10:00:00', '2026-01-01T10:00:00', '\x00');

                INSERT INTO crm."Notes"
                    ("Id", "EntityType", "EntityId", "Text", "CreatedByUserId", "IsDeleted", "CreatedAt")
                VALUES ('{Guid.NewGuid()}', 'Company', '{CompanyId}', 'Nota {i:000}',
                        '{UserId}', false, '2026-01-01T10:00:00');
                """);
        }

        return sql.ToString();
    }

    private static async Task<(int Small, int Large)> MeasureAsync(
        string purpose,
        Func<LeadsDbContext, Task> read)
    {
        var counts = new int[2];
        var volumes = new[] { Small, Large };

        for (var index = 0; index < volumes.Length; index++)
        {
            await using var harness = await ArrangeAsync($"{purpose}{volumes[index]}", volumes[index]);
            if (harness is null) return (0, 0);

            var counter = new QueryCounter();
            await using var ctx = harness.CreateContext(counter);

            await read(ctx);
            counter.Reset();

            await read(ctx);
            counts[index] = counter.Count;
        }

        return (counts[0], counts[1]);
    }

    private static void AssertFlat(string readModel, (int Small, int Large) measured, int budget)
    {

        if (measured is { Small: 0, Large: 0 }) return;

        Assert.True(
            measured.Small == measured.Large,
            $"{readModel} faz {measured.Small} consulta(s) com {Small} linha(s) e "
            + $"{measured.Large} com {Large}. A diferença é N+1: a tela passa a custar mais "
            + "conforme a conta cresce, e a conta cresce.");

        Assert.True(
            measured.Large <= budget,
            $"{readModel} faz {measured.Large} consultas, e o orçamento é {budget}. "
            + "O orçamento tem folga de propósito — ele existe para pegar cinco consultas "
            + "novas de uma vez, não para congelar o número. Se a mudança se justifica, "
            + "mova o orçamento no mesmo PR e diga por quê.");
    }

    [Fact]
    public async Task Empresa_360_nao_custa_mais_conforme_a_conta_cresce()
    {
        var measured = await MeasureAsync(
            "perfcompany",
            ctx => new CompanyOverviewRepository(ctx).GetAsync(CompanyId, 5, CancellationToken.None));

        AssertFlat("Empresa 360", measured, budget: 18);
    }

    [Fact]
    public async Task Contato_360_nao_custa_mais_conforme_a_conta_cresce()
    {
        var measured = await MeasureAsync(
            "perfcontact",
            ctx => new ContactOverviewRepository(ctx)
                .GetAsync(PrimaryContactId, 5, CancellationToken.None));

        AssertFlat("Contato 360", measured, budget: 14);
    }

    [Fact]
    public async Task Oportunidade_360_nao_custa_mais_conforme_a_conta_cresce()
    {
        var measured = await MeasureAsync(
            "perfopportunity",
            ctx => new OpportunityOverviewRepository(ctx)
                .GetAsync(OpportunityId, 5, CancellationToken.None));

        AssertFlat("Oportunidade 360", measured, budget: 21);
    }

    [Fact]
    public async Task Busca_global_nao_custa_mais_conforme_a_base_cresce()
    {

        var scope = new GlobalSearchScope(new HashSet<string>(
            BeTre.Leads.Application.Auth.Capabilities.All,
            StringComparer.Ordinal));

        var measured = await MeasureAsync(
            "perfsearch",
            ctx => new GlobalSearchService(ctx)
                .SearchAsync(new GlobalSearchRequest("Contato", 10, scope), CancellationToken.None));

        AssertFlat("Busca global", measured, budget: 16);
    }
}
