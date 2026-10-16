namespace BeTre.Leads.Application.Communication.Delivery;

public sealed record EmailRecipient(string Address, string? DisplayName = null)
{
    public static EmailRecipient Parse(string address) => new(address.Trim());
}

public sealed record EmailAttachment(string FileName, string ContentType, byte[] Content);

public sealed record EmailMessage
{
    public required IReadOnlyList<EmailRecipient> To { get; init; }

    public IReadOnlyList<EmailRecipient> ReplyTo { get; init; } = Array.Empty<EmailRecipient>();

    public required string Subject { get; init; }

    public string? TextBody { get; init; }

    public string? HtmlBody { get; init; }

    public IReadOnlyList<EmailAttachment> Attachments { get; init; } = Array.Empty<EmailAttachment>();

    public Domain.Communication.CommunicationPurpose Purpose { get; init; }
        = Domain.Communication.CommunicationPurpose.Transactional;

    public string? CorrelationId { get; init; }

    public string? IdempotencyKey { get; init; }

    public void EnsureDeliverable()
    {
        if (To.Count == 0)
            throw new EmailDeliveryException(
                EmailDeliveryFailure.Permanent,
                "Mensagem sem destinatario.");

        if (string.IsNullOrWhiteSpace(Subject))
            throw new EmailDeliveryException(
                EmailDeliveryFailure.Permanent,
                "Mensagem sem assunto.");

        if (string.IsNullOrWhiteSpace(TextBody) && string.IsNullOrWhiteSpace(HtmlBody))
            throw new EmailDeliveryException(
                EmailDeliveryFailure.Permanent,
                "Mensagem sem corpo em texto nem em HTML.");
    }
}
