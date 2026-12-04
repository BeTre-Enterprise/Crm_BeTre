using BeTre.Leads.Application.UseCases.WhatsApp;
using BeTre.Leads.Domain.Activities;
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

    public Task<WhatsAppConversation?> GetByLeadIdAsync(Guid leadId, CancellationToken ct)
        => _ctx.WhatsAppConversations
            .Where(x => x.LeadId == leadId)
            .OrderByDescending(x => x.UpdatedAt)
            .FirstOrDefaultAsync(ct);

    public Task AddAsync(WhatsAppConversation conversation, CancellationToken ct)
        => _ctx.WhatsAppConversations.AddAsync(conversation, ct).AsTask();

    public async Task<IReadOnlyList<Guid>> GetTeamRecipientsAsync(Guid? leadId, CancellationToken ct)
    {
        if (leadId is { } id)
        {
            var owner = await _ctx.Leads.AsNoTracking()
                .Where(l => l.Id == id)
                .Select(l => l.OwnerUserId)
                .FirstOrDefaultAsync(ct);

            if (owner is { } ownerId
                && await _ctx.Users.AsNoTracking().AnyAsync(u => u.Id == ownerId && u.IsActive, ct))
                return new[] { ownerId };
        }

        return await _ctx.Users.AsNoTracking()
            .Where(u => u.IsActive)
            .Select(u => u.Id)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<WhatsAppMessageView>> GetLeadMessagesAsync(Guid leadId, int take, CancellationToken ct)
    {
        var rows = await (
                from a in _ctx.Activities.AsNoTracking()
                where a.LeadId == leadId
                      && a.Type == ActivityType.WhatsApp
                      && (a.Subject == WhatsAppLeadLog.InboundSubject || a.Subject == WhatsAppLeadLog.OutboundSubject)
                join u in _ctx.Users.AsNoTracking() on a.OwnerUserId equals (Guid?)u.Id into users
                from u in users.DefaultIfEmpty()
                orderby a.OccurredAt descending, a.CreatedAt descending
                select new
                {
                    a.Id,
                    a.Subject,
                    a.Body,
                    a.OccurredAt,
                    a.CreatedAt,
                    a.Status,
                    AuthorName = u == null ? null : u.Name
                })
            .Take(take)
            .ToListAsync(ct);

        return rows
            .OrderBy(r => r.OccurredAt ?? r.CreatedAt)
            .Select(r => new WhatsAppMessageView(
                r.Id,
                r.Subject == WhatsAppLeadLog.InboundSubject ? "in" : "out",
                r.Body ?? string.Empty,
                r.OccurredAt ?? r.CreatedAt,
                r.AuthorName,
                r.Status == ActivityStatus.Cancelled))
            .ToList();
    }
}
