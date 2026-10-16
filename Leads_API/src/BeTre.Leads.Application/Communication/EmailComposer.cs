using BeTre.Leads.Application.Communication.Delivery;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Domain.Leads;

namespace BeTre.Leads.Application.Communication;

public sealed class EmailComposer : IEmailSender
{
    private readonly IEmailDeliveryChannel _channel;
    private readonly InternalRecipients _internalRecipients;

    public EmailComposer(IEmailDeliveryChannel channel, InternalRecipients internalRecipients)
    {
        _channel = channel;
        _internalRecipients = internalRecipients;
    }

    public Task SendTeamNotificationAsync(Lead lead, CancellationToken ct)
    {
        var recipients = Require(
            _internalRecipients.LeadNotifications,
            "Nenhum destinatario configurado para aviso de lead novo.");

        var subjectTag = lead.Subject ?? lead.Service ?? "Landing";

        var body = $"""
Novo lead recebido

Nome: {lead.Name}
Email: {lead.Email}
Telefone: {lead.Phone}
Empresa: {lead.Company}
Assunto/Servico: {lead.Subject}/{lead.Service}
Mensagem:
{lead.Message}

UTM: {lead.UtmSource}/{lead.UtmMedium}/{lead.UtmCampaign}/{lead.UtmTerm}/{lead.UtmContent}
Pagina: {lead.PagePath}
Referer: {lead.PageReferrer}
IP/UserAgent: {lead.ClientIp} / {lead.ClientUserAgent}
Consentimento: {lead.Consent.Accepted} (versao {lead.Consent.Version}) em {lead.Consent.Timestamp}
Recebido em: {lead.CreatedAt:O} (UTC) | LeadId: {lead.Id}
""";

        return DeliverAsync(
            new EmailMessage
            {
                To = recipients,
                Subject = $"[Lead] {lead.Name} - {subjectTag}",
                TextBody = body,
                CorrelationId = $"lead:{lead.Id}",
            },
            ct);
    }

    public Task SendAutoReplyAsync(Lead lead, CancellationToken ct)
    {
        var assunto = lead.Subject ?? lead.Service ?? "Contato";

        return DeliverAsync(
            new EmailMessage
            {
                To = new[] { EmailRecipient.Parse(lead.Email.ToString()) },
                Subject = "Recebemos sua mensagem",
                TextBody = $"""
Ola {lead.Name},

Recebemos sua mensagem e logo entraremos em contato.
Assunto: {assunto}
Copia da sua mensagem:
{lead.Message}

Atenciosamente,
Equipe
""",
                CorrelationId = $"lead:{lead.Id}",
            },
            ct);
    }

    public Task SendPasswordResetAsync(
        string recipientName,
        string recipientEmail,
        string resetUrl,
        CancellationToken ct)
        => DeliverAsync(
            new EmailMessage
            {
                To = new[] { EmailRecipient.Parse(recipientEmail) },
                Subject = "Redefinicao de senha - Crm_BeTre",
                TextBody = $"""
Ola {recipientName},

Recebemos uma solicitacao para redefinir sua senha no Crm_BeTre.
Use o link abaixo em ate 30 minutos:

{resetUrl}

Se voce nao solicitou esta alteracao, ignore esta mensagem.
""",
            },
            ct);

    public Task SendAccessRequestAsync(
        string name,
        string email,
        string? company,
        string? message,
        CancellationToken ct)
        => DeliverAsync(
            new EmailMessage
            {
                To = Require(
                    _internalRecipients.AccessRequests,
                    "Nenhum destinatario configurado para pedido de acesso."),
                ReplyTo = new[] { EmailRecipient.Parse(email) },
                Subject = $"[CRM] Solicitacao de acesso - {name}",
                TextBody = $"""
Nova solicitacao de acesso ao Crm_BeTre

Nome: {name}
E-mail: {email}
Empresa: {company ?? "-"}
Mensagem: {message ?? "-"}
""",
            },
            ct);

    public Task SendAccessInviteAsync(
        string recipientName,
        string recipientEmail,
        string inviteUrl,
        DateTime expiresAtUtc,
        CancellationToken ct)
        => DeliverAsync(
            new EmailMessage
            {
                To = new[] { EmailRecipient.Parse(recipientEmail) },
                Subject = "Seu acesso ao Crm_BeTre",
                TextBody = $"""
Ola {recipientName},

Seu acesso ao Crm_BeTre esta pronto. Defina sua senha por este link:

{inviteUrl}

Login: {recipientEmail}
O link vale uma vez e expira em {expiresAtUtc:dd/MM/yyyy HH:mm} (UTC).

Se voce nao esperava este convite, ignore esta mensagem — sem definir a senha, o link nao
da acesso a nada.
""",
            },
            ct);

    public Task SendEmailChangeRequestAsync(
        string userName,
        string currentEmail,
        string requestedEmail,
        string? reason,
        CancellationToken ct)
        => DeliverAsync(
            new EmailMessage
            {
                To = Require(
                    _internalRecipients.AccessRequests,
                    "Nenhum destinatario configurado para pedido de troca de e-mail."),
                ReplyTo = new[] { EmailRecipient.Parse(currentEmail) },
                Subject = $"[CRM] Solicitacao de alteracao de e-mail - {userName}",
                TextBody = $"""
Solicitacao de alteracao de e-mail no Crm_BeTre

Usuario: {userName}
E-mail atual: {currentEmail}
Novo e-mail solicitado: {requestedEmail}
Motivo: {reason ?? "-"}

Valide a identidade do solicitante antes de alterar a conta.
""",
            },
            ct);

    public Task SendProposalAsync(
        IReadOnlyCollection<string> recipients,
        string subject,
        string html,
        byte[] pdfAttachment,
        string pdfFileName,
        CancellationToken ct)
    {
        var attachments = pdfAttachment.Length > 0
            ? new[] { new EmailAttachment(pdfFileName, "application/pdf", pdfAttachment) }
            : Array.Empty<EmailAttachment>();

        return DeliverAsync(
            new EmailMessage
            {
                To = recipients
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Select(EmailRecipient.Parse)
                    .ToArray(),
                Subject = subject,
                HtmlBody = html,
                Attachments = attachments,
            },
            ct);
    }

    private Task DeliverAsync(EmailMessage message, CancellationToken ct)
    {
        message.EnsureDeliverable();
        return _channel.DeliverAsync(message, ct);
    }

    private static EmailRecipient[] Require(IReadOnlyList<string> addresses, string whenEmpty)
    {
        var recipients = addresses
            .Where(address => !string.IsNullOrWhiteSpace(address))
            .Select(EmailRecipient.Parse)
            .ToArray();

        return recipients.Length > 0
            ? recipients
            : throw new EmailDeliveryException(EmailDeliveryFailure.Configuration, whenEmpty);
    }
}
