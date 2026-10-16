using BeTre.Leads.Domain.CommercialAgreements;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Opportunities.Stakeholders;
using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Tests.Proposals;

public sealed class CommercialAgreementDomainTests
{
    private static readonly DateTime Hoje = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    private static Proposal Accepted(
        IEnumerable<ProposalItem>? items = null,
        decimal markupPercent = 20m)
    {
        var proposal = Proposal.Create(
            Guid.NewGuid(), 1, Hoje.AddDays(30), "Condições da rodada", "BRL",
            markupPercent, 0m, null, 0m, null, true, true, false, false,
            items: items ?? [ProposalItem.Create(null, "Implantação", null, 2m, 500m)],
            sections: null);

        proposal.Send();
        proposal.Accept(Hoje);
        return proposal;
    }

    private static CommercialAgreement Agreement(
        Proposal proposal,
        IEnumerable<CommercialAgreementParty>? parties = null) =>
        CommercialAgreement.FromAcceptedProposal(
            proposal,
            proposal.Id,
            Guid.NewGuid(),
            "Cliente Exemplo Ltda",
            Guid.NewGuid(),
            "Fulano Responsável",
            CommercialAgreementAcceptanceMethod.RecordedInternally,
            acceptanceContext: null,
            parties ?? []);

    [Fact]
    public void So_proposta_aceita_origina_acordo()
    {

        var draft = Proposal.Create(
            Guid.NewGuid(), 1, null, null, "BRL", 0m, 0m, null, 0m, null, true, true, false, false,
            items: [ProposalItem.Create(null, "Item", null, 1m, 100m)],
            sections: null);

        Assert.Throws<DomainException>(() => Agreement(draft));
    }

    [Fact]
    public void O_acordo_copia_os_valores_da_versao_aceita()
    {
        var proposal = Accepted();

        var agreement = Agreement(proposal);

        Assert.Equal(proposal.Id, agreement.ProposalId);
        Assert.Equal(proposal.Version, agreement.VersionNumber);
        Assert.Equal(proposal.FinalPrice, agreement.FinalPrice);
        Assert.Equal(proposal.GrossPrice, agreement.GrossPrice);
        Assert.Equal(proposal.MarkupPercent, agreement.MarkupPercent);
        Assert.Equal(Hoje, agreement.AcceptedAt);
        Assert.Single(agreement.Items);
    }

    [Fact]
    public void O_acordo_nao_expoe_nenhum_caminho_de_alteracao_de_termo()
    {

        var writable = typeof(CommercialAgreement)
            .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Where(method => !method.IsSpecialName && method.DeclaringType == typeof(CommercialAgreement))
            .Select(method => method.Name)
            .ToList();

        Assert.Equal(["AttachLegalDocument"], writable);
    }

    [Fact]
    public void A_ordem_dos_itens_aceitos_e_preservada()
    {
        var proposal = Accepted([
            ProposalItem.Create(null, "Primeiro", null, 1m, 100m),
            ProposalItem.Create(null, "Segundo", null, 1m, 200m),
            ProposalItem.Create(null, "Terceiro", null, 1m, 300m)
        ]);

        var agreement = Agreement(proposal);

        Assert.Equal(
            ["Primeiro", "Segundo", "Terceiro"],
            agreement.Items.OrderBy(x => x.SortOrder).Select(x => x.Title));
    }

    [Fact]
    public void Termos_mistos_ficam_separados_no_acordo()
    {

        var proposal = Accepted(markupPercent: 0m, items: [
            ProposalItem.Create(null, "Setup", null, 1m, 3000m),
            ProposalItem.CreateRecurring(
                null, "Sustentação", null, 1m, 900m,
                OpportunityRevenueRecurrence.Monthly, 1, null, null, null),
            ProposalItem.CreateNonFinancial(
                "Piloto", "Acompanhamento por 60 dias", NonFinancialConsideration.Case)
        ]);

        var agreement = Agreement(proposal);

        Assert.Equal(3000m, agreement.OneTimeTotal);
        Assert.Equal(900m, agreement.RecurringTotalPerCycle);
        Assert.Equal(3900m, agreement.FinalPrice);

        var naoFinanceiro = agreement.Items.Single(x => x.Nature == ProposalItemNature.NonFinancial);
        Assert.Equal(0m, naoFinanceiro.Total);
        Assert.False(naoFinanceiro.IsFinancial);
        Assert.Equal(NonFinancialConsideration.Case, naoFinanceiro.Consideration);
    }

    [Fact]
    public void Os_envolvidos_entram_com_o_nome_copiado()
    {

        var contactId = Guid.NewGuid();
        var agreement = Agreement(Accepted(), [
            CommercialAgreementParty.Create(contactId, "Beltrano Decisor", OpportunityStakeholderRole.DecisionMaker, true)
        ]);

        var party = Assert.Single(agreement.Parties);
        Assert.Equal(contactId, party.ContactId);
        Assert.Equal("Beltrano Decisor", party.ContactName);
        Assert.True(party.IsPrimary);
    }

    [Fact]
    public void O_contrato_assinado_e_apontado_uma_vez()
    {
        var agreement = Agreement(Accepted());
        var attachmentId = Guid.NewGuid();

        agreement.AttachLegalDocument(attachmentId, Hoje);

        Assert.Equal(attachmentId, agreement.LegalDocumentAttachmentId);
        Assert.Equal(Hoje, agreement.LegalDocumentAttachedAt);

        agreement.AttachLegalDocument(attachmentId, Hoje.AddDays(1));
        Assert.Equal(Hoje, agreement.LegalDocumentAttachedAt);
    }

    [Fact]
    public void Trocar_o_contrato_anexado_e_recusado()
    {

        var agreement = Agreement(Accepted());
        agreement.AttachLegalDocument(Guid.NewGuid(), Hoje);

        var erro = Assert.Throws<DomainException>(
            () => agreement.AttachLegalDocument(Guid.NewGuid(), Hoje));

        Assert.Contains("versao seguinte", erro.Message);
    }
}
