using BeTre.Leads.Application.Modules.Notifications;
using BeTre.Leads.Domain.Notifications;

namespace BeTre.Leads.Tests.Notifications;

public sealed class NotificationCatalogTests
{
    [Fact]
    public void Todo_evento_do_catalogo_tem_destino_construivel()
    {

        foreach (var definition in NotificationCatalog.All)
        {
            var target = NotificationTargets.Build(definition.RelatedEntityType, Guid.NewGuid());

            Assert.False(
                string.IsNullOrWhiteSpace(target),
                $"O evento '{definition.Type}' aponta para '{definition.RelatedEntityType}', "
                + "que NotificationTargets nao sabe transformar em rota.");
        }
    }

    [Fact]
    public void Condicao_continua_tem_janela_e_fato_pontual_nao_tem()
    {

        string[] continuous =
        [
            NotificationCatalog.ActivityOverdue,
            NotificationCatalog.ActivityDueToday,
            NotificationCatalog.OpportunityStalled,
            NotificationCatalog.OpportunityNoNextAction,
            NotificationCatalog.ProposalExpiring,
            NotificationCatalog.ProposalExpired
        ];

        string[] pointInTime =
        [
            NotificationCatalog.LeadAssigned,
            NotificationCatalog.OpportunityAssigned,
            NotificationCatalog.ProposalSent,
            NotificationCatalog.ProposalAccepted,
            NotificationCatalog.ProposalRejected,
            NotificationCatalog.SecuritySessionsRevoked
        ];

        foreach (var type in continuous)
            Assert.True(NotificationCatalog.Get(type).DedupeWindow > TimeSpan.Zero, type);

        foreach (var type in pointInTime)
            Assert.Equal(TimeSpan.Zero, NotificationCatalog.Get(type).DedupeWindow);
    }

    [Fact]
    public void Sinais_derivados_do_funil_nascem_desligados()
    {

        Assert.False(NotificationCatalog.Get(NotificationCatalog.OpportunityStalled).IsEnabledByDefault);
        Assert.False(NotificationCatalog.Get(NotificationCatalog.OpportunityNoNextAction).IsEnabledByDefault);
        Assert.False(NotificationCatalog.IsCategoryEnabledByDefault(NotificationCategory.Pipeline));
    }

    [Fact]
    public void O_que_acontece_com_voce_nasce_ligado()
    {
        Assert.True(NotificationCatalog.IsCategoryEnabledByDefault(NotificationCategory.Assignment));
        Assert.True(NotificationCatalog.IsCategoryEnabledByDefault(NotificationCategory.Agenda));
        Assert.True(NotificationCatalog.IsCategoryEnabledByDefault(NotificationCategory.Commercial));
    }

    [Fact]
    public void So_seguranca_e_obrigatoria()
    {
        Assert.True(NotificationCatalog.IsMandatoryCategory(NotificationCategory.Security));

        foreach (var category in Enum.GetValues<NotificationCategory>().Where(x => x != NotificationCategory.Security))
            Assert.False(NotificationCatalog.IsMandatoryCategory(category), category.ToString());
    }

    [Fact]
    public void Evento_obrigatorio_e_sempre_de_severidade_maxima()
    {

        foreach (var definition in NotificationCatalog.All.Where(x => x.IsMandatory))
            Assert.Equal(NotificationSeverity.Critical, definition.Severity);
    }

    [Fact]
    public void Tipo_fora_do_catalogo_e_erro_declarado_e_nao_silencio()
    {
        var error = Assert.Throws<InvalidOperationException>(() => NotificationCatalog.Get("TipoInventado"));
        Assert.Contains("NotificationCatalog", error.Message);
    }

    [Fact]
    public void O_que_nao_e_notificavel_esta_escrito_com_a_razao()
    {
        Assert.NotEmpty(NotificationCatalog.NotNotifiable);

        foreach (var (subject, reason) in NotificationCatalog.NotNotifiable)
        {
            Assert.False(string.IsNullOrWhiteSpace(subject));

            Assert.True(reason.Length > 40, subject);
        }
    }

    [Fact]
    public void Timeline_e_auditoria_estao_explicitamente_fora()
    {
        Assert.Contains(NotificationCatalog.NotNotifiable.Keys, x => x.Contains("timeline", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(NotificationCatalog.NotNotifiable.Keys, x => x.Contains("auditoria", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Retencao_cresce_com_a_severidade_do_que_ficou_por_resolver()
    {

        var dueToday = NotificationCatalog.Get(NotificationCatalog.ActivityDueToday).Retention;
        var overdue = NotificationCatalog.Get(NotificationCatalog.ActivityOverdue).Retention;

        Assert.NotNull(dueToday);
        Assert.NotNull(overdue);
        Assert.True(overdue > dueToday);
    }
}
