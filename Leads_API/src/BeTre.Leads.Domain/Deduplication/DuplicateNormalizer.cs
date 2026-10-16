using System.Globalization;
using System.Text;

namespace BeTre.Leads.Domain.Deduplication;

public static class DuplicateNormalizer
{

    public static string? Text(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var normalized = RemoveDiacritics(value.Trim().ToLowerInvariant());
        var collapsed = string.Join(' ', normalized.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        return collapsed.Length == 0 ? null : collapsed;
    }

    public static string? Digits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var digits = new string(value.Where(char.IsDigit).ToArray());
        return digits.Length == 0 ? null : digits;
    }

    public static string? Email(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var normalized = value.Trim().ToLowerInvariant();
        return normalized.Length == 0 ? null : normalized;
    }

    public static string? Phone(string? value)
    {
        var digits = Digits(value);

        if (digits is null)
            return null;

        if (digits.Length is 12 or 13 && digits.StartsWith("55", StringComparison.Ordinal))
            return digits[2..];

        return digits;
    }

    public static string? DomainOf(string? websiteOrEmail)
    {
        if (string.IsNullOrWhiteSpace(websiteOrEmail))
            return null;

        var value = websiteOrEmail.Trim().ToLowerInvariant();

        var at = value.LastIndexOf('@');
        if (at >= 0)
            value = value[(at + 1)..];

        var scheme = value.IndexOf("://", StringComparison.Ordinal);
        if (scheme >= 0)
            value = value[(scheme + 3)..];

        foreach (var separator in new[] { '/', '?', '#' })
        {
            var index = value.IndexOf(separator);
            if (index >= 0)
                value = value[..index];
        }

        var port = value.LastIndexOf(':');
        if (port > 0)
            value = value[..port];

        if (value.StartsWith("www.", StringComparison.Ordinal))
            value = value[4..];

        value = value.Trim('.');

        return value.Length == 0 || !value.Contains('.') ? null : value;
    }

    private static string RemoveDiacritics(string value)
    {
        var normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);

        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                builder.Append(ch);
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
