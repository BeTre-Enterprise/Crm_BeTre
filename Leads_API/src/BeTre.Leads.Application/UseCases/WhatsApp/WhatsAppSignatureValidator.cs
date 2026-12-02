using System.Security.Cryptography;
using System.Text;

namespace BeTre.Leads.Application.UseCases.WhatsApp;

/// <summary>Valida o cabecalho X-Hub-Signature-256 enviado pela Meta (HMAC-SHA256 do corpo bruto).</summary>
public static class WhatsAppSignatureValidator
{
    private const string Prefix = "sha256=";

    public static bool IsValid(ReadOnlySpan<byte> body, string? headerValue, string appSecret)
    {
        if (string.IsNullOrWhiteSpace(appSecret) || string.IsNullOrWhiteSpace(headerValue))
            return false;

        var header = headerValue.Trim();
        if (!header.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            return false;

        var received = header[Prefix.Length..].ToLowerInvariant();

        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(appSecret), body);
        var expected = Convert.ToHexString(hash).ToLowerInvariant();

        if (received.Length != expected.Length)
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(received),
            Encoding.ASCII.GetBytes(expected));
    }
}
