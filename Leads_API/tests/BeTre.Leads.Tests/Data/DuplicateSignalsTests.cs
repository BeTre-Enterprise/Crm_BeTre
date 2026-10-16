using BeTre.Leads.Domain.Deduplication;

namespace BeTre.Leads.Tests.Data;

public sealed class DuplicateSignalsTests
{
    [Fact]
    public void Sem_sinal_nao_ha_candidato()
    {
        Assert.Equal(DuplicateConfidence.None, DuplicateSignals.Assess([]));
        Assert.Equal(DuplicateAction.Proceed, DuplicateSignals.RecommendedAction(DuplicateConfidence.None));
    }

    [Theory]
    [InlineData("cnpj")]
    [InlineData("email_company")]
    public void Identidade_forte_decide_sozinha(string signal)
    {

        Assert.Equal(DuplicateConfidence.Exact, DuplicateSignals.Assess([signal]));
        Assert.Equal(DuplicateAction.Block, DuplicateSignals.RecommendedAction(DuplicateConfidence.Exact));
    }

    [Fact]
    public void Identidade_forte_decide_mesmo_acompanhada_de_sinais_fracos()
    {
        Assert.Equal(DuplicateConfidence.Exact, DuplicateSignals.Assess(["name", "cnpj"]));
    }

    [Fact]
    public void Nome_sozinho_e_o_sinal_mais_fraco_que_existe()
    {

        Assert.Equal(DuplicateConfidence.Low, DuplicateSignals.Assess(["name"]));
        Assert.Equal(DuplicateAction.Proceed, DuplicateSignals.RecommendedAction(DuplicateConfidence.Low));
    }

    [Fact]
    public void Evidencias_medias_somam_em_vez_de_competir()
    {

        var single = DuplicateSignals.Assess(["phone"]);
        var several = DuplicateSignals.Assess(["phone", "name_company", "domain"]);

        Assert.Equal(DuplicateConfidence.Medium, single);
        Assert.Equal(DuplicateConfidence.High, several);
    }

    [Fact]
    public void Evidencia_nunca_bloqueia()
    {

        foreach (var confidence in new[] { DuplicateConfidence.Low, DuplicateConfidence.Medium, DuplicateConfidence.High })
            Assert.NotEqual(DuplicateAction.Block, DuplicateSignals.RecommendedAction(confidence));
    }

    [Fact]
    public void Sinal_desconhecido_vale_pouco_mas_aparece()
    {

        var signal = DuplicateSignals.For("assinatura-de-email");

        Assert.Equal(DuplicateSignal.UnknownWeight, signal.Weight);
        Assert.False(signal.IsStrong);
        Assert.Equal(DuplicateConfidence.Low, DuplicateSignals.Assess(["assinatura-de-email"]));
    }

    [Fact]
    public void So_documento_e_chave_unica_sao_identidade_forte()
    {

        var strong = DuplicateSignals.KnownNames
            .Where(name => DuplicateSignals.For(name).IsStrong)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(new[] { "cnpj", "email_company" }, strong);
    }

    [Fact]
    public void Email_de_lead_alerta_mas_nao_bloqueia()
    {

        var confidence = DuplicateSignals.Assess(["email"]);

        Assert.Equal(DuplicateConfidence.Medium, confidence);
        Assert.Equal(DuplicateAction.Review, DuplicateSignals.RecommendedAction(confidence));
    }
}
