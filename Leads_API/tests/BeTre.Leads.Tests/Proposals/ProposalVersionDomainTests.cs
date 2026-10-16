using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Tests.Proposals;

public sealed class ProposalVersionDomainTests
{
    private static Proposal Draft(int version = 1, decimal unitPrice = 1000m) =>
        Proposal.Create(
            Guid.NewGuid(),
            version,
            validUntil: new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
            notes: "Escopo da rodada",
            currency: "BRL",
            markupPercent: 20m,
            discountAmount: 0m,
            discountDescription: null,
            adjustmentAmount: 0m,
            adjustmentDescription: null,
            showItemUnitPrices: true,
            showItemTotals: true,
            showMarkup: false,
            showInternalCosts: false,
            items: [ProposalItem.Create(null, "Descoberta", "Entrevistas", 1m, unitPrice)],
            sections: [ProposalSection.Create("Condições", "Pagamento em 30 dias", 1)]);

    private static Proposal Sent(int version = 1)
    {
        var proposal = Draft(version);
        proposal.Send();
        return proposal;
    }

    [Fact]
    public void Proposta_enviada_nao_aceita_alteracao_de_conteudo()
    {
        var proposal = Sent();

        Assert.Throws<DomainException>(() => proposal.UpdateDraft(
            null, "Outro escopo", "BRL", 50m, 0m, null, 0m, null,
            true, true, false, false,
            [ProposalItem.Create(null, "Outra coisa", null, 1m, 9999m)]));
    }

    [Fact]
    public void Versao_nova_nasce_rascunho_e_preserva_a_anterior()
    {
        var v1 = Sent();
        var precoOriginal = v1.FinalPrice;

        var v2 = Proposal.CreateRevision(v1, 2, "Cliente pediu escopo menor");

        Assert.Equal(ProposalStatus.Draft, v2.Status);
        Assert.Equal(2, v2.Version);
        Assert.Equal(v1.OpportunityId, v2.OpportunityId);

        Assert.Equal(ProposalStatus.Sent, v1.Status);
        Assert.Equal(precoOriginal, v1.FinalPrice);
        Assert.NotNull(v1.SentAt);
    }

    [Fact]
    public void Versao_nova_registra_de_onde_veio_e_por_que()
    {
        var v1 = Sent();

        var v2 = Proposal.CreateRevision(v1, 2, "  Renegociação de prazo  ");

        Assert.Equal(v1.Id, v2.DerivedFromProposalId);
        Assert.Equal("Renegociação de prazo", v2.RevisionReason);

        Assert.Null(v1.DerivedFromProposalId);
        Assert.Null(v1.RevisionReason);
    }

    [Fact]
    public void Versao_nova_copia_o_conteudo_sem_compartilhar_as_linhas()
    {
        var v1 = Sent();
        var v2 = Proposal.CreateRevision(v1, 2, "Ajuste de escopo");

        Assert.Equal(v1.Items.Count, v2.Items.Count);
        Assert.Equal(v1.Sections.Count, v2.Sections.Count);
        Assert.Equal(v1.FinalPrice, v2.FinalPrice);

        Assert.Empty(v2.Items.Select(item => item.Id).Intersect(v1.Items.Select(item => item.Id)));
        Assert.Empty(
            v2.Sections.Select(section => section.Id).Intersect(v1.Sections.Select(section => section.Id)));
    }

    [Fact]
    public void Versao_nova_preserva_a_ordem_dos_itens()
    {
        var opportunityId = Guid.NewGuid();
        var v1 = Proposal.Create(
            opportunityId, 1, null, null, "BRL", 0m, 0m, null, 0m, null, true, true, false, false,
            items:
            [
                ProposalItem.Create(null, "Primeiro", null, 1m, 100m),
                ProposalItem.Create(null, "Segundo", null, 1m, 200m),
                ProposalItem.Create(null, "Terceiro", null, 1m, 300m),
            ]);
        v1.Send();

        var v2 = Proposal.CreateRevision(v1, 2, "Nova rodada");

        Assert.Equal(
            new[] { "Primeiro", "Segundo", "Terceiro" },
            v2.Items.OrderBy(item => item.SortOrder).Select(item => item.Title).ToArray());
    }

    [Fact]
    public void Rascunho_nao_origina_versao_nova()
    {

        var draft = Draft();

        var erro = Assert.Throws<DomainException>(() => Proposal.CreateRevision(draft, 2, "Motivo"));
        Assert.Contains("ja apresentada ao cliente", erro.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Versao_nova_exige_motivo(string reason)
    {
        var v1 = Sent();

        Assert.Throws<DomainException>(() => Proposal.CreateRevision(v1, 2, reason));
    }

    [Fact]
    public void Proposta_recusada_origina_versao_nova()
    {

        var v1 = Sent();
        v1.Reject("Preço acima do orçamento", DateTime.UtcNow);

        var v2 = Proposal.CreateRevision(v1, 2, "Proposta revisada após recusa");

        Assert.Equal(ProposalStatus.Draft, v2.Status);
        Assert.Equal(ProposalStatus.Rejected, v1.Status);
        Assert.Equal("Preço acima do orçamento", v1.RejectedReason);
    }

    [Fact]
    public void Proposta_aceita_nao_origina_versao_nova()
    {

        var v1 = Sent();
        v1.Accept(DateTime.UtcNow);

        Assert.Throws<DomainException>(() => Proposal.CreateRevision(v1, 2, "Mudança"));
    }

    [Fact]
    public void Versao_precisa_ser_maior_que_zero()
    {
        var v1 = Sent();

        Assert.Throws<DomainException>(() => Proposal.CreateRevision(v1, 0, "Motivo"));
    }

    [Fact]
    public void O_total_do_item_fecha_com_o_documento()
    {

        var proposal = Proposal.Create(
            Guid.NewGuid(), 1, null, null, "BRL", 0m, 0m, null, 0m, null, true, true, false, false,
            items:
            [
                ProposalItem.Create(null, "A", null, 1.35m, 33.33m),
                ProposalItem.Create(null, "B", null, 2.45m, 33.33m),
            ]);

        Assert.Equal(proposal.Items.Sum(item => item.Total), proposal.TotalCost);
    }
}
