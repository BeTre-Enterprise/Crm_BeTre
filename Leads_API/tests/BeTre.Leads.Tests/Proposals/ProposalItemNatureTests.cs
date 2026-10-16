using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Tests.Proposals;

public sealed class ProposalItemNatureTests
{
    private static Proposal ProposalWith(params ProposalItem[] items) =>
        Proposal.Create(
            Guid.NewGuid(), 1, null, null, "BRL", 0m, 0m, null, 0m, null,
            true, true, false, false, items);

    [Fact]
    public void Setup_mensalidade_e_piloto_sem_cobranca_cabem_na_mesma_versao()
    {

        var proposal = ProposalWith(
            ProposalItem.Create(null, "Setup e implantação", null, 1m, 12000m),
            ProposalItem.CreateRecurring(
                null, "Sustentação mensal", null, 1m, 3000m,
                OpportunityRevenueRecurrence.Monthly, 1, new DateTime(2026, 9, 1), null, 12),
            ProposalItem.CreateNonFinancial(
                "Piloto do módulo de relatórios",
                "Três meses de uso liberado em troca do case publicado",
                NonFinancialConsideration.Case));

        Assert.Equal(3, proposal.Items.Count);

        Assert.Equal(15000m, proposal.TotalCost);
    }

    [Fact]
    public void Contrapartida_nao_financeira_nao_exige_valor_ficticio()
    {
        var item = ProposalItem.CreateNonFinancial(
            "Workshop de descoberta",
            "Sessão gratuita em troca de indicação para duas empresas do grupo",
            NonFinancialConsideration.Referral);

        Assert.Equal(ProposalItemNature.NonFinancial, item.Nature);
        Assert.Equal(0m, item.Quantity);
        Assert.Equal(0m, item.UnitPrice);
        Assert.Equal(0m, item.Total);
        Assert.False(item.IsFinancial);
        Assert.Equal(NonFinancialConsideration.Referral, item.Consideration);
    }

    [Fact]
    public void Item_sem_cobranca_nao_entra_no_total_como_venda_de_zero()
    {
        var comContrapartida = ProposalWith(
            ProposalItem.Create(null, "Implantação", null, 1m, 5000m),
            ProposalItem.CreateNonFinancial("Piloto", "Em troca de depoimento", NonFinancialConsideration.Testimonial));

        var soFinanceiro = ProposalWith(ProposalItem.Create(null, "Implantação", null, 1m, 5000m));

        Assert.Equal(soFinanceiro.TotalCost, comContrapartida.TotalCost);
        Assert.Equal(soFinanceiro.FinalPrice, comContrapartida.FinalPrice);
    }

    [Fact]
    public void Item_sem_cobranca_exige_descrever_a_contrapartida()
    {

        var erro = Assert.Throws<DomainException>(() =>
            ProposalItem.CreateNonFinancial("Piloto", null, NonFinancialConsideration.Case));

        Assert.Contains("contrapartida", erro.Message);
    }

    [Theory]
    [InlineData(12, null)]
    [InlineData(null, "2027-09-01")]
    [InlineData(null, null)]
    public void Recorrente_declara_o_fim_de_uma_forma_so_ou_de_nenhuma(int? cycles, string? endAt)
    {
        var item = ProposalItem.CreateRecurring(
            null, "Licença", null, 1m, 500m,
            OpportunityRevenueRecurrence.Monthly, 1,
            new DateTime(2026, 9, 1),
            endAt is null ? null : DateTime.Parse(endAt),
            cycles);

        Assert.Equal(ProposalItemNature.Recurring, item.Nature);

        Assert.Equal(cycles is null && endAt is null, item.IsIndefinite);
    }

    [Fact]
    public void Recorrente_nao_aceita_data_e_contagem_de_ciclos_juntas()
    {

        var erro = Assert.Throws<DomainException>(() => ProposalItem.CreateRecurring(
            null, "Licença", null, 1m, 500m,
            OpportunityRevenueRecurrence.Monthly, 1,
            new DateTime(2026, 9, 1), new DateTime(2027, 9, 1), 12));

        Assert.Contains("nao os dois", erro.Message);
    }

    [Fact]
    public void Recorrente_nao_aceita_frequencia_de_cobranca_unica()
    {
        var erro = Assert.Throws<DomainException>(() => ProposalItem.CreateRecurring(
            null, "Licença", null, 1m, 500m,
            OpportunityRevenueRecurrence.OneTime, 1, null, null, null));

        Assert.Contains("frequencia que se repita", erro.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Intervalo_da_recorrencia_e_pelo_menos_um(int interval)
    {
        Assert.Throws<DomainException>(() => ProposalItem.CreateRecurring(
            null, "Licença", null, 1m, 500m,
            OpportunityRevenueRecurrence.Monthly, interval, null, null, null));
    }

    [Fact]
    public void Recorrente_nao_termina_antes_de_comecar()
    {
        Assert.Throws<DomainException>(() => ProposalItem.CreateRecurring(
            null, "Licença", null, 1m, 500m,
            OpportunityRevenueRecurrence.Monthly, 1,
            new DateTime(2027, 1, 1), new DateTime(2026, 1, 1), null));
    }

    [Fact]
    public void O_snapshot_do_catalogo_viaja_com_o_item()
    {

        var item = ProposalItem.Create(
            Guid.NewGuid(), "Desenvolvimento", null, 10m, 200m,
            serviceCatalogCode: "DEV-001",
            serviceCatalogName: "Desenvolvimento sob medida");

        Assert.Equal("DEV-001", item.ServiceCatalogCode);
        Assert.Equal("Desenvolvimento sob medida", item.ServiceCatalogName);
    }

    [Fact]
    public void A_versao_nova_preserva_a_natureza_de_cada_item()
    {

        var v1 = ProposalWith(
            ProposalItem.Create(null, "Setup", null, 1m, 10000m),
            ProposalItem.CreateRecurring(
                null, "Mensalidade", null, 1m, 2000m,
                OpportunityRevenueRecurrence.Monthly, 1, null, null, 12),
            ProposalItem.CreateNonFinancial("Piloto", "Em troca de case", NonFinancialConsideration.Case));
        v1.Send();

        var v2 = Proposal.CreateRevision(v1, 2, "Nova rodada");

        var naturezas = v2.Items.OrderBy(item => item.SortOrder).Select(item => item.Nature).ToArray();
        Assert.Equal(
            new[] { ProposalItemNature.OneTime, ProposalItemNature.Recurring, ProposalItemNature.NonFinancial },
            naturezas);

        var recorrente = v2.Items.Single(item => item.Nature == ProposalItemNature.Recurring);
        Assert.Equal(OpportunityRevenueRecurrence.Monthly, recorrente.RecurrenceFrequency);
        Assert.Equal(12, recorrente.RecurrenceCycleCount);

        var semCobranca = v2.Items.Single(item => item.Nature == ProposalItemNature.NonFinancial);
        Assert.Equal(NonFinancialConsideration.Case, semCobranca.Consideration);

        Assert.Equal(v1.TotalCost, v2.TotalCost);
    }

    [Fact]
    public void Item_unico_continua_sendo_o_padrao()
    {

        var item = ProposalItem.Create(null, "Consultoria", null, 2m, 1500m);

        Assert.Equal(ProposalItemNature.OneTime, item.Nature);
        Assert.True(item.IsFinancial);
        Assert.False(item.IsIndefinite);
        Assert.Equal(3000m, item.Total);
    }
}
