using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Tests.Leads;

public sealed class LeadLifecycleTests
{
    public static TheoryData<LeadStatus, LeadStatus, bool> Transitions => new()
    {
        { LeadStatus.Created, LeadStatus.Emailed, true },
        { LeadStatus.Created, LeadStatus.Processed, true },
        { LeadStatus.Created, LeadStatus.Discarded, true },
        { LeadStatus.Emailed, LeadStatus.Processed, true },
        { LeadStatus.Emailed, LeadStatus.Discarded, true },

        { LeadStatus.Emailed, LeadStatus.Created, false },
        { LeadStatus.Processed, LeadStatus.Created, false },
        { LeadStatus.Processed, LeadStatus.Emailed, false },
        { LeadStatus.Processed, LeadStatus.Discarded, false },
        { LeadStatus.Discarded, LeadStatus.Created, false },
        { LeadStatus.Discarded, LeadStatus.Processed, false },

        { LeadStatus.Created, LeadStatus.Created, false },
        { LeadStatus.Processed, LeadStatus.Processed, false },
    };

    [Theory]
    [MemberData(nameof(Transitions))]
    public void A_tabela_de_transicoes_decide_o_que_e_permitido(LeadStatus from, LeadStatus to, bool allowed)
    {
        Assert.Equal(allowed, LeadLifecycle.Allows(from, to));
    }

    [Fact]
    public void Os_estados_terminais_nao_tem_saida()
    {
        foreach (var terminal in LeadLifecycle.Terminal)
            Assert.Empty(LeadLifecycle.NextFrom(terminal));
    }

    [Fact]
    public void Todo_status_esta_na_tabela()
    {

        foreach (var status in Enum.GetValues<LeadStatus>())
        {
            var isTerminal = LeadLifecycle.Terminal.Contains(status);
            var next = LeadLifecycle.NextFrom(status);

            Assert.True(
                isTerminal || next.Count > 0,
                $"'{status}' não é terminal e não tem transição de saída declarada.");
        }
    }

    [Fact]
    public void A_recusa_diz_o_que_era_possivel()
    {

        var error = Assert.Throws<DomainException>(
            () => LeadLifecycle.EnsureAllowed(LeadStatus.Created, LeadStatus.Created));

        Assert.Contains("Emailed", error.Message, StringComparison.Ordinal);
        Assert.Contains("Processed", error.Message, StringComparison.Ordinal);
        Assert.Contains("Discarded", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_recusa_de_um_estado_final_diz_que_ele_e_final()
    {
        var error = Assert.Throws<DomainException>(
            () => LeadLifecycle.EnsureAllowed(LeadStatus.Discarded, LeadStatus.Processed));

        Assert.Contains("estado final", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Lead_descartado_nao_volta_a_ser_qualificado()
    {
        var lead = LeadFixtures.Create();
        lead.Discard(Guid.NewGuid(), "spam");

        var error = Assert.Throws<DomainException>(
            () => lead.MarkQualified(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow));

        Assert.Contains("Discarded", error.Message, StringComparison.Ordinal);
        Assert.Equal(LeadStatus.Discarded, lead.Status);
    }

    [Fact]
    public void Lead_qualificado_preserva_a_conversao_ao_recusar_um_descarte()
    {
        var lead = LeadFixtures.Create();
        var companyId = Guid.NewGuid();
        lead.MarkQualified(Guid.NewGuid(), companyId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);

        Assert.Throws<DomainException>(() => lead.Discard(Guid.NewGuid(), "arrependimento"));

        Assert.Equal(LeadStatus.Processed, lead.Status);
        Assert.Equal(companyId, lead.ConvertedCompanyId);
        Assert.Null(lead.DisqualificationReasonId);
    }

    [Fact]
    public void Lead_convertido_nao_tem_os_dados_de_captura_reescritos()
    {
        var lead = LeadFixtures.Create(company: "Cliente SA");
        lead.MarkQualified(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);

        var error = Assert.Throws<DomainException>(() => UpdateIntake(lead, "Outro Nome"));

        Assert.Contains("convertido", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Fulano de Tal", lead.Name);
        Assert.Equal("Cliente SA", lead.Company);
    }

    [Fact]
    public void Lead_descartado_nao_tem_os_dados_de_captura_reescritos()
    {
        var lead = LeadFixtures.Create();
        lead.Discard(Guid.NewGuid(), "spam");

        var error = Assert.Throws<DomainException>(() => UpdateIntake(lead, "Outro Nome"));

        Assert.Contains("descartado", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Fulano de Tal", lead.Name);
    }

    [Fact]
    public void Lead_em_triagem_continua_editavel()
    {
        var lead = LeadFixtures.Create();

        UpdateIntake(lead, "Nome Corrigido");

        Assert.Equal("Nome Corrigido", lead.Name);
    }

    private static void UpdateIntake(Lead lead, string name) =>
        lead.UpdateAdminData(
            name,
            lead.Email.Value,
            lead.Message,
            consentAccepted: true,
            consentVersion: "v1",
            phone: lead.Phone,
            company: lead.Company,
            subject: lead.Subject,
            service: lead.Service,
            source: lead.Source,
            lang: lead.Lang,
            utmSource: null,
            utmMedium: null,
            utmCampaign: null,
            utmTerm: null,
            utmContent: null,
            pagePath: null,
            pageReferrer: null);

    [Fact]
    public void Descartar_exige_motivo_classificado()
    {
        var lead = LeadFixtures.Create();

        var error = Assert.Throws<DomainException>(() => lead.Discard(Guid.Empty, "sem fit"));

        Assert.Contains("Motivo", error.Message, StringComparison.Ordinal);
        Assert.Equal(LeadStatus.Created, lead.Status);
    }
}
