using BeTre.Leads.Domain.Opportunities.Terms;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Tests.Opportunities;

public sealed class OpportunityTermTests
{
    private static readonly Guid Deal = Guid.NewGuid();

    [Fact]
    public void Valor_unico_e_representavel()
    {
        var term = OpportunityTerm.OneTime(Deal, "Setup", 15000m);

        Assert.Equal(OpportunityTermNature.OneTime, term.Nature);
        Assert.Equal(15000m, term.Amount);
        Assert.Equal("BRL", term.Currency);
        Assert.Null(term.Frequency);
        Assert.Null(term.PeriodInMonths());
        Assert.False(term.IsIndefinite);
    }

    [Fact]
    public void Mensalidade_por_numero_de_ciclos_e_representavel()
    {
        var term = OpportunityTerm.Recurring(
            Deal,
            "Sustentação",
            3000m,
            OpportunityTermFrequency.Monthly,
            cycleCount: 12);

        Assert.Equal(OpportunityTermNature.Recurring, term.Nature);
        Assert.Equal(12, term.CycleCount);
        Assert.Equal(1, term.PeriodInMonths());
        Assert.Null(term.EndDate);
    }

    [Fact]
    public void Setup_mais_mensalidade_sao_dois_termos_do_mesmo_negocio()
    {
        var setup = OpportunityTerm.OneTime(Deal, "Setup", 15000m, sortOrder: 0);
        var monthly = OpportunityTerm.Recurring(
            Deal,
            "Mensalidade",
            3000m,
            OpportunityTermFrequency.Monthly,
            cycleCount: 12,
            sortOrder: 1);

        Assert.Equal(Deal, setup.OpportunityId);
        Assert.Equal(Deal, monthly.OpportunityId);
        Assert.NotEqual(setup.Nature, monthly.Nature);
    }

    [Fact]
    public void Prazo_indeterminado_e_representavel()
    {
        var term = OpportunityTerm.Recurring(
            Deal,
            "Assinatura",
            890m,
            OpportunityTermFrequency.Monthly,
            isIndefinite: true);

        Assert.True(term.IsIndefinite);
        Assert.Null(term.EndDate);
        Assert.Null(term.CycleCount);
    }

    [Fact]
    public void Piloto_sem_cobranca_nao_vira_valor_zero()
    {
        var term = OpportunityTerm.NonFinancial(
            Deal,
            "Piloto",
            OpportunityTermCounterpart.Pilot,
            "Prova de conceito de 60 dias sem cobrança.");

        Assert.Null(term.Amount);
        Assert.Null(term.Currency);
        Assert.Equal(OpportunityTermCounterpart.Pilot, term.Counterpart);
    }

    [Fact]
    public void Frequencia_personalizada_exige_o_intervalo_em_meses()
    {
        var term = OpportunityTerm.Recurring(
            Deal,
            "Bimestral",
            1200m,
            OpportunityTermFrequency.Custom,
            intervalMonths: 2,
            cycleCount: 6);

        Assert.Equal(2, term.PeriodInMonths());

        Assert.Throws<DomainException>(() => OpportunityTerm.Recurring(
            Deal,
            "Bimestral",
            1200m,
            OpportunityTermFrequency.Custom,
            cycleCount: 6));
    }

    [Fact]
    public void Frequencia_nomeada_nao_aceita_intervalo_proprio()
    {

        Assert.Throws<DomainException>(() => OpportunityTerm.Recurring(
            Deal,
            "Trimestral",
            1200m,
            OpportunityTermFrequency.Quarterly,
            intervalMonths: 2,
            cycleCount: 4));
    }

    [Fact]
    public void Recorrente_precisa_dizer_ate_quando()
    {
        Assert.Throws<DomainException>(() => OpportunityTerm.Recurring(
            Deal,
            "Mensalidade",
            3000m,
            OpportunityTermFrequency.Monthly));
    }

    [Fact]
    public void Duracao_por_data_e_por_ciclos_sao_excludentes()
    {
        Assert.Throws<DomainException>(() => OpportunityTerm.Recurring(
            Deal,
            "Mensalidade",
            3000m,
            OpportunityTermFrequency.Monthly,
            startDate: new DateOnly(2026, 1, 1),
            endDate: new DateOnly(2026, 12, 31),
            cycleCount: 12));
    }

    [Fact]
    public void Indeterminado_nao_convive_com_fim()
    {
        Assert.Throws<DomainException>(() => OpportunityTerm.Recurring(
            Deal,
            "Assinatura",
            890m,
            OpportunityTermFrequency.Monthly,
            endDate: new DateOnly(2026, 12, 31),
            isIndefinite: true));

        Assert.Throws<DomainException>(() => OpportunityTerm.Recurring(
            Deal,
            "Assinatura",
            890m,
            OpportunityTermFrequency.Monthly,
            cycleCount: 12,
            isIndefinite: true));
    }

    [Fact]
    public void Fim_antes_do_inicio_e_recusado()
    {
        Assert.Throws<DomainException>(() => OpportunityTerm.Recurring(
            Deal,
            "Mensalidade",
            3000m,
            OpportunityTermFrequency.Monthly,
            startDate: new DateOnly(2026, 6, 1),
            endDate: new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void Termo_financeiro_exige_valor_positivo()
    {
        Assert.Throws<DomainException>(() => OpportunityTerm.OneTime(Deal, "Setup", 0m));
        Assert.Throws<DomainException>(() => OpportunityTerm.OneTime(Deal, "Setup", -1m));
    }

    [Fact]
    public void Termo_sem_cobranca_exige_descricao_da_contrapartida()
    {
        Assert.Throws<DomainException>(() => OpportunityTerm.NonFinancial(
            Deal,
            "Permuta",
            OpportunityTermCounterpart.Barter,
            "   "));
    }

    [Fact]
    public void Moeda_invalida_e_recusada_e_a_valida_e_normalizada()
    {
        Assert.Throws<DomainException>(() => OpportunityTerm.OneTime(Deal, "Setup", 100m, "R$"));

        var term = OpportunityTerm.OneTime(Deal, "Setup", 100m, "usd");
        Assert.Equal("USD", term.Currency);
    }

    [Fact]
    public void Editar_troca_a_natureza_sem_deixar_campo_da_natureza_anterior()
    {
        var term = OpportunityTerm.Recurring(
            Deal,
            "Mensalidade",
            3000m,
            OpportunityTermFrequency.Monthly,
            cycleCount: 12);

        term.UpdateAsOneTime("Setup", 15000m, null, null, null, 0);

        Assert.Equal(OpportunityTermNature.OneTime, term.Nature);
        Assert.Null(term.Frequency);
        Assert.Null(term.CycleCount);
        Assert.False(term.IsIndefinite);
        Assert.NotNull(term.UpdatedAt);
    }

    [Fact]
    public void Virar_sem_cobranca_apaga_o_valor()
    {
        var term = OpportunityTerm.OneTime(Deal, "Setup", 15000m);

        term.UpdateAsNonFinancial(
            "Piloto",
            OpportunityTermCounterpart.Pilot,
            "Virou piloto sem cobrança.",
            null,
            null,
            0);

        Assert.Null(term.Amount);
        Assert.Null(term.Currency);
    }
}
