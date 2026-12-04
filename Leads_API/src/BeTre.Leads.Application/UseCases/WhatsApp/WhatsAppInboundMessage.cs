namespace BeTre.Leads.Application.UseCases.WhatsApp;

public sealed record WhatsAppInboundMessage(
    string Id,
    string PhoneNumberId,
    string From,
    string Type,
    string? Text)
{
    /// <summary>Texto digitado ou resposta por botao. Midia (foto, audio, documento) nao tem texto.</summary>
    public bool HasText => (Type is "text" or "interactive" or "button") && !string.IsNullOrWhiteSpace(Text);
}

public sealed record WhatsAppInboundResult(int Processed, int Skipped, int Failed);
