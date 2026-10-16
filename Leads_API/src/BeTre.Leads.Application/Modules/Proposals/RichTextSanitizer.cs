using System.Text.RegularExpressions;

namespace BeTre.Leads.Application.Modules.Proposals;

public static partial class RichTextSanitizer
{
    private static readonly HashSet<string> AllowedTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "p", "br", "strong", "b", "em", "i", "u", "ul", "ol", "li",
        "table", "thead", "tbody", "tr", "th", "td", "h3", "h4"
    };

    public static string Sanitize(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return string.Empty;

        var sanitized = BlockedContentRegex().Replace(content, string.Empty);
        sanitized = HtmlCommentRegex().Replace(sanitized, string.Empty);
        return HtmlTagRegex().Replace(sanitized, match =>
        {
            var closing = match.Groups[1].Success;
            var tag = match.Groups[2].Value;
            if (!AllowedTags.Contains(tag))
                return string.Empty;

            if (tag.Equals("br", StringComparison.OrdinalIgnoreCase))
                return "<br>";

            return closing ? $"</{tag.ToLowerInvariant()}>" : $"<{tag.ToLowerInvariant()}>";
        });
    }

    [GeneratedRegex(@"<(script|style|iframe|object|embed|svg|img)\b[^>]*>.*?</\1\s*>|<(script|style|iframe|object|embed|svg|img)\b[^>]*/?>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex BlockedContentRegex();

    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex HtmlCommentRegex();

    [GeneratedRegex(@"<(\/)?([a-zA-Z0-9]+)\b[^>]*>", RegexOptions.Singleline)]
    private static partial Regex HtmlTagRegex();
}
