using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using BeTre.Leads.Domain.Shared.Lifecycle;
using BeTre.Leads.Infrastructure.Persistence;

namespace BeTre.Leads.Tests.Data;

public sealed class CascadeSafetyTests
{
    private static IModel Model()
    {
        var options = new DbContextOptionsBuilder<LeadsDbContext>()
            .UseNpgsql("Host=127.0.0.1;Database=cascade_tests;Username=crm_betre;Password=crm_betre")
            .Options;

        using var ctx = new LeadsDbContext(options);
        return ctx.Model;
    }

    private static readonly HashSet<string> AggregateInternal = new(StringComparer.Ordinal)
    {
        "EstimateLine", "EstimateAssumption", "EstimateOutOfScope",
        "ProposalItem", "ProposalSection",
        "OpportunityStageHistory", "OpportunityTimelineEvent",
        "UserRole", "RefreshToken",

        "Notification",

        "CommunicationTemplateRevision",
    };

    [Fact]
    public void Nenhuma_FK_cascateia_para_um_aggregate_que_a_matriz_protege()
    {
        var protectedAggregates = LifecyclePolicy.All
            .Where(rule => !rule.Allowed.Contains(LifecycleOperation.HardDelete))
            .Select(rule => rule.Aggregate)
            .ToHashSet(StringComparer.Ordinal);

        var offenders = new List<string>();

        foreach (var entity in Model().GetEntityTypes())
        {
            foreach (var fk in entity.GetForeignKeys())
            {
                if (fk.DeleteBehavior is not (DeleteBehavior.Cascade or DeleteBehavior.ClientCascade))
                    continue;

                var child = entity.ClrType.Name;

                if (AggregateInternal.Contains(child))
                    continue;

                if (protectedAggregates.Contains(child))
                {
                    offenders.Add(
                        $"{child} cascateia de {fk.PrincipalEntityType.ClrType.Name} " +
                        $"({string.Join(", ", fk.Properties.Select(p => p.Name))})");
                }
            }
        }

        Assert.True(offenders.Count == 0,
            "FK apaga em cascata registro que a matriz de lifecycle nao deixa apagar:\n  "
            + string.Join("\n  ", offenders)
            + "\nUse Restrict: o erro de banco e melhor do que a perda silenciosa.");
    }

    [Fact]
    public void Todo_aggregate_com_soft_delete_esconde_o_apagado_por_query_filter()
    {

        var model = Model();
        var offenders = new List<string>();

        foreach (var rule in LifecyclePolicy.All.Where(r => r.Allowed.Contains(LifecycleOperation.SoftDelete)))
        {
            var entity = model.GetEntityTypes().SingleOrDefault(e => e.ClrType.Name == rule.Aggregate);

            if (entity is null)
                continue;

            if (entity.GetQueryFilter() is null)
                offenders.Add(rule.Aggregate);
        }

        Assert.True(offenders.Count == 0, $"Sem query filter: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void Agregados_editaveis_por_mais_de_uma_pessoa_tem_token_de_concorrencia()
    {

        var model = Model();

        string[] concurrent = ["Company", "Contact", "Opportunity", "Estimate", "Proposal", "Activity", "Lead"];

        var missing = concurrent
            .Where(name =>
            {
                var entity = model.GetEntityTypes().SingleOrDefault(e => e.ClrType.Name == name);
                return entity is null || entity.GetProperties().All(p => !p.IsConcurrencyToken);
            })
            .ToList();

        Assert.True(missing.Count == 0, $"Sem token de concorrencia: {string.Join(", ", missing)}");
    }
}
