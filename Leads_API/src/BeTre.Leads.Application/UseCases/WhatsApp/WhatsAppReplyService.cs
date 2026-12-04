using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Domain.Activities;
using Microsoft.Extensions.Logging;

namespace BeTre.Leads.Application.UseCases.WhatsApp;

public sealed record WhatsAppLeadStatus(
    bool Available,
    bool BotEnabled,
    string? PhoneSuffix,
    bool WindowOpen,
    DateTime? WindowEndsAt,
    bool OptedOut,
    IReadOnlyList<WhatsAppMessageView> Messages);

public enum WhatsAppReplyError
{
    None = 0,
    NotFound = 1,
    BotDisabled = 2,
    WindowClosed = 3,
    OptedOut = 4,
    InvalidText = 5,
    SendFailed = 6
}

public sealed record WhatsAppReplyResult(WhatsAppReplyError Error, string? Detail, WhatsAppMessageView? Message)
{
    public static WhatsAppReplyResult Fail(WhatsAppReplyError error, string detail) => new(error, detail, null);
}

public interface IWhatsAppReplyService
{
    Task<WhatsAppLeadStatus> GetStatusAsync(Guid leadId, CancellationToken ct);

    Task<WhatsAppReplyResult> SendAsync(Guid leadId, string? text, Guid userId, CancellationToken ct);
}

/// <summary>
/// Resposta da equipe ao cliente pelo mesmo numero do robo, a partir da tela do lead.
/// So texto livre dentro da janela de 24 h aberta pela ultima mensagem do cliente (mensagem de
/// servico, dentro da cota gratis da Meta). Fora da janela seria preciso modelo aprovado e pago.
/// </summary>
public sealed class WhatsAppReplyService : IWhatsAppReplyService
{
    public const int MessagesShown = 30;

    private readonly IWhatsAppConversationRepository _conversations;
    private readonly WhatsAppLeadLog _log;
    private readonly IWhatsAppChannel _channel;
    private readonly IUnitOfWork _uow;
    private readonly WhatsAppBotSettings _settings;
    private readonly TimeProvider _time;
    private readonly ILogger<WhatsAppReplyService> _logger;

    public WhatsAppReplyService(
        IWhatsAppConversationRepository conversations,
        WhatsAppLeadLog log,
        IWhatsAppChannel channel,
        IUnitOfWork uow,
        WhatsAppBotSettings settings,
        TimeProvider time,
        ILogger<WhatsAppReplyService> logger)
    {
        _conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _channel = channel ?? throw new ArgumentNullException(nameof(channel));
        _uow = uow ?? throw new ArgumentNullException(nameof(uow));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _time = time ?? throw new ArgumentNullException(nameof(time));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<WhatsAppLeadStatus> GetStatusAsync(Guid leadId, CancellationToken ct)
    {
        var conversation = await _conversations.GetByLeadIdAsync(leadId, ct);
        if (conversation is null)
            return new WhatsAppLeadStatus(false, _settings.Enabled, null, false, null, false, Array.Empty<WhatsAppMessageView>());

        var now = _time.GetUtcNow().UtcDateTime;
        var messages = await _conversations.GetLeadMessagesAsync(leadId, MessagesShown, ct);

        return new WhatsAppLeadStatus(
            Available: true,
            BotEnabled: _settings.Enabled,
            PhoneSuffix: WhatsAppLeadLog.Suffix(conversation.Phone),
            WindowOpen: conversation.IsServiceWindowOpen(now),
            WindowEndsAt: conversation.ServiceWindowEndsAt,
            OptedOut: conversation.OptedOutAt is not null,
            Messages: messages);
    }

    public async Task<WhatsAppReplyResult> SendAsync(Guid leadId, string? text, Guid userId, CancellationToken ct)
    {
        var body = (text ?? string.Empty).Trim();
        if (body.Length == 0 || body.Length > WhatsAppLeadLog.MaxTextLength)
            return WhatsAppReplyResult.Fail(WhatsAppReplyError.InvalidText, "Escreva a mensagem (até 4000 caracteres).");

        if (!_settings.Enabled)
            return WhatsAppReplyResult.Fail(WhatsAppReplyError.BotDisabled, "O WhatsApp da BeTre está desligado neste ambiente.");

        var conversation = await _conversations.GetByLeadIdAsync(leadId, ct);
        if (conversation is null)
            return WhatsAppReplyResult.Fail(WhatsAppReplyError.NotFound, "Este lead não veio do WhatsApp da BeTre.");

        if (conversation.OptedOutAt is not null)
            return WhatsAppReplyResult.Fail(WhatsAppReplyError.OptedOut, "O cliente pediu para não receber mensagens pelo WhatsApp.");

        var now = _time.GetUtcNow().UtcDateTime;
        if (!conversation.IsServiceWindowOpen(now))
            return WhatsAppReplyResult.Fail(
                WhatsAppReplyError.WindowClosed,
                "Já passaram 24 horas da última mensagem do cliente. Responda por e-mail ou telefone.");

        // Registra antes de enviar (ADR-0003); se o envio falhar, a atividade fica cancelada com o motivo.
        var activity = await _log.AddOutboundAsync(leadId, body, userId, now, ct);
        await _uow.CommitAsync(ct);

        try
        {
            await _channel.SendTextAsync(conversation.Phone, body, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Falha ao enviar resposta da equipe no WhatsApp (final {PhoneSuffix})",
                WhatsAppLeadLog.Suffix(conversation.Phone));

            var detail = ex is WhatsAppSendException { IsAuthFailure: true }
                ? "A Meta recusou o acesso (token vencido ou sem permissão). Avise o administrador."
                : "A Meta não aceitou a mensagem agora. Tente de novo em alguns minutos.";

            activity.Cancel(_time.GetUtcNow().UtcDateTime, "Falha no envio pelo WhatsApp");
            await _uow.CommitAsync(ct);
            return WhatsAppReplyResult.Fail(WhatsAppReplyError.SendFailed, detail);
        }

        activity.Complete(_time.GetUtcNow().UtcDateTime, userId, ActivityOutcome.Successful, null);
        await _uow.CommitAsync(ct);

        return new WhatsAppReplyResult(
            WhatsAppReplyError.None,
            null,
            new WhatsAppMessageView(activity.Id, "out", body, now, null, false));
    }
}
