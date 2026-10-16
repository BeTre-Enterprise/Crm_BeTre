using BeTre.Leads.Domain.Pricing;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Tests.Pricing;

public sealed class PricingCalculatorTableTests
{

    public static TheoryData<decimal, decimal?, decimal?, decimal?, decimal, decimal> Casos => new()
    {

        { 1000m, null, null, null, 1000m, 1000m },
        { 1000m, 0m, 0m, 0m, 1000m, 1000m },

        { 1000m, 20m, null, null, 1200m, 1200m },
        { 1000m, 100m, null, null, 2000m, 2000m },
        { 1000m, 1000m, null, null, 11000m, 11000m },

        { 1000m, 20m, 200m, null, 1200m, 1000m },
        { 1000m, 20m, null, 150m, 1200m, 1350m },
        { 1000m, 20m, 200m, 50m, 1200m, 1050m },

        { 1000m, 20m, null, -200m, 1200m, 1000m },

        { 1000m, 0m, 1000m, null, 1000m, 0m },

        { 100m, 33.33m, null, null, 133.33m, 133.33m },

        { 100.005m, 0m, null, null, 100.01m, 100.01m },
        { 10m, 12.5m, null, null, 11.25m, 11.25m },
    };

    [Theory]
    [MemberData(nameof(Casos))]
    public void A_cadeia_de_calculo_tem_um_resultado_so(
        decimal custo,
        decimal? markup,
        decimal? desconto,
        decimal? ajuste,
        decimal brutoEsperado,
        decimal finalEsperado)
    {
        var totais = PricingCalculator.Calculate(custo, markup, desconto, ajuste);

        Assert.Equal(brutoEsperado, totais.GrossPrice);
        Assert.Equal(finalEsperado, totais.FinalPrice);

        Assert.Equal(markup ?? 0m, totais.MarkupPercent);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1000.01)]
    [InlineData(10000)]
    public void Markup_fora_da_faixa_e_recusado_dizendo_a_unidade(decimal markup)
    {
        var erro = Assert.Throws<DomainException>(() => PricingCalculator.Calculate(1000m, markup, null, null));

        Assert.Contains("por cento", erro.Message);
    }

    [Fact]
    public void Desconto_maior_que_o_preco_e_recusado_mesmo_com_ajuste_compensando()
    {

        var erro = Assert.Throws<DomainException>(() =>
            PricingCalculator.Calculate(1000m, 0m, 1500m, 600m));

        Assert.Contains("maior que o preco bruto", erro.Message);
    }

    [Fact]
    public void Preco_final_negativo_e_recusado()
    {
        Assert.Throws<DomainException>(() => PricingCalculator.Calculate(1000m, 0m, 0m, -1500m));
    }

    [Fact]
    public void Custo_negativo_e_recusado()
    {
        Assert.Throws<DomainException>(() => PricingCalculator.Calculate(-1m, 0m, 0m, 0m));
    }

    [Theory]
    [InlineData(null, "BRL")]
    [InlineData("", "BRL")]
    [InlineData("  ", "BRL")]
    [InlineData("usd", "USD")]
    [InlineData(" eur ", "EUR")]
    public void Moeda_e_normalizada_para_o_codigo_iso(string? entrada, string esperado)
    {
        Assert.Equal(esperado, PricingCalculator.NormalizeCurrency(entrada));
    }

    [Theory]
    [InlineData("BRLX")]
    [InlineData("BR")]
    public void Moeda_fora_do_padrao_iso_e_recusada(string entrada)
    {
        Assert.Throws<DomainException>(() => PricingCalculator.NormalizeCurrency(entrada));
    }
}
