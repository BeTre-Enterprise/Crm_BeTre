using BeTre.Leads.Domain.WhatsApp;

namespace BeTre.Leads.Application.UseCases.WhatsApp;

/// <summary>Mensagem do WhatsApp registrada no lead (vem das atividades do tipo WhatsApp).</summary>
public sealed record WhatsAppMessageView(
    Guid Id,
    string Direction,
    string Text,
    DateTime At,
    string? AuthorName,
    bool Failed);

public interface IWhatsAppConversationRepository
{
    Task<bool> MessageAlreadyProcessedAsync(string externalId, CancellationToken ct);

    Task AddProcessedMessageAsync(WhatsAppProcessedMessage message, CancellationToken ct);

    Task<WhatsAppConversation?> GetByPhoneAsync(string phone, CancellationToken ct);

    Task<WhatsAppConversation?> GetByLeadIdAsync(Guid leadId, CancellationToken ct);

    Task AddAsync(WhatsAppConversation conversation, CancellationToken ct);

    /// <summary>Quem recebe os avisos: o responsavel pelo lead; sem responsavel, todos os usuarios ativos.</summary>
    Task<IReadOnlyList<Guid>> GetTeamRecipientsAsync(Guid? leadId, CancellationToken ct);

    Task<IReadOnlyList<WhatsAppMessageView>> GetLeadMessagesAsync(Guid leadId, int take, CancellationToken ct);
}
