using BeTre.Leads.Domain.Opportunities;

namespace BeTre.Leads.Tests.Opportunities;

public sealed class OpportunityAgingTests
{
    private static readonly DateTime Now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Dias_na_etapa_contam_da_entrada_nela()
    {
        Assert.Equal(10, OpportunityAging.DaysInStage(Now.AddDays(-10), Now.AddDays(-90), Now));
    }

    [Fact]
    public void Sem_entrada_registrada_a_criacao_responde()
    {
        Assert.Equal(90, OpportunityAging.DaysInStage(null, Now.AddDays(-90), Now));
    }

    [Fact]
    public void Data_no_futuro_nao_produz_dias_negativos()
    {
        Assert.Equal(0, OpportunityAging.DaysInStage(Now.AddDays(3), Now.AddDays(-90), Now));
    }

    [Fact]
    public void Sem_interacao_o_tempo_desde_a_ultima_e_nulo()
    {
        Assert.Null(OpportunityAging.DaysSinceLastActivity(null, Now));
        Assert.Equal(7, OpportunityAging.DaysSinceLastActivity(Now.AddDays(-7), Now));
    }

    [Theory]
    [InlineData(OpportunityStatus.Open, 31, 30, true)]
    [InlineData(OpportunityStatus.Open, 30, 30, false)]
    [InlineData(OpportunityStatus.Open, 5, 30, false)]
    public void Parado_e_passar_do_prazo_da_etapa(
        OpportunityStatus status,
        int daysInStage,
        int? attentionDays,
        bool expected)
    {
        Assert.Equal(expected, OpportunityAging.IsStalled(status, daysInStage, attentionDays));
    }

    [Fact]
    public void Etapa_sem_prazo_nunca_marca_negocio_como_parado()
    {
        Assert.False(OpportunityAging.IsStalled(OpportunityStatus.Open, 900, null));
    }

    [Theory]
    [InlineData(OpportunityStatus.Won)]
    [InlineData(OpportunityStatus.Lost)]
    public void Negocio_fechado_nao_esta_parado(OpportunityStatus status)
    {
        Assert.False(OpportunityAging.IsStalled(status, 900, 30));
        Assert.False(OpportunityAging.HasNoNextStep(status, null));
        Assert.False(OpportunityAging.IsCloseDateOverdue(status, Now.AddDays(-30), Now));
    }

    [Fact]
    public void Sem_proxima_conversa_e_sinal_de_negocio_aberto()
    {
        Assert.True(OpportunityAging.HasNoNextStep(OpportunityStatus.Open, null));
        Assert.False(OpportunityAging.HasNoNextStep(OpportunityStatus.Open, Now.AddDays(2)));
    }

    [Fact]
    public void Fechamento_vencido_e_data_no_passado_com_negocio_aberto()
    {
        Assert.True(OpportunityAging.IsCloseDateOverdue(OpportunityStatus.Open, Now.AddDays(-1), Now));
        Assert.False(OpportunityAging.IsCloseDateOverdue(OpportunityStatus.Open, Now, Now));
        Assert.False(OpportunityAging.IsCloseDateOverdue(OpportunityStatus.Open, null, Now));
    }

    [Fact]
    public void Mover_etapa_reinicia_o_aging()
    {
        var opportunity = OpportunityFixture.Create();
        var before = opportunity.EnteredCurrentStageAt;

        opportunity.MoveStage(Guid.NewGuid());

        Assert.NotNull(opportunity.EnteredCurrentStageAt);
        Assert.True(opportunity.EnteredCurrentStageAt >= before);
    }

    [Fact]
    public void Reabrir_reinicia_o_aging()
    {
        var opportunity = OpportunityFixture.Create();
        opportunity.MarkLost(Guid.NewGuid(), "Sem budget");

        var beforeReopen = DateTime.UtcNow;
        opportunity.Reopen();

        Assert.True(opportunity.EnteredCurrentStageAt >= beforeReopen);
        Assert.Equal(OpportunityStatus.Open, opportunity.Status);
    }

    [Fact]
    public void Negocio_novo_entra_na_etapa_quando_nasce()
    {
        var opportunity = OpportunityFixture.Create();

        Assert.Equal(opportunity.CreatedAt, opportunity.EnteredCurrentStageAt);
    }
}

internal static class OpportunityFixture
{
    public static Opportunity Create() => Opportunity.Create(
        "Negócio de teste",
        Guid.NewGuid(),
        primaryContactId: null,
        ownerUserId: null,
        stageId: Guid.NewGuid(),
        expectedValue: 1000m,
        probability: 0.5m,
        expectedCloseDate: null);
}
