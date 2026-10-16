using BeTre.Leads.Domain.CommercialSources;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.Leads.Scoring;

namespace BeTre.Leads.Tests.Leads;

public sealed class LeadScoringTests
{
    private static readonly DateTime Now = new(2026, 8, 27, 12, 0, 0, DateTimeKind.Utc);

    private static LeadScoringInput Input(
        string? sourceCode = null,
        string? phone = null,
        string? company = null,
        string? service = null,
        string? subject = null,
        string message = "",
        decimal? spamScore = null,
        int ageDays = 0,
        int? lastInteractionDaysAgo = null)
    {
        return new LeadScoringInput(
            SourceCode: sourceCode,
            Phone: phone,
            Company: company,
            Service: service,
            Subject: subject,
            Message: message,
            SpamScore: spamScore,
            CreatedAtUtc: Now.AddDays(-ageDays),
            LastInteractionAtUtc: lastInteractionDaysAgo is null ? null : Now.AddDays(-lastInteractionDaysAgo.Value),
            NowUtc: Now);
    }

    private static int PointsOf(LeadScore score, string component) =>
        score.Components.Single(x => x.Component == component).Points;

    [Fact]
    public void O_total_e_a_soma_dos_componentes()
    {

        var score = LeadScoringPolicy.Evaluate(Input(
            sourceCode: "indicacao",
            phone: "41999999999",
            company: "Acme",
            service: "Aplicativo",
            subject: "Orcamento",
            message: new string('x', 300),
            lastInteractionDaysAgo: 1));

        Assert.Equal(score.Components.Sum(component => component.Points), score.Total);
    }

    [Fact]
    public void A_escala_fecha_em_cem()
    {
        Assert.Equal(LeadScore.MaxTotal, LeadScoringPolicy.MaxAchievable);
    }

    [Fact]
    public void O_lead_perfeito_chega_ao_teto_e_o_vazio_ao_chao()
    {
        var best = LeadScoringPolicy.Evaluate(Input(
            sourceCode: "indicacao",
            phone: "41999999999",
            company: "Acme",
            service: "Aplicativo",
            subject: "Orcamento",
            message: new string('x', 300),
            lastInteractionDaysAgo: 0));

        var worst = LeadScoringPolicy.Evaluate(Input(sourceCode: "outro", ageDays: 400));

        Assert.Equal(LeadScore.MaxTotal, best.Total);
        Assert.Equal(0, worst.Total);
    }

    [Fact]
    public void Todo_componente_tem_teto_proprio_e_nunca_o_ultrapassa()
    {
        var score = LeadScoringPolicy.Evaluate(Input(
            sourceCode: "indicacao",
            phone: "41999999999",
            company: "Acme",
            service: "Aplicativo",
            subject: "Orcamento",
            message: new string('x', 5000),
            lastInteractionDaysAgo: 0));

        foreach (var component in score.Components)
        {
            Assert.InRange(component.Points, 0, component.MaxPoints);
            Assert.False(string.IsNullOrWhiteSpace(component.Reason));
        }
    }

    [Fact]
    public void Cada_componente_explica_o_proprio_numero()
    {
        var score = LeadScoringPolicy.Evaluate(Input(company: "Acme Ltda", ageDays: 90));

        var potential = score.Components.Single(x => x.Component == "potential");
        Assert.Contains("Acme Ltda", potential.Reason, StringComparison.Ordinal);

        var recency = score.Components.Single(x => x.Component == "recency");
        Assert.Contains("90 dias", recency.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void O_mesmo_lead_produz_sempre_o_mesmo_score()
    {

        var input = Input(sourceCode: "site", phone: "41999999999", message: "Uma mensagem qualquer.");

        Assert.Equal(LeadScoringPolicy.Evaluate(input).Total, LeadScoringPolicy.Evaluate(input).Total);
    }

    [Theory]
    [InlineData("indicacao", 20)]
    [InlineData("site", 14)]
    [InlineData("outbound", 4)]
    [InlineData("outro", 0)]
    public void Origem_conhecida_tem_peso_proprio(string code, int expected)
    {
        Assert.Equal(expected, PointsOf(LeadScoringPolicy.Evaluate(Input(sourceCode: code)), "source"));
    }

    [Fact]
    public void Origem_nova_criada_pela_tela_nao_zera_o_componente()
    {

        var points = PointsOf(LeadScoringPolicy.Evaluate(Input(sourceCode: "feira-tech-2026")), "source");

        Assert.Equal(LeadSourceWeights.DefaultWeight, points);
        Assert.NotEqual(0, points);
    }

    [Fact]
    public void Origem_ausente_e_diferente_de_origem_desconhecida()
    {
        Assert.Equal(0, PointsOf(LeadScoringPolicy.Evaluate(Input(sourceCode: null)), "source"));
    }

    [Fact]
    public void Os_pesos_de_origem_cobrem_o_seed_do_catalogo()
    {

        var seeded = CommercialSourceSeed.All.Select(seed => seed.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var weighted = LeadSourceWeights.KnownCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = seeded.Except(weighted).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var orphan = weighted.Except(seeded).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        Assert.True(missing.Length == 0, "Origem do seed sem peso próprio: " + string.Join(", ", missing));
        Assert.True(orphan.Length == 0, "Peso apontando para origem que o seed não tem: " + string.Join(", ", orphan));
    }

    [Fact]
    public void Spam_alto_zera_a_intencao()
    {

        var human = LeadScoringPolicy.Evaluate(Input(phone: "41999999999", message: new string('x', 300)));
        var bot = LeadScoringPolicy.Evaluate(Input(phone: "41999999999", message: new string('x', 300), spamScore: 0.9m));

        Assert.Equal(25, PointsOf(human, "intent"));
        Assert.Equal(0, PointsOf(bot, "intent"));
        Assert.Contains("spam", bot.Components.Single(x => x.Component == "intent").Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(0.69, 25)]
    [InlineData(0.70, 0)]
    public void O_corte_de_spam_e_exatamente_em_zero_ponto_sete(double spam, int expected)
    {
        var score = LeadScoringPolicy.Evaluate(Input(
            phone: "41999999999",
            message: new string('x', 300),
            spamScore: (decimal)spam));

        Assert.Equal(expected, PointsOf(score, "intent"));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 10)]
    [InlineData(2, 8)]
    [InlineData(3, 8)]
    [InlineData(4, 5)]
    [InlineData(7, 5)]
    [InlineData(8, 2)]
    [InlineData(30, 2)]
    [InlineData(31, 0)]
    public void A_recencia_decai_por_faixas(int ageDays, int expected)
    {
        Assert.Equal(expected, PointsOf(LeadScoringPolicy.Evaluate(Input(ageDays: ageDays)), "recency"));
    }

    [Fact]
    public void Interacao_recente_distingue_lead_antigo_trabalhado_de_lead_antigo_esquecido()
    {
        var forgotten = LeadScoringPolicy.Evaluate(Input(ageDays: 60));
        var worked = LeadScoringPolicy.Evaluate(Input(ageDays: 60, lastInteractionDaysAgo: 1));

        Assert.Equal(0, PointsOf(forgotten, "interaction"));
        Assert.Equal(10, PointsOf(worked, "interaction"));

        Assert.Equal(PointsOf(forgotten, "recency"), PointsOf(worked, "recency"));
    }

    [Theory]
    [InlineData(79, 14)]
    [InlineData(80, 20)]
    [InlineData(239, 20)]
    [InlineData(240, 25)]
    public void A_mensagem_muda_de_faixa_no_tamanho_declarado(int length, int expected)
    {
        var score = LeadScoringPolicy.Evaluate(Input(phone: "41999999999", message: new string('x', length)));

        Assert.Equal(expected, PointsOf(score, "intent"));
    }

    [Fact]
    public void Recalcular_grava_versao_e_data_sem_marcar_o_lead_como_editado()
    {

        var lead = LeadFixtures.Create(company: "Acme", phone: "41999999999");
        var before = lead.UpdatedAt;

        var score = lead.RecalculateScore("indicacao", lastInteractionAtUtc: null, nowUtc: Now);

        Assert.Equal(score.Total, lead.Score);
        Assert.Equal(LeadScoringPolicy.Version, lead.ScoreVersion);
        Assert.Equal(Now, lead.ScoreUpdatedAt);
        Assert.Equal(before, lead.UpdatedAt);
    }

    [Fact]
    public void Prioridade_e_score_nao_se_tocam()
    {

        var lead = LeadFixtures.Create(company: "Acme");
        lead.RecalculateScore("site", null, Now);
        var scored = lead.Score;

        lead.SetPriority(LeadPriority.Urgent);
        Assert.Equal(scored, lead.Score);

        lead.RecalculateScore("site", null, Now);
        Assert.Equal(LeadPriority.Urgent, lead.Priority);
    }

    [Fact]
    public void Todo_lead_nasce_em_prioridade_normal()
    {
        Assert.Equal(LeadPriority.Normal, LeadFixtures.Create().Priority);
    }

    [Fact]
    public void Os_valores_de_prioridade_sao_contrato_de_banco()
    {

        Assert.Equal(0, (int)LeadPriority.Low);
        Assert.Equal(1, (int)LeadPriority.Normal);
        Assert.Equal(2, (int)LeadPriority.High);
        Assert.Equal(3, (int)LeadPriority.Urgent);
        Assert.Equal(4, Enum.GetValues<LeadPriority>().Length);
    }
}
