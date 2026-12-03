namespace BeTre.Leads.Application.UseCases.WhatsApp;

public sealed record WhatsAppInboundMessage(
    string Id,
    string PhoneNumberId,
    string From,
    string Type,
    string? Text);

public sealed record WhatsAppInboundResult(int Processed, int Skipped, int Failed);
