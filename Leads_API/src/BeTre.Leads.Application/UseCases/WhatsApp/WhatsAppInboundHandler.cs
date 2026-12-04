using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Application.Modules.Leads.Interfaces;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.WhatsApp;
using Microsoft.Extensions.Logging;

namespace BeTre.Leads.Application.UseCases.WhatsApp;

public interface IWhatsAppInboundHandler
{
    Task<WhatsAppInboundResult> HandleAsync(IReadOnlyList<WhatsAppInboundMessage> messages, CancellationToken ct);
}

/// <summary>
/// Processa mensagens recebidas pelo webhook: idempotencia, roteiro da conversa, criacao do lead e,
/// depois do encaminhamento, registro das mensagens no lead com aviso a equipe.
/// Respostas ao cliente saem depois do commit (ADR-0003).
/// </summary>
public sealed class WhatsAppInboundHandler : IWhatsAppInboundHandler
{
    /// <summary>Intervalo minimo entre dois avisos automaticos de "recebemos" depois do encaminhamento.</summary>
    public static readonly TimeSpan AcknowledgementInterval = TimeSpan.FromHours(12);

    private readonly IWhatsAppConversationRepository _conversations;
    private readonly ILeadRepository _leads;
    private readonly IUnitOfWork _uow;
    private readonly IWhatsAppChannel _channel;
    private readonly IEmailSender _email;
    private readonly IAuditWriter _audit;
    private readonly WhatsAppLeadLog _log;
    private readonly WhatsAppBotSettings _settings;
    private readonly TimeProvider _time;
    private readonly ILogger<WhatsAppInboundHandler> _logger;
    private readonly WhatsAppConversationFlow _flow;

    public WhatsAppInboundHandler(
        IWhatsAppConversationRepository conversations,
        ILeadRepository leads,
        IUnitOfWork uow,
        IWhatsAppChannel channel,
        IEmailSender email,
        IAuditWriter audit,
        WhatsAppLeadLog log,
        WhatsAppBotSettings settings,
        TimeProvider time,
        ILogger<WhatsAppInboundHandler> logger)
    {
        _conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
        _leads = leads ?? throw new ArgumentNullException(nameof(leads));
        _uow = uow ?? throw new ArgumentNullException(nameof(uow));
        _channel = channel ?? throw new ArgumentNullException(nameof(channel));
        _email = email ?? throw new ArgumentNullException(nameof(email));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _time = time ?? throw new ArgumentNullException(nameof(time));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _flow = new WhatsAppConversationFlow(settings);
    }

    public async Task<WhatsAppInboundResult> HandleAsync(
        IReadOnlyList<WhatsAppInboundMessage> messages,
        CancellationToken ct)
    {
        if (!_settings.Enabled)
            return new WhatsAppInboundResult(0, messages.Count, 0);

        var processed = 0;
        var skipped = 0;

        foreach (var message in messages)
        {
            if (!string.Equals(message.PhoneNumberId, _settings.PhoneNumberId, StringComparison.Ordinal))
            {
                skipped++;
                continue;
            }

            try
            {
                if (await _conversations.MessageAlreadyProcessedAsync(message.Id, ct))
                {
                    skipped++;
                    continue;
                }

                await ProcessAsync(message, ct);
                processed++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Para na primeira falha; a Meta reenvia o lote e a idempotencia protege o que ja foi feito.
                _logger.LogError(ex, "Falha ao processar mensagem do WhatsApp {MessageId}", message.Id);
                return new WhatsAppInboundResult(processed, skipped, 1);
            }
        }

        return new WhatsAppInboundResult(processed, skipped, 0);
    }

    private async Task ProcessAsync(WhatsAppInboundMessage message, CancellationToken ct)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var phone = message.From;

        await _conversations.AddProcessedMessageAsync(WhatsAppProcessedMessage.Create(message.Id, now), ct);

        var conversation = await _conversations.GetByPhoneAsync(phone, ct);
        WhatsAppFlowResult result;
        Lead? createdLead = null;

        if (conversation is null)
        {
            conversation = WhatsAppConversation.Start(phone, now);
            conversation.RegisterInbound(now);
            await _conversations.AddAsync(conversation, ct);
            result = _flow.Greeting();
        }
        else
        {
            conversation.RegisterInbound(now);

            if (conversation.State == WhatsAppConversationState.HandedOff)
            {
                await HandleAfterHandOffAsync(conversation, message, now, ct);
                return;
            }

            if (conversation.State == WhatsAppConversationState.Closed)
            {
                conversation.Restart(now);
                result = _flow.Greeting();
            }
            else if (!message.HasText)
            {
                result = _flow.UnsupportedType();
            }
            else
            {
                result = _flow.Advance(conversation, message.Text, now);

                if (result.ReadyToCreateLead)
                {
                    var leadName = conversation.Name!;
                    createdLead = Lead.Create(new LeadCreateParams(
                        Name: conversation.Name!,
                        Email: conversation.Email!,
                        Message: conversation.Need!,
                        ConsentAccepted: true,
                        ConsentVersion: conversation.ConsentVersion,
                        Phone: "+" + phone,
                        Company: conversation.Company,
                        Subject: $"Contato via WhatsApp: {WhatsAppTopic.Label(conversation.Topic)}",
                        Service: null,
                        Source: "whatsapp",
                        Lang: "pt-BR",
                        UtmSource: null,
                        UtmMedium: null,
                        UtmCampaign: null,
                        UtmTerm: null,
                        UtmContent: null,
                        PagePath: null,
                        PageReferrer: null,
                        ClientIp: null,
                        ClientUserAgent: null,
                        CaptchaProvider: "whatsapp",
                        CaptchaScore: null,
                        SpamScore: null));

                    await _leads.AddAsync(createdLead, ct);
                    conversation.HandOff(createdLead.Id, now);
                    result = _flow.Completed(leadName);
                }
            }
        }

        await _uow.CommitAsync(ct);

        if (createdLead is not null)
            await AfterLeadCreatedAsync(createdLead, ct);

        await SendRepliesAsync(conversation, result, ct);
    }

    /// <summary>
    /// Depois do encaminhamento o robo nao conversa mais: registra a mensagem no lead, avisa a equipe e,
    /// no maximo a cada 12 h, confirma o recebimento. PARAR registra o pedido de nao receber mensagens.
    /// </summary>
    private async Task HandleAfterHandOffAsync(
        WhatsAppConversation conversation,
        WhatsAppInboundMessage message,
        DateTime now,
        CancellationToken ct)
    {
        var leadId = conversation.LeadId!.Value;
        string? reply = null;

        if (message.HasText && WhatsAppConversationFlow.IsStopRequest(message.Text))
        {
            conversation.OptOut(now);
            await _log.AddInboundAsync(leadId, $"{message.Text} (pediu para não receber mais mensagens)", now, ct);
            await _log.NotifyMessageReceivedAsync(conversation, "Pediu para não receber mais mensagens.", now, ct, "optout");
            reply = WhatsAppConversationFlow.OptOutConfirmation();
        }
        else
        {
            var text = message.HasText
                ? message.Text!
                : $"[O cliente enviou {Describe(message.Type)}. O CRM mostra só texto; peça para ele escrever.]";

            await _log.AddInboundAsync(leadId, text, now, ct);
            await _log.NotifyMessageReceivedAsync(conversation, text, now, ct);

            if (conversation.ShouldAcknowledge(now, AcknowledgementInterval))
            {
                conversation.MarkAcknowledged(now);
                reply = WhatsAppConversationFlow.HandOffAcknowledgement();
            }
        }

        await _uow.CommitAsync(ct);

        if (reply is not null)
            await SendSafelyAsync(conversation, reply, null, ct);
    }

    private async Task AfterLeadCreatedAsync(Lead lead, CancellationToken ct)
    {
        try
        {
            await _audit.WriteAsync(new AuditWriteRequest(
                Action: AuditActions.LeadCreate,
                EntityType: "Lead",
                EntityId: lead.Id.ToString(),
                MetadataJson: """{"origin":"whatsapp-bot"}"""), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Falha ao registrar auditoria do Lead {Id}", lead.Id);
        }

        try
        {
            await _email.SendTeamNotificationAsync(lead, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Falha ao avisar a equipe sobre o Lead {Id}", lead.Id);
        }
    }

    private async Task SendRepliesAsync(WhatsAppConversation conversation, WhatsAppFlowResult result, CancellationToken ct)
    {
        var replies = result.Replies.Where(r => !string.IsNullOrWhiteSpace(r)).ToList();
        for (var i = 0; i < replies.Count; i++)
        {
            var buttons = i == replies.Count - 1 ? result.Buttons : null;
            if (!await SendSafelyAsync(conversation, replies[i], buttons, ct))
                return; // se uma falhou, as seguintes sairiam fora de ordem
        }
    }

    private async Task<bool> SendSafelyAsync(
        WhatsAppConversation conversation,
        string text,
        IReadOnlyList<WhatsAppButton>? buttons,
        CancellationToken ct)
    {
        try
        {
            if (buttons is { Count: > 0 })
                await _channel.SendButtonsAsync(conversation.Phone, text, buttons, ct);
            else
                await _channel.SendTextAsync(conversation.Phone, text, ct);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Falha ao responder no WhatsApp (final {PhoneSuffix})",
                WhatsAppLeadLog.Suffix(conversation.Phone));

            try
            {
                await _log.NotifyDeliveryFailedAsync(conversation, ex, _time.GetUtcNow().UtcDateTime, ct);
                await _uow.CommitAsync(ct);
            }
            catch (Exception notifyError) when (notifyError is not OperationCanceledException)
            {
                _logger.LogError(notifyError, "Falha ao gravar o aviso de erro de envio no WhatsApp");
            }

            return false;
        }
    }

    private static string Describe(string type) => type switch
    {
        "image" => "uma foto",
        "audio" => "um áudio",
        "video" => "um vídeo",
        "document" => "um documento",
        "sticker" => "uma figurinha",
        "location" => "uma localização",
        "contacts" => "um contato",
        _ => "uma mensagem que não é texto"
    };
}
