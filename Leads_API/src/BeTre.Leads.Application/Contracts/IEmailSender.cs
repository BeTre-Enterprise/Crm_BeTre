using BeTre.Leads.Domain.Leads;

namespace BeTre.Leads.Application.Contracts;

public interface IEmailSender
{
    Task SendTeamNotificationAsync(Lead lead, CancellationToken ct);
    Task SendAutoReplyAsync(Lead lead, CancellationToken ct);
    Task SendPasswordResetAsync(string recipientName, string recipientEmail, string resetUrl, CancellationToken ct);
    Task SendAccessRequestAsync(string name, string email, string? company, string? message, CancellationToken ct);

    Task SendAccessInviteAsync(string recipientName, string recipientEmail, string inviteUrl, DateTime expiresAtUtc, CancellationToken ct);
    Task SendEmailChangeRequestAsync(
        string userName,
        string currentEmail,
        string requestedEmail,
        string? reason,
        CancellationToken ct);
    Task SendProposalAsync(
        IReadOnlyCollection<string> recipients,
        string subject,
        string html,
        byte[] pdfAttachment,
        string pdfFileName,
        CancellationToken ct);
}
