using BeTre.Leads.Domain.Analytics;

namespace BeTre.Leads.Tests.Analytics;

public sealed class CommercialMetricsTests
{
    private static ClosedDeal Deal(bool won, int daysToClose = 10) =>
        new(new DateTime(2026, 1, 1), new DateTime(2026, 1, 1).AddDays(daysToClose), won);

    [Fact]
    public void Sem_negocio_fechado_a_taxa_de_ganho_e_indefinida_e_nao_zero()
    {

        var rate = CommercialMetrics.WinRate([]);

        Assert.Null(rate.Value);
        Assert.Equal(0, rate.Denominator);
    }

    [Theory]
    [InlineData(3, 5, 0.375)]
    [InlineData(1, 0, 1.0)]
    [InlineData(0, 4, 0.0)]
    public void A_taxa_de_ganho_divide_ganhos_por_fechados(int won, int lost, double expected)
    {
        var deals = Enumerable.Repeat(Deal(true), won).Concat(Enumerable.Repeat(Deal(false), lost));

        Assert.Equal((decimal)expected, CommercialMetrics.WinRate(deals).Value);
    }

    [Fact]
    public void A_taxa_de_ganho_ignora_o_que_ainda_esta_aberto()
    {

        var closed = new[] { Deal(true), Deal(false) };
        var rate = CommercialMetrics.WinRate(closed);

        Assert.Equal(2, rate.Denominator);
        Assert.Equal(0.5m, rate.Value);
    }

    [Fact]
    public void Ganho_e_perda_somam_um_sobre_o_mesmo_denominador()
    {
        var closed = new[] { Deal(true), Deal(false), Deal(false) };

        Assert.Equal(1m, CommercialMetrics.WinRate(closed).Value + CommercialMetrics.LossRate(closed).Value);
    }

    [Fact]
    public void A_taxa_carrega_numerador_e_denominador()
    {

        var rate = CommercialMetrics.WinRate([Deal(true), Deal(false), Deal(false)]);

        Assert.Equal(1, rate.Numerator);
        Assert.Equal(3, rate.Denominator);
    }

    [Fact]
    public void O_ciclo_de_venda_conta_so_os_ganhos()
    {

        var cycle = CommercialMetrics.SalesCycle([Deal(true, 30), Deal(false, 2)]);

        Assert.Equal(1, cycle.SampleSize);
        Assert.Equal(30m, cycle.AverageDays);
    }

    [Fact]
    public void Sem_venda_no_periodo_o_ciclo_e_nulo_e_nao_zero()
    {
        var cycle = CommercialMetrics.SalesCycle([Deal(false, 5)]);

        Assert.Null(cycle.AverageDays);
        Assert.Null(cycle.MedianDays);
        Assert.Equal(0, cycle.SampleSize);
    }

    [Fact]
    public void A_mediana_acompanha_a_media_porque_a_media_mente()
    {

        var cycle = CommercialMetrics.SalesCycle([
            Deal(true, 10),
            Deal(true, 12),
            Deal(true, 14),
            Deal(true, 730),
        ]);

        Assert.Equal(191.5m, cycle.AverageDays);
        Assert.Equal(13m, cycle.MedianDays);
    }

    [Fact]
    public void A_mediana_de_conjunto_par_e_a_media_dos_dois_centrais()
    {

        var cycle = CommercialMetrics.SalesCycle([Deal(true, 10), Deal(true, 21)]);

        Assert.Equal(15.5m, cycle.MedianDays);
    }

    [Fact]
    public void O_tempo_por_etapa_ignora_a_passagem_que_ainda_nao_terminou()
    {

        var stage = Guid.NewGuid();
        var times = CommercialMetrics.TimeInStage([
            new StageVisit(stage, new DateTime(2026, 1, 1), new DateTime(2026, 1, 11)),
            new StageVisit(stage, new DateTime(2026, 2, 1), LeftAt: null),
        ]);

        Assert.Equal(1, times[stage].SampleSize);
        Assert.Equal(10m, times[stage].AverageDays);
    }

    [Fact]
    public void O_tempo_por_etapa_separa_cada_etapa()
    {
        var prospect = Guid.NewGuid();
        var proposal = Guid.NewGuid();

        var times = CommercialMetrics.TimeInStage([
            new StageVisit(prospect, new DateTime(2026, 1, 1), new DateTime(2026, 1, 3)),
            new StageVisit(proposal, new DateTime(2026, 1, 3), new DateTime(2026, 1, 13)),
        ]);

        Assert.Equal(2m, times[prospect].AverageDays);
        Assert.Equal(10m, times[proposal].AverageDays);
    }

    [Fact]
    public void O_ticket_medio_ignora_o_negocio_sem_valor_informado()
    {

        Assert.Equal(15_000m, CommercialMetrics.AverageTicket([10_000m, 20_000m, null]));
    }

    [Fact]
    public void Sem_nenhum_valor_conhecido_o_ticket_medio_e_nulo()
    {
        Assert.Null(CommercialMetrics.AverageTicket([null, null]));
        Assert.Null(CommercialMetrics.AverageTicket([]));
    }

    [Theory]
    [InlineData(120, 100, 0.2)]
    [InlineData(80, 100, -0.2)]
    [InlineData(100, 100, 0.0)]
    public void A_tendencia_compara_com_o_periodo_anterior(double current, double previous, double expected)
    {
        Assert.Equal((decimal)expected, CommercialMetrics.Trend((decimal)current, (decimal)previous));
    }

    [Fact]
    public void Sem_base_de_comparacao_a_tendencia_e_nula()
    {

        Assert.Null(CommercialMetrics.Trend(50m, 0m));
        Assert.Null(CommercialMetrics.Trend(50m, null));
        Assert.Null(CommercialMetrics.Trend(null, 50m));
    }
}
