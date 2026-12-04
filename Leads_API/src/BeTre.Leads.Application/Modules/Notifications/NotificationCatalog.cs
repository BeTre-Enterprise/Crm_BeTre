using BeTre.Leads.Domain.Notifications;

namespace BeTre.Leads.Application.Modules.Notifications;

public sealed record NotificationEventDefinition(
    string Type,
    NotificationCategory Category,
    NotificationSeverity Severity,

    string RelatedEntityType,

    TimeSpan DedupeWindow,

    bool IsEnabledByDefault,

    bool IsMandatory,

    TimeSpan? Retention = null);

public static class NotificationCatalog
{
    public const string LeadAssigned = "LeadAssigned";
    public const string OpportunityAssigned = "OpportunityAssigned";
    public const string ActivityDueToday = "ActivityDueToday";
    public const string ActivityOverdue = "ActivityOverdue";
    public const string OpportunityStalled = "OpportunityStalled";
    public const string OpportunityNoNextAction = "OpportunityNoNextAction";
    public const string ProposalSent = "ProposalSent";
    public const string ProposalExpiring = "ProposalExpiring";
    public const string ProposalExpired = "ProposalExpired";
    public const string ProposalAccepted = "ProposalAccepted";
    public const string ProposalRejected = "ProposalRejected";
    public const string SecuritySessionsRevoked = "SecuritySessionsRevoked";
    public const string WhatsAppMessageReceived = "WhatsAppMessageReceived";
    public const string WhatsAppDeliveryFailed = "WhatsAppDeliveryFailed";

    private static readonly IReadOnlyDictionary<string, NotificationEventDefinition> Definitions =
        new[]
        {

            new NotificationEventDefinition(
                LeadAssigned, NotificationCategory.Assignment, NotificationSeverity.Info,
                "Lead", TimeSpan.Zero, IsEnabledByDefault: true, IsMandatory: false),

            new NotificationEventDefinition(
                OpportunityAssigned, NotificationCategory.Assignment, NotificationSeverity.Info,
                "Opportunity", TimeSpan.Zero, IsEnabledByDefault: true, IsMandatory: false),

            new NotificationEventDefinition(
                ActivityDueToday, NotificationCategory.Agenda, NotificationSeverity.Info,
                "Activity", TimeSpan.FromDays(1), IsEnabledByDefault: true, IsMandatory: false,
                Retention: TimeSpan.FromDays(30)),

            new NotificationEventDefinition(
                ActivityOverdue, NotificationCategory.Agenda, NotificationSeverity.Warning,
                "Activity", TimeSpan.FromDays(1), IsEnabledByDefault: true, IsMandatory: false,
                Retention: TimeSpan.FromDays(60)),

            new NotificationEventDefinition(
                OpportunityStalled, NotificationCategory.Pipeline, NotificationSeverity.Warning,
                "Opportunity", TimeSpan.FromDays(7), IsEnabledByDefault: false, IsMandatory: false,
                Retention: TimeSpan.FromDays(90)),

            new NotificationEventDefinition(
                OpportunityNoNextAction, NotificationCategory.Pipeline, NotificationSeverity.Info,
                "Opportunity", TimeSpan.FromDays(7), IsEnabledByDefault: false, IsMandatory: false,
                Retention: TimeSpan.FromDays(90)),

            new NotificationEventDefinition(
                ProposalSent, NotificationCategory.Commercial, NotificationSeverity.Info,
                "Proposal", TimeSpan.Zero, IsEnabledByDefault: true, IsMandatory: false),

            // Varias mensagens seguidas do mesmo cliente viram um aviso so a cada 15 minutos.
            new NotificationEventDefinition(
                WhatsAppMessageReceived, NotificationCategory.Commercial, NotificationSeverity.Info,
                "Lead", TimeSpan.FromMinutes(15), IsEnabledByDefault: true, IsMandatory: false),

            // Token vencido derruba todas as respostas: um aviso por conversa a cada hora basta.
            new NotificationEventDefinition(
                WhatsAppDeliveryFailed, NotificationCategory.Commercial, NotificationSeverity.Critical,
                "WhatsApp", TimeSpan.FromHours(1), IsEnabledByDefault: true, IsMandatory: false),

            new NotificationEventDefinition(
                ProposalExpiring, NotificationCategory.Commercial, NotificationSeverity.Warning,
                "Proposal", TimeSpan.FromDays(1), IsEnabledByDefault: true, IsMandatory: false,
                Retention: TimeSpan.FromDays(30)),

            new NotificationEventDefinition(
                ProposalExpired, NotificationCategory.Commercial, NotificationSeverity.Critical,
                "Proposal", TimeSpan.FromDays(7), IsEnabledByDefault: true, IsMandatory: false,
                Retention: TimeSpan.FromDays(90)),

            new NotificationEventDefinition(
                ProposalAccepted, NotificationCategory.Commercial, NotificationSeverity.Info,
                "Proposal", TimeSpan.Zero, IsEnabledByDefault: true, IsMandatory: false),

            new NotificationEventDefinition(
                ProposalRejected, NotificationCategory.Commercial, NotificationSeverity.Warning,
                "Proposal", TimeSpan.Zero, IsEnabledByDefault: true, IsMandatory: false),

            new NotificationEventDefinition(
                SecuritySessionsRevoked, NotificationCategory.Security, NotificationSeverity.Critical,
                "Auth", TimeSpan.Zero, IsEnabledByDefault: true, IsMandatory: true),
        }
        .ToDictionary(x => x.Type, StringComparer.Ordinal);

    public static readonly IReadOnlyDictionary<string, string> NotNotifiable =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Qualquer evento de timeline"] =
                "A timeline é o histórico legível de um cliente, não uma fila de avisos. "
                + "Notificar cada evento faria o sino repetir a tela inteira.",

            ["Qualquer registro de auditoria"] =
                "AuditLog existe para compliance e investigação, com ator e antes/depois. "
                + "Transformá-lo em notificação misturaria trilha técnica com interface comercial.",

            ["Criação e edição de empresa, contato e oportunidade"] =
                "Quem fez, fez; quem não fez não precisa saber no mesmo segundo. "
                + "Só a mudança de responsável interessa a alguém que não estava olhando.",

            ["Mudança de etapa do funil"] =
                "É o trabalho acontecendo. Um aviso por movimentação transformaria um dia "
                + "produtivo na maior enxurrada de notificações da semana.",

            ["Estimativa criada ou aprovada"] =
                "Passo interno de preparo. O que o time acompanha é a proposta que sai dela.",

            ["Atividade concluída ou cancelada por você mesmo"] =
                "Notificar alguém sobre a própria ação é o caso mais puro de ruído.",
        };

    public static IReadOnlyCollection<NotificationEventDefinition> All => (IReadOnlyCollection<NotificationEventDefinition>)Definitions.Values;

    public static NotificationEventDefinition Get(string type) =>
        Definitions.TryGetValue(type, out var definition)
            ? definition
            : throw new InvalidOperationException(
                $"Tipo de notificacao '{type}' nao esta no catalogo. Todo evento notificavel precisa "
                + "ser declarado em NotificationCatalog — e a declaracao e onde a decisao de notificar "
                + "fica visivel para quem revisar depois.");

    public static bool IsMandatoryCategory(NotificationCategory category) =>
        Definitions.Values.Any(x => x.Category == category && x.IsMandatory);

    public static bool IsCategoryEnabledByDefault(NotificationCategory category) =>
        IsMandatoryCategory(category)
        || Definitions.Values.Any(x => x.Category == category && x.IsEnabledByDefault);
}
