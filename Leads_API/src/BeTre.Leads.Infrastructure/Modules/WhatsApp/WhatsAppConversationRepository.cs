using BeTre.Leads.Application.UseCases.WhatsApp;
using BeTre.Leads.Domain.WhatsApp;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.WhatsApp;

public sealed class WhatsAppConversationRepository : IWhatsAppConversationRepository
{
    private readonly LeadsDbContext _ctx;

    public WhatsAppConversationRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task<bool> MessageAlreadyProcessedAsync(string externalId, CancellationToken ct)
        => _ctx.WhatsAppProcessedMessages.AsNoTracking().AnyAsync(x => x.ExternalId == externalId, ct);

    public Task AddProcessedMessageAsync(WhatsAppProcessedMessage message, CancellationToken ct)
        => _ctx.WhatsAppProcessedMessages.AddAsync(message, ct).AsTask();

    public Task<WhatsAppConversation?> GetByPhoneAsync(string phone, CancellationToken ct)
        => _ctx.WhatsAppConversations.FirstOrDefaultAsync(x => x.Phone == phone, ct);

    public Task AddAsync(WhatsAppConversation conversation, CancellationToken ct)
        => _ctx.WhatsAppConversations.AddAsync(conversation, ct).AsTask();
}
