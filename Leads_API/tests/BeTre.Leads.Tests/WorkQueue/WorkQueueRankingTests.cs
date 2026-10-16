using BeTre.Leads.Application.Modules.WorkQueue;
using BeTre.Leads.Application.Modules.WorkQueue.Dtos;

namespace BeTre.Leads.Tests.WorkQueue;

public sealed class WorkQueueRankingTests
{
    private static WorkQueueItemDto Item(
        string id,
        WorkQueueSeverity severity,
        int urgencyDays,
        DateTime? dueAt = null)
    {
        return new WorkQueueItemDto(
            id,
            WorkQueueItemType.OverdueActivity,
            severity,
            WorkQueueRanking.Score(severity, urgencyDays),
            "motivo",
            "titulo",
            WorkQueueEntityKind.Activity,
            Guid.NewGuid(),
            "/app/activities/x",
            DueAt: dueAt);
    }

    [Fact]
    public void Severidade_decide_o_bloco_antes_de_qualquer_urgencia()
    {

        var critical = WorkQueueRanking.Score(WorkQueueSeverity.Critical, 0);
        var high = WorkQueueRanking.Score(WorkQueueSeverity.High, WorkQueueRanking.MaxUrgencyDays);

        Assert.True(critical > high);
    }

    [Fact]
    public void Dentro_do_bloco_o_mais_antigo_vem_primeiro()
    {
        var older = WorkQueueRanking.Score(WorkQueueSeverity.High, 12);
        var newer = WorkQueueRanking.Score(WorkQueueSeverity.High, 2);

        Assert.True(older > newer);
    }

    [Fact]
    public void Urgencia_absurda_nao_invade_o_bloco_de_cima()
    {

        var clamped = WorkQueueRanking.Score(WorkQueueSeverity.Medium, 100_000);
        var above = WorkQueueRanking.Score(WorkQueueSeverity.High, 0);

        Assert.True(clamped < above);
    }

    [Fact]
    public void Empate_de_pontuacao_e_resolvido_por_prazo_e_depois_por_identidade()
    {
        var earlier = new DateTime(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc);
        var later = new DateTime(2026, 3, 1, 17, 0, 0, DateTimeKind.Utc);

        var ordered = WorkQueueRanking.Order(
        [
            Item("activity:c", WorkQueueSeverity.High, 3, later),
            Item("activity:a", WorkQueueSeverity.High, 3, earlier),
            Item("activity:b", WorkQueueSeverity.High, 3, earlier)
        ]);

        Assert.Equal(["activity:a", "activity:b", "activity:c"], ordered.Select(x => x.Id));
    }

    [Fact]
    public void Ordem_e_estavel_entre_duas_consultas_identicas()
    {
        WorkQueueItemDto[] items =
        [
            Item("proposal:2", WorkQueueSeverity.Critical, 1),
            Item("activity:1", WorkQueueSeverity.High, 40),
            Item("lead:3", WorkQueueSeverity.Medium, 2),
            Item("opportunity:4", WorkQueueSeverity.High, 40)
        ];

        var first = WorkQueueRanking.Order(items).Select(x => x.Id).ToList();
        var second = WorkQueueRanking.Order(items.Reverse()).Select(x => x.Id).ToList();

        Assert.Equal(first, second);
    }

    [Fact]
    public void Item_sem_prazo_perde_o_desempate_para_quem_tem()
    {

        var ordered = WorkQueueRanking.Order(
        [
            Item("opportunity:sem-prazo", WorkQueueSeverity.Medium, 5),
            Item("activity:com-prazo", WorkQueueSeverity.Medium, 5, new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc))
        ]);

        Assert.Equal("activity:com-prazo", ordered[0].Id);
    }

    [Theory]
    [InlineData(0, false, WorkQueueSeverity.High)]
    [InlineData(6, false, WorkQueueSeverity.High)]
    [InlineData(7, false, WorkQueueSeverity.Critical)]
    [InlineData(1, true, WorkQueueSeverity.Critical)]
    public void Atividade_vencida_escala_com_o_atraso_e_com_a_prioridade(
        int overdueDays,
        bool isUrgent,
        WorkQueueSeverity expected)
    {
        Assert.Equal(expected, WorkQueueRanking.OverdueActivitySeverity(overdueDays, isUrgent));
    }

    [Fact]
    public void O_que_vence_hoje_nao_compete_com_o_que_ja_falhou()
    {
        var today = WorkQueueRanking.Score(WorkQueueRanking.ActivityDueTodaySeverity(false), 0);
        var overdue = WorkQueueRanking.Score(WorkQueueRanking.OverdueActivitySeverity(1, false), 1);

        Assert.True(overdue > today);
    }

    [Theory]
    [InlineData(2, WorkQueueSeverity.Medium)]
    [InlineData(3, WorkQueueSeverity.High)]
    [InlineData(30, WorkQueueSeverity.High)]
    public void Lead_sem_triagem_esquenta_com_o_silencio(int ageDays, WorkQueueSeverity expected)
    {
        Assert.Equal(expected, WorkQueueRanking.UntriagedLeadSeverity(ageDays));
    }

    [Theory]
    [InlineData(16, 15, WorkQueueSeverity.High)]
    [InlineData(30, 15, WorkQueueSeverity.High)]
    [InlineData(31, 15, WorkQueueSeverity.Critical)]
    public void Negocio_parado_usa_o_prazo_da_propria_etapa(
        int daysInStage,
        int attentionDays,
        WorkQueueSeverity expected)
    {

        Assert.Equal(expected, WorkQueueRanking.StalledOpportunitySeverity(daysInStage, attentionDays));
    }

    [Fact]
    public void Proposta_vencida_pesa_mais_que_proposta_vencendo()
    {
        Assert.True(WorkQueueRanking.ExpiredProposalSeverity > WorkQueueRanking.ExpiringProposalSeverity);
    }
}
