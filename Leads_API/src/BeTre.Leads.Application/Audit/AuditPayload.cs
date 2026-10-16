using System.Text.Json;
using System.Text.Json.Nodes;
using BeTre.Leads.Application.Common.Observability;

namespace BeTre.Leads.Application.Audit;

public static class AuditPayload
{

    public const int MaxFieldLength = 512;

    public const string TruncationSuffix = "…[truncado]";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static string? Serialize(object? values)
    {
        var node = ToNode(values);
        return node is null ? null : Sanitize(node)?.ToJsonString(SerializerOptions);
    }

    public static (string? Before, string? After) Diff(object? before, object? after)
    {
        if (before is null)
            return (null, Serialize(after));

        if (after is null)
            return (Serialize(before), null);

        var beforeObject = ToNode(before) as JsonObject;
        var afterObject = ToNode(after) as JsonObject;

        if (beforeObject is null || afterObject is null)
            return (Serialize(before), Serialize(after));

        var changedBefore = new JsonObject();
        var changedAfter = new JsonObject();

        foreach (var key in beforeObject.Select(pair => pair.Key).Union(afterObject.Select(pair => pair.Key), StringComparer.Ordinal))
        {
            beforeObject.TryGetPropertyValue(key, out var beforeValue);
            afterObject.TryGetPropertyValue(key, out var afterValue);

            if (SameValue(beforeValue, afterValue))
                continue;

            changedBefore[key] = Sanitize(beforeValue, key);
            changedAfter[key] = Sanitize(afterValue, key);
        }

        return changedBefore.Count == 0
            ? (null, null)
            : (changedBefore.ToJsonString(SerializerOptions), changedAfter.ToJsonString(SerializerOptions));
    }

    private static bool SameValue(JsonNode? left, JsonNode? right)
    {
        if (left is null && right is null) return true;
        if (left is null || right is null) return false;

        return string.Equals(
            left.ToJsonString(SerializerOptions),
            right.ToJsonString(SerializerOptions),
            StringComparison.Ordinal);
    }

    private static JsonNode? ToNode(object? values)
    {
        var node = values switch
        {
            null => null,

            string json => TryParse(json),
            JsonNode existing => existing.DeepClone(),
            _ => JsonSerializer.SerializeToNode(values, SerializerOptions),
        };

        return NormalizeNames(node);
    }

    private static JsonNode? NormalizeNames(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject source:
            {
                var normalized = new JsonObject();
                foreach (var (key, value) in source)
                    normalized[ToCamelCase(key)] = NormalizeNames(value);

                return normalized;
            }

            case JsonArray source:
            {
                var normalized = new JsonArray();
                foreach (var item in source)
                    normalized.Add(NormalizeNames(item));

                return normalized;
            }

            default:
                return node?.DeepClone();
        }
    }

    private static string ToCamelCase(string name) =>
        string.IsNullOrEmpty(name) || char.IsLower(name[0])
            ? name
            : char.ToLowerInvariant(name[0]) + name[1..];

    private static JsonNode? TryParse(string json)
    {
        try
        {
            return JsonNode.Parse(json);
        }
        catch (JsonException)
        {
            return JsonValue.Create(json);
        }
    }

    private static JsonNode? Sanitize(JsonNode? node, string fieldName = "")
    {
        switch (node)
        {
            case null:
                return null;

            case JsonObject source:
            {
                var sanitized = new JsonObject();
                foreach (var (key, value) in source)
                    sanitized[key] = Sanitize(value, key);

                return sanitized;
            }

            case JsonArray source:
            {
                var sanitized = new JsonArray();
                foreach (var item in source)
                    sanitized.Add(Sanitize(item, fieldName));

                return sanitized;
            }

            default:
            {
                if (SensitiveData.IsSecret(fieldName))
                    return JsonValue.Create(SensitiveData.Placeholder);

                if (node.GetValueKind() != JsonValueKind.String)
                    return node.DeepClone();

                var text = node.GetValue<string>();
                return text.Length <= MaxFieldLength
                    ? JsonValue.Create(text)
                    : JsonValue.Create(text[..MaxFieldLength] + TruncationSuffix);
            }
        }
    }
}
