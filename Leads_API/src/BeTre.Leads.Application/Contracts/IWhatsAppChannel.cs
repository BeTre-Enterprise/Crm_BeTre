namespace BeTre.Leads.Application.Contracts;

/// <summary>Botao de resposta rapida. Id volta no webhook; Title aparece para o cliente (ate 20 caracteres).</summary>
public sealed record WhatsAppButton(string Id, string Title)
{
    public const int MaxTitleLength = 20;
    public const int MaxButtons = 3;
}

/// <summary>Porta de saida para o canal WhatsApp (ADR-0007). Sem tipos do provider.</summary>
public interface IWhatsAppChannel
{
    Task SendTextAsync(string toPhone, string text, CancellationToken ct);

    /// <summary>Mensagem com ate 3 botoes de resposta rapida. Corpo ate 1024 caracteres.</summary>
    Task SendButtonsAsync(string toPhone, string body, IReadOnlyList<WhatsAppButton> buttons, CancellationToken ct);
}

/// <summary>Falha definitiva de envio. IsAuthFailure indica token vencido ou sem permissao.</summary>
public sealed class WhatsAppSendException : Exception
{
    public WhatsAppSendException(int statusCode, string message)
        : base(message)
    {
        StatusCode = statusCode;
    }

    public WhatsAppSendException(string message, Exception inner)
        : base(message, inner)
    {
    }

    /// <summary>0 quando nao houve resposta HTTP (rede ou tempo esgotado).</summary>
    public int StatusCode { get; }

    public bool IsAuthFailure => StatusCode is 401 or 403;
}
