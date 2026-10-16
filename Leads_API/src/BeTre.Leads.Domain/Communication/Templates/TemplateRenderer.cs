using System.Net;

namespace BeTre.Leads.Domain.Communication.Templates;

public enum TemplateRenderFailure
{
    None = 0,

    MissingVariable = 1,

    UnknownVariable = 2,
}

public sealed record TemplateRenderResult
{
    private TemplateRenderResult() { }

    public bool Succeeded { get; private init; }
    public TemplateRenderFailure Failure { get; private init; }
    public string? Subject { get; private init; }
    public string? Body { get; private init; }

    public IReadOnlyList<string> Offending { get; private init; } = Array.Empty<string>();

    public static TemplateRenderResult Ok(string? subject, string body) =>
        new() { Succeeded = true, Subject = subject, Body = body };

    public static TemplateRenderResult Blocked(
        TemplateRenderFailure failure,
        IReadOnlyList<string> offending) =>
        new() { Succeeded = false, Failure = failure, Offending = offending };
}

public static class TemplateRenderer
{
    public static TemplateRenderResult Render(
        CommunicationTemplateRevision revision,
        IReadOnlyDictionary<string, string> values)
    {
        var declared = revision.Variables();

        var unknown = values.Keys
            .Where(name => !declared.Contains(name, StringComparer.Ordinal))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        if (unknown.Length > 0)
            return TemplateRenderResult.Blocked(TemplateRenderFailure.UnknownVariable, unknown);

        var used = TemplateVariable.Referenced(revision.Subject)
            .Concat(TemplateVariable.Referenced(revision.Body))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var missing = used
            .Where(name => !values.TryGetValue(name, out var value) || string.IsNullOrWhiteSpace(value))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        if (missing.Length > 0)
            return TemplateRenderResult.Blocked(TemplateRenderFailure.MissingVariable, missing);

        return TemplateRenderResult.Ok(
            revision.Subject is null ? null : TemplateVariable.Fill(revision.Subject, values),
            TemplateVariable.Fill(revision.Body, values));
    }

    public static string ToSafeHtml(string text)
    {
        var encoded = WebUtility.HtmlEncode(text ?? string.Empty);
        return encoded.Replace("\r\n", "\n").Replace("\n", "<br>");
    }
}
