using BeTre.Leads.Domain.Communication;

namespace BeTre.Leads.Tests.Communication;

public sealed class CommunicationGateTests
{
    private const CommunicationPurpose Comercial = CommunicationPurpose.CommercialRelationship;
    private const CommunicationPurpose Transacional = CommunicationPurpose.Transactional;

    [Fact]
    public void Ausencia_de_resposta_nao_vira_consentimento()
    {

        var decision = CommunicationGate.CanSend(null, CommunicationState.Unknown, Comercial);

        Assert.False(decision.Allowed);
        Assert.Equal(CommunicationDenialReason.NoConsent, decision.Reason);
    }

    [Fact]
    public void Com_opt_in_a_comunicacao_comercial_sai()
    {
        Assert.True(CommunicationGate.CanSend(null, CommunicationState.OptIn, Comercial).Allowed);
    }

    [Fact]
    public void Opt_out_impede_a_comunicacao_comercial()
    {
        var decision = CommunicationGate.CanSend(null, CommunicationState.OptOut, Comercial);

        Assert.False(decision.Allowed);
        Assert.Equal(CommunicationDenialReason.OptedOut, decision.Reason);
    }

    [Fact]
    public void O_transacional_sai_sem_opt_in()
    {

        Assert.True(CommunicationGate.CanSend(null, CommunicationState.Unknown, Transacional).Allowed);
    }

    [Fact]
    public void Opt_out_comercial_nao_impede_a_proposta_que_a_pessoa_pediu()
    {

        var comercial = CommunicationGate.CanSend(null, CommunicationState.OptOut, Comercial);
        var transacional = CommunicationGate.CanSend(null, CommunicationState.Unknown, Transacional);

        Assert.False(comercial.Allowed);
        Assert.True(transacional.Allowed);
    }

    [Fact]
    public void Opt_out_transacional_explicito_e_respeitado()
    {

        var decision = CommunicationGate.CanSend(null, CommunicationState.OptOut, Transacional);

        Assert.False(decision.Allowed);
        Assert.Equal(CommunicationDenialReason.OptedOut, decision.Reason);
    }

    [Fact]
    public void Bloqueio_impede_tudo_inclusive_o_transacional()
    {

        var comercial = CommunicationGate.CanSend(null, CommunicationState.Blocked, Comercial);
        var transacional = CommunicationGate.CanSend(null, CommunicationState.Blocked, Transacional);

        Assert.False(comercial.Allowed);
        Assert.False(transacional.Allowed);
        Assert.Equal(CommunicationDenialReason.Blocked, transacional.Reason);
    }

    [Fact]
    public void Bloqueio_de_canal_vence_o_opt_in_de_finalidade()
    {

        var decision = CommunicationGate.CanSend(
            CommunicationState.Blocked, CommunicationState.OptIn, Comercial);

        Assert.False(decision.Allowed);
        Assert.Equal(CommunicationDenialReason.ChannelBlocked, decision.Reason);
    }

    [Fact]
    public void Opt_out_de_canal_alcanca_toda_finalidade_comercial()
    {

        var decision = CommunicationGate.CanSend(
            CommunicationState.OptOut, CommunicationState.OptIn, Comercial);

        Assert.False(decision.Allowed);
        Assert.Equal(CommunicationDenialReason.OptedOut, decision.Reason);
    }

    [Fact]
    public void Opt_out_de_canal_nao_impede_o_transacional()
    {

        Assert.True(CommunicationGate.CanSend(
            CommunicationState.OptOut, CommunicationState.Unknown, Transacional).Allowed);
    }

    [Theory]
    [InlineData(CommunicationState.Unknown, false)]
    [InlineData(CommunicationState.OptIn, true)]
    [InlineData(CommunicationState.OptOut, false)]
    [InlineData(CommunicationState.Blocked, false)]
    public void A_tabela_verdade_do_comercial(CommunicationState state, bool allowed)
    {
        Assert.Equal(allowed, CommunicationGate.CanSend(null, state, Comercial).Allowed);
    }

    [Theory]
    [InlineData(CommunicationState.Unknown, true)]
    [InlineData(CommunicationState.OptIn, true)]
    [InlineData(CommunicationState.OptOut, false)]
    [InlineData(CommunicationState.Blocked, false)]
    public void A_tabela_verdade_do_transacional(CommunicationState state, bool allowed)
    {
        Assert.Equal(allowed, CommunicationGate.CanSend(null, state, Transacional).Allowed);
    }

    [Fact]
    public void A_negativa_diz_por_que()
    {

        Assert.Equal(
            CommunicationDenialReason.NoConsent,
            CommunicationGate.CanSend(null, CommunicationState.Unknown, Comercial).Reason);

        Assert.Equal(
            CommunicationDenialReason.None,
            CommunicationGate.CanSend(null, CommunicationState.OptIn, Comercial).Reason);
    }
}
