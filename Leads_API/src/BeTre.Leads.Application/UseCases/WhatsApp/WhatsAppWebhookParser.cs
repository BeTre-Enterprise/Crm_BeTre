using System.Text.Json;

namespace BeTre.Leads.Application.UseCases.WhatsApp;

/// <summary>Extrai as mensagens recebidas do corpo do webhook. Ignora o que nao for mensagem.</summary>
public static class WhatsAppWebhookParser
{
    public static IReadOnlyList<WhatsAppInboundMessage> Parse(ReadOnlySpan<byte> body)
    {
        var result = new List<WhatsAppInboundMessage>();

        using var doc = JsonDocument.Parse(body.ToArray());
        if (doc.RootElement.ValueKind != JsonValueKind.Object ||
            !doc.RootElement.TryGetProperty("entry", out var entries) ||
            entries.ValueKind != JsonValueKind.Array)
            return result;

        foreach (var entry in entries.EnumerateArray())
        {
            if (!TryArray(entry, "changes", out var changes))
                continue;

            foreach (var change in changes.EnumerateArray())
            {
                if (!change.TryGetProperty("value", out var value) || value.ValueKind != JsonValueKind.Object)
                    continue;

                var phoneNumberId = string.Empty;
                if (value.TryGetProperty("metadata", out var metadata) &&
                    metadata.ValueKind == JsonValueKind.Object)
                    phoneNumberId = GetString(metadata, "phone_number_id") ?? string.Empty;

                if (!TryArray(value, "messages", out var messages))
                    continue;

                foreach (var message in messages.EnumerateArray())
                {
                    var id = GetString(message, "id");
                    var from = GetString(message, "from");
                    var type = GetString(message, "type") ?? "unknown";
                    if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(from))
                        continue;

                    string? text = type switch
                    {
                        "text" => GetString(Child(message, "text"), "body"),
                        // Botao de resposta rapida: o id do botao vale como resposta digitada.
                        "interactive" => GetString(Child(Child(message, "interactive"), "button_reply"), "id")
                                         ?? GetString(Child(Child(message, "interactive"), "list_reply"), "id"),
                        // Botao de modelo (template): vem o payload.
                        "button" => GetString(Child(message, "button"), "payload")
                                    ?? GetString(Child(message, "button"), "text"),
                        _ => null
                    };

                    result.Add(new WhatsAppInboundMessage(id, phoneNumberId, from, type, text));
                }
            }
        }

        return result;
    }

    private static bool TryArray(JsonElement parent, string name, out JsonElement array)
    {
        if (parent.ValueKind == JsonValueKind.Object &&
            parent.TryGetProperty(name, out array) &&
            array.ValueKind == JsonValueKind.Array)
            return true;

        array = default;
        return false;
    }

    private static JsonElement Child(JsonElement parent, string name)
        => parent.ValueKind == JsonValueKind.Object &&
           parent.TryGetProperty(name, out var node) &&
           node.ValueKind == JsonValueKind.Object
            ? node
            : default;

    private static string? GetString(JsonElement parent, string name)
        => parent.ValueKind == JsonValueKind.Object &&
           parent.TryGetProperty(name, out var node) &&
           node.ValueKind == JsonValueKind.String
            ? node.GetString()
            : null;
}
