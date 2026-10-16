using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Tests.Proposals;

public sealed class ProposalExpiryDomainTests
{
    private static readonly DateTime Hoje = new(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);

    private static Proposal Sent(DateTime? validUntil)
    {
        var proposal = Proposal.Create(
            Guid.NewGuid(),
            1,
            validUntil,
            notes: null,
            currency: "BRL",
            markupPercent: 0m,
            discountAmount: 0m,
            discountDescription: null,
            adjustmentAmount: 0m,
            adjustmentDescription: null,
            showItemUnitPrices: true,
            showItemTotals: true,
            showMarkup: false,
            showInternalCosts: false,
            items: [ProposalItem.Create(null, "Pacote", null, 1m, 1000m)],
            sections: null);
        proposal.Send();
        return proposal;
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void Vence_quando_a_data_passa(int diasAteAValidade, bool vencida)
    {
        var proposal = Sent(Hoje.AddDays(diasAteAValidade));

        Assert.Equal(vencida, proposal.IsExpired(Hoje));
        Assert.Equal(
            vencida ? ProposalStatus.Expired : ProposalStatus.Sent,
            proposal.EffectiveStatus(Hoje));
    }

    [Fact]
    public void Proposta_sem_validade_nao_vence()
    {

        var proposal = Sent(validUntil: null);

        Assert.False(proposal.IsExpired(Hoje.AddYears(5)));
        Assert.Equal(ProposalStatus.Sent, proposal.EffectiveStatus(Hoje.AddYears(5)));
    }

    [Fact]
    public void Rascunho_nao_vence()
    {

        var proposal = Proposal.Create(
            Guid.NewGuid(), 1, Hoje.AddDays(-30), null, "BRL", 0m, 0m, null, 0m, null,
            true, true, false, false,
            items: [ProposalItem.Create(null, "Pacote", null, 1m, 100m)],
            sections: null);

        Assert.False(proposal.IsExpired(Hoje));
        Assert.Equal(ProposalStatus.Draft, proposal.EffectiveStatus(Hoje));
    }

    [Fact]
    public void Decisao_tomada_dentro_do_prazo_nao_vence_depois()
    {

        var proposal = Sent(Hoje.AddDays(5));
        proposal.Accept(Hoje);

        Assert.False(proposal.IsExpired(Hoje.AddDays(60)));
        Assert.Equal(ProposalStatus.Accepted, proposal.EffectiveStatus(Hoje.AddDays(60)));
    }

    [Fact]
    public void Proposta_vencida_nao_e_aceita()
    {
        var proposal = Sent(Hoje.AddDays(-1));

        var erro = Assert.Throws<DomainException>(() => proposal.Accept(Hoje));

        Assert.Contains("venceu", erro.Message);
        Assert.Equal(ProposalStatus.Sent, proposal.Status);
        Assert.Null(proposal.AcceptedAt);
    }

    [Fact]
    public void Proposta_vencida_nao_e_recusada()
    {
        var proposal = Sent(Hoje.AddDays(-1));

        Assert.Throws<DomainException>(() => proposal.Reject("Fora do orcamento", Hoje));

        Assert.Equal(ProposalStatus.Sent, proposal.Status);
        Assert.Null(proposal.RejectedReason);
    }

    [Fact]
    public void A_mensagem_diz_a_data_e_a_saida()
    {

        var proposal = Sent(new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc));

        var erro = Assert.Throws<DomainException>(() => proposal.Accept(Hoje));

        Assert.Contains("10/03/2026", erro.Message);
        Assert.Contains("versao seguinte", erro.Message);
    }

    [Fact]
    public void Proposta_vencida_origina_versao_nova()
    {

        var proposal = Sent(Hoje.AddDays(-10));

        var v2 = Proposal.CreateRevision(proposal, 2, "Validade vencida");

        Assert.Equal(ProposalStatus.Draft, v2.Status);
        Assert.Equal(2, v2.Version);
        Assert.Equal(proposal.Id, v2.DerivedFromProposalId);
    }
}
