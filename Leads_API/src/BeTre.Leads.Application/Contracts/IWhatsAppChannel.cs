namespace BeTre.Leads.Application.Contracts;

/// <summary>Porta de saida para o canal WhatsApp (ADR-0007). Sem tipos do provider.</summary>
public interface IWhatsAppChannel
{
    Task SendTextAsync(string toPhone, string text, CancellationToken ct);
}
