using System.Text.RegularExpressions;

namespace BeTre.Leads.Domain.Communication.Templates;

public static partial class TemplateVariable
{
    public const int MaxNameLength = 40;

    [GeneratedRegex(@"^[a-zA-Z][a-zA-Z0-9.]{0,39}$", RegexOptions.CultureInvariant)]
    private static partial Regex NamePattern();

    [GeneratedRegex(@"\{\{\s*([^{}]*?)\s*\}\}", RegexOptions.CultureInvariant)]
    private static partial Regex PlaceholderPattern();

    public static bool IsValidName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && NamePattern().IsMatch(name);

    public static IReadOnlyList<string> Referenced(string? text)
    {
        if (string.IsNullOrEmpty(text)) return Array.Empty<string>();

        var seen = new List<string>();
        foreach (Match match in PlaceholderPattern().Matches(text))
        {
            var name = match.Groups[1].Value;
            if (!seen.Contains(name, StringComparer.Ordinal)) seen.Add(name);
        }

        return seen;
    }

    public static string Fill(string text, IReadOnlyDictionary<string, string> values) =>
        PlaceholderPattern().Replace(
            text,
            match => values.TryGetValue(match.Groups[1].Value, out var value) ? value : string.Empty);
}
