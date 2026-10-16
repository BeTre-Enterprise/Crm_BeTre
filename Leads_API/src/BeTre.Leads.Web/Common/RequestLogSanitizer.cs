using System.Text;
using BeTre.Leads.Application.Common.Observability;
using Microsoft.AspNetCore.Http;

namespace BeTre.Leads.Web.Common;

public static class RequestLogSanitizer
{

    public const int MaxRequestIdLength = 128;

    public static bool IsAcceptableRequestId(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaxRequestIdLength)
            return false;

        foreach (var character in value)
        {
            var acceptable = char.IsAsciiLetterOrDigit(character)
                || character is '-' or '_' or '.' or ':';

            if (!acceptable)
                return false;
        }

        return true;
    }

    public static string SanitizePath(PathString path, QueryString query)
    {
        if (!query.HasValue || string.IsNullOrEmpty(query.Value) || query.Value == "?")
            return path.Value ?? "/";

        var builder = new StringBuilder(path.Value ?? "/");
        var first = true;

        foreach (var pair in query.Value!.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separatorIndex = pair.IndexOf('=');
            var name = separatorIndex < 0 ? pair : pair[..separatorIndex];
            var value = separatorIndex < 0 ? string.Empty : pair[(separatorIndex + 1)..];

            builder.Append(first ? '?' : '&');
            first = false;
            builder.Append(name);

            if (separatorIndex < 0)
                continue;

            builder.Append('=');
            builder.Append(SensitiveData.ShouldRedact(name) ? SensitiveData.Placeholder : value);
        }

        return builder.ToString();
    }
}
