namespace BeTre.Leads.Domain.WhatsApp;

/// <summary>Referencia externa generica (canal + id) para nao processar a mesma mensagem duas vezes.</summary>
public sealed class WhatsAppProcessedMessage
{
    public const int MaxExternalIdLength = 200;

    private WhatsAppProcessedMessage()
    {
    }

    public Guid Id { get; private set; }
    public string ExternalId { get; private set; } = string.Empty;
    public DateTime ProcessedAt { get; private set; }

    public static WhatsAppProcessedMessage Create(string externalId, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(externalId) || externalId.Length > MaxExternalIdLength)
            throw new ArgumentException("Id externo invalido.", nameof(externalId));

        return new WhatsAppProcessedMessage
        {
            Id = Guid.NewGuid(),
            ExternalId = externalId,
            ProcessedAt = nowUtc
        };
    }
}
