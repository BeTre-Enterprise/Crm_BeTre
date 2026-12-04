using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Application.Modules.Activities.Interfaces;
using BeTre.Leads.Application.Modules.Notifications;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.WhatsApp;
using Microsoft.Extensions.Logging;

namespace BeTre.Leads.Application.UseCases.WhatsApp;

/// <summary>
/// Registra as mensagens do WhatsApp no lead (atividades do tipo WhatsApp, que ja aparecem na linha
/// do tempo) e avisa a equipe pelo sino do CRM. Nao faz commit: quem chama decide quando gravar.
/// </summary>
public sealed class WhatsAppLeadLog
{
    public const string InboundSubject = "WhatsApp recebido";
    public const string OutboundSubject = "WhatsApp enviado";
    public const int MaxTextLength = 4000;

    private readonly IActivityRepository _activities;
    private readonly IWhatsAppConversationRepository _conversations;
    private readonly INotificationDispatcher _notifications;
    private readonly ILogger<WhatsAppLeadLog> _logger;

    public WhatsAppLeadLog(
        IActivityRepository activities,
        IWhatsAppConversationRepository conversations,
        INotificationDispatcher notifications,
        ILogger<WhatsAppLeadLog> logger)
    {
        _activities = activities ?? throw new ArgumentNullException(nameof(activities));
        _conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Activity> AddInboundAsync(Guid leadId, string text, DateTime nowUtc, CancellationToken ct)
    {
        var activity = Activity.Create(new ActivityDraft(
            Type: ActivityType.WhatsApp,
            Subject: InboundSubject,
            Body: Truncate(text),
            OccurredAt: nowUtc,
            LeadId: leadId));
        activity.Complete(nowUtc, null, ActivityOutcome.Successful, null);
        await _activities.AddAsync(activity, ct);
        return activity;
    }

    /// <summary>Resposta da equipe. Fica aberta ate o envio ser confirmado.</summary>
    public async Task<Activity> AddOutboundAsync(
        Guid leadId,
        string text,
        Guid userId,
        DateTime nowUtc,
        CancellationToken ct)
    {
        var activity = Activity.Create(new ActivityDraft(
            Type: ActivityType.WhatsApp,
            Subject: OutboundSubject,
            Body: Truncate(text),
            OccurredAt: nowUtc,
            OwnerUserId: userId,
            LeadId: leadId));
        await _activities.AddAsync(activity, ct);
        return activity;
    }

    public async Task NotifyMessageReceivedAsync(
        WhatsAppConversation conversation,
        string preview,
        DateTime nowUtc,
        CancellationToken ct)
    {
        if (conversation.LeadId is not { } leadId)
            return;

        var text = preview.Length > 140 ? preview[..140] + "…" : preview;
        foreach (var userId in await _conversations.GetTeamRecipientsAsync(leadId, ct))
        {
            await _notifications.DispatchAsync(new NotificationDispatchRequest(
                userId,
                NotificationCatalog.WhatsAppMessageReceived,
                "Cliente respondeu no WhatsApp",
                $"Final {Suffix(conversation.Phone)}: {text}",
                leadId,
                OccurredAtUtc: nowUtc), ct);
        }
    }

    public async Task NotifyDeliveryFailedAsync(
        WhatsAppConversation conversation,
        Exception error,
        DateTime nowUtc,
        CancellationToken ct)
    {
        var reason = error is WhatsAppSendException { IsAuthFailure: true }
            ? "A Meta recusou o acesso (token vencido ou sem permissão). Gere um token novo."
            : "A Meta não aceitou a mensagem ou não respondeu. O cliente ficou sem resposta.";

        try
        {
            foreach (var userId in await _conversations.GetTeamRecipientsAsync(conversation.LeadId, ct))
            {
                await _notifications.DispatchAsync(new NotificationDispatchRequest(
                    userId,
                    NotificationCatalog.WhatsAppDeliveryFailed,
                    "Falha ao responder no WhatsApp",
                    $"Final {Suffix(conversation.Phone)}. {reason}",
                    conversation.LeadId ?? conversation.Id,
                    OccurredAtUtc: nowUtc), ct);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Falha ao avisar a equipe sobre erro de envio no WhatsApp");
        }
    }

    public static string Suffix(string phone) => phone.Length <= 4 ? "****" : phone[^4..];

    private static string Truncate(string text)
        => text.Length <= MaxTextLength ? text : text[..MaxTextLength];
}
