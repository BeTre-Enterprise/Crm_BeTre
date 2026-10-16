using BeTre.Leads.Domain.Opportunities.Terms;

namespace BeTre.Leads.Tests.Opportunities;

public sealed class OpportunityCommercialMetricsTests
{
    private static readonly Guid Deal = Guid.NewGuid();

    private static OpportunityTerm Setup(decimal amount = 15000m, string? currency = null) =>
        OpportunityTerm.OneTime(Deal, "Setup", amount, currency);

    private static OpportunityTerm Monthly(decimal amount = 3000m, int? cycles = 12, bool indefinite = false) =>
        OpportunityTerm.Recurring(Deal, "Mensalidade", amount, OpportunityTermFrequency.Monthly,
            cycleCount: cycles, isIndefinite: indefinite);

    [Fact]
    public void Negocio_sem_termo_tem_resumo_zerado_e_nao_nulo()
    {
        var summary = OpportunityCommercialMetrics.Summarize([], 0.5m);

        Assert.Equal(0m, summary.OneTimeTotal);
        Assert.Equal(0m, summary.Mrr);
        Assert.Equal(0m, summary.Arr);
        Assert.Equal(0m, summary.Tcv);
        Assert.False(summary.IsTcvIndeterminate);
        Assert.Null(summary.Currency);
    }

    [Fact]
    public void Valor_unico_entra_no_TCV_e_nao_no_MRR()
    {
        var summary = OpportunityCommercialMetrics.Summarize([Setup()], null);

        Assert.Equal(15000m, summary.OneTimeTotal);
        Assert.Equal(0m, summary.Mrr);
        Assert.Equal(0m, summary.Arr);
        Assert.Equal(15000m, summary.Tcv);
        Assert.Equal("BRL", summary.Currency);
    }

    [Fact]
    public void Setup_mais_mensalidade_somam_no_TCV_com_a_recorrencia_completa()
    {
        var summary = OpportunityCommercialMetrics.Summarize([Setup(), Monthly()], null);

        Assert.Equal(15000m, summary.OneTimeTotal);
        Assert.Equal(3000m, summary.Mrr);
        Assert.Equal(36000m, summary.Arr);
        Assert.Equal(51000m, summary.Tcv);
        Assert.False(summary.IsTcvIndeterminate);
    }

    [Fact]
    public void ARR_nao_e_TCV()
    {
        var summary = OpportunityCommercialMetrics.Summarize([Monthly(cycles: 6)], null);

        Assert.Equal(3000m, summary.Mrr);
        Assert.Equal(36000m, summary.Arr);
        Assert.Equal(18000m, summary.Tcv);
    }

    [Theory]
    [InlineData(OpportunityTermFrequency.Monthly, null, 3000, 3000)]
    [InlineData(OpportunityTermFrequency.Quarterly, null, 3000, 1000)]
    [InlineData(OpportunityTermFrequency.SemiAnnual, null, 3000, 500)]
    [InlineData(OpportunityTermFrequency.Annual, null, 12000, 1000)]
    [InlineData(OpportunityTermFrequency.Custom, 2, 2000, 1000)]
    [InlineData(OpportunityTermFrequency.Custom, 18, 18000, 1000)]
    public void MRR_normaliza_qualquer_frequencia_para_o_mes(
        OpportunityTermFrequency frequency,
        int? intervalMonths,
        decimal amount,
        decimal expectedMrr)
    {
        var term = OpportunityTerm.Recurring(
            Deal, "Recorrente", amount, frequency, intervalMonths, cycleCount: 4);

        var summary = OpportunityCommercialMetrics.Summarize([term], null);

        Assert.Equal(expectedMrr, summary.Mrr);
        Assert.Equal(decimal.Round(expectedMrr * 12m, 2), summary.Arr);
    }

    [Fact]
    public void Contrato_indeterminado_nao_inventa_TCV()
    {
        var summary = OpportunityCommercialMetrics.Summarize([Setup(), Monthly(cycles: null, indefinite: true)], 0.5m);

        Assert.Null(summary.Tcv);
        Assert.True(summary.IsTcvIndeterminate);
        Assert.Null(summary.WeightedTcv);

        Assert.Equal(3000m, summary.Mrr);
        Assert.Equal(36000m, summary.Arr);
        Assert.Equal(1500m, summary.WeightedMrr);
        Assert.Equal(7500m, summary.WeightedOneTime);
    }

    [Theory]
    [InlineData("2026-01-01", "2026-12-31", OpportunityTermFrequency.Monthly, null, 36000)]
    [InlineData("2026-01-01", "2026-06-30", OpportunityTermFrequency.Monthly, null, 18000)]
    [InlineData("2026-01-01", "2026-12-31", OpportunityTermFrequency.Quarterly, null, 12000)]
    [InlineData("2026-01-01", "2026-01-15", OpportunityTermFrequency.Monthly, null, 3000)]
    public void Duracao_por_datas_conta_as_cobrancas_das_duas_pontas(
        string start,
        string end,
        OpportunityTermFrequency frequency,
        int? intervalMonths,
        decimal expectedTcv)
    {
        var term = OpportunityTerm.Recurring(
            Deal,
            "Mensalidade",
            3000m,
            frequency,
            intervalMonths,
            startDate: DateOnly.Parse(start),
            endDate: DateOnly.Parse(end));

        var summary = OpportunityCommercialMetrics.Summarize([term], null);

        Assert.Equal(expectedTcv, summary.Tcv);
    }

    [Fact]
    public void Fim_sem_inicio_deixa_o_TCV_indeterminado()
    {
        var term = OpportunityTerm.Recurring(
            Deal, "Mensalidade", 3000m, OpportunityTermFrequency.Monthly,
            endDate: new DateOnly(2026, 12, 31));

        var summary = OpportunityCommercialMetrics.Summarize([term], null);

        Assert.Null(summary.Tcv);
        Assert.True(summary.IsTcvIndeterminate);
    }

    [Fact]
    public void Termo_sem_cobranca_nao_entra_em_metrica_financeira_mas_aparece_no_resumo()
    {
        var pilot = OpportunityTerm.NonFinancial(
            Deal, "Piloto", OpportunityTermCounterpart.Pilot, "60 dias sem cobrança.");

        var summary = OpportunityCommercialMetrics.Summarize([Setup(), pilot], null);

        Assert.Equal(15000m, summary.Tcv);
        Assert.Equal(1, summary.NonFinancialTermCount);
    }

    [Fact]
    public void Sem_probabilidade_nao_ha_ponderacao()
    {
        var summary = OpportunityCommercialMetrics.Summarize([Setup(), Monthly()], null);

        Assert.Null(summary.WeightedOneTime);
        Assert.Null(summary.WeightedMrr);
        Assert.Null(summary.WeightedTcv);
    }

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(0.25, 12750)]
    [InlineData(0.6, 30600)]
    [InlineData(1.0, 51000)]
    public void Ponderacao_usa_a_probabilidade_da_oportunidade(double probability, decimal expected)
    {
        var summary = OpportunityCommercialMetrics.Summarize([Setup(), Monthly()], (decimal)probability);

        Assert.Equal(expected, summary.WeightedTcv);
    }

    [Theory]
    [InlineData(-0.5)]
    [InlineData(1.5)]
    public void Probabilidade_fora_da_faixa_nao_pondera(double probability)
    {
        var summary = OpportunityCommercialMetrics.Summarize([Setup()], (decimal)probability);

        Assert.Null(summary.WeightedTcv);
    }

    [Fact]
    public void Moedas_diferentes_nao_somam()
    {
        var summary = OpportunityCommercialMetrics.Summarize(
            [Setup(currency: "BRL"), Setup(10000m, "USD")], 0.5m);

        Assert.True(summary.HasMixedCurrency);
        Assert.Null(summary.Currency);
        Assert.Null(summary.Tcv);
        Assert.Null(summary.WeightedTcv);
    }

    [Fact]
    public void Arredondamento_e_deterministico_em_duas_casas()
    {
        var term = OpportunityTerm.Recurring(
            Deal, "Trimestral", 1000m, OpportunityTermFrequency.Quarterly, cycleCount: 4);

        var summary = OpportunityCommercialMetrics.Summarize([term], 0.5m);

        Assert.Equal(333.33m, summary.Mrr);
        Assert.Equal(3999.96m, summary.Arr);
        Assert.Equal(4000m, summary.Tcv);
        Assert.Equal(2000m, summary.WeightedTcv);
    }

    [Fact]
    public void Oportunidades_legadas_reconciliadas_produzem_os_valores_esperados()
    {
        var legacyOneTime = OpportunityTerm.OneTime(Deal, "Valor do negócio (legado)", 15000m);
        var legacyMonthly = OpportunityTerm.Recurring(
            Deal, "Recorrência (legado)", 3000m, OpportunityTermFrequency.Monthly, isIndefinite: true);

        var oneTime = OpportunityCommercialMetrics.Summarize([legacyOneTime], 0.5m);
        Assert.Equal(15000m, oneTime.Tcv);
        Assert.Equal(0m, oneTime.Mrr);
        Assert.Equal(7500m, oneTime.WeightedTcv);
        Assert.False(oneTime.IsTcvIndeterminate);

        var monthly = OpportunityCommercialMetrics.Summarize([legacyMonthly], 0.5m);
        Assert.Equal(3000m, monthly.Mrr);
        Assert.Equal(36000m, monthly.Arr);
        Assert.Null(monthly.Tcv);
        Assert.True(monthly.IsTcvIndeterminate);
        Assert.Equal(1500m, monthly.WeightedMrr);
    }
}
