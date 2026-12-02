using BeTre.Leads.Domain.WhatsApp;

namespace BeTre.Leads.Application.UseCases.WhatsApp;

public interface IWhatsAppConversationRepository
{
    Task<bool> MessageAlreadyProcessedAsync(string externalId, CancellationToken ct);

    Task AddProcessedMessageAsync(WhatsAppProcessedMessage message, CancellationToken ct);

    Task<WhatsAppConversation?> GetByPhoneAsync(string phone, CancellationToken ct);

    Task AddAsync(WhatsAppConversation conversation, CancellationToken ct);
}
