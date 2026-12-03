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
/// Processa mensagens recebidas pelo webhook: idempotencia, roteiro da conversa e, ao final,
/// criacao do lead e encaminhamento para uma pessoa. Respostas ao cliente saem depois do commit (ADR-0003).
/// </summary>
public sealed class WhatsAppInboundHandler : IWhatsAppInboundHandler
{
    private readonly IWhatsAppConversationRepository _conversations;
    private readonly ILeadRepository _leads;
    private readonly IUnitOfWork _uow;
    private readonly IWhatsAppChannel _channel;
    private readonly IEmailSender _email;
    private readonly IAuditWriter _audit;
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
        string? leadName = null;

        if (conversation is null)
        {
            conversation = WhatsAppConversation.Start(phone, now);
            await _conversations.AddAsync(conversation, ct);
            result = _flow.Greeting();
        }
        else if (conversation.State == WhatsAppConversationState.HandedOff)
        {
            await _uow.CommitAsync(ct);
            return;
        }
        else if (conversation.State == WhatsAppConversationState.Closed)
        {
            conversation.Restart(now);
            result = _flow.Greeting();
        }
        else if (message.Type != "text")
        {
            result = _flow.UnsupportedType();
        }
        else
        {
            result = _flow.Advance(conversation, message.Text, now);

            if (result.ReadyToCreateLead)
            {
                leadName = conversation.Name!;
                createdLead = Lead.Create(new LeadCreateParams(
                    Name: conversation.Name!,
                    Email: conversation.Email!,
                    Message: conversation.Need!,
                    ConsentAccepted: true,
                    ConsentVersion: conversation.ConsentVersion,
                    Phone: "+" + phone,
                    Company: conversation.Company,
                    Subject: "Contato via WhatsApp",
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

        await _uow.CommitAsync(ct);

        if (createdLead is not null)
            await AfterLeadCreatedAsync(createdLead, ct);

        foreach (var reply in result.Replies.Where(r => !string.IsNullOrWhiteSpace(r)))
            await SendSafelyAsync(phone, reply, ct);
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

    private async Task SendSafelyAsync(string phone, string text, CancellationToken ct)
    {
        try
        {
            await _channel.SendTextAsync(phone, text, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Falha ao responder no WhatsApp (final {PhoneSuffix})", Suffix(phone));
        }
    }

    private static string Suffix(string phone) => phone.Length <= 4 ? "****" : phone[^4..];
}
