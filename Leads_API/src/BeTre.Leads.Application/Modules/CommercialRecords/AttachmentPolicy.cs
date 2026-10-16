using System.Security.Cryptography;

namespace BeTre.Leads.Application.Modules.CommercialRecords;

public static class AttachmentPolicy
{

    public const long MaxFileSizeBytes = 10 * 1024 * 1024;

    public const string FallbackContentType = "application/octet-stream";

    private static readonly IReadOnlyDictionary<string, string> AllowedByExtension =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".gif"] = "image/gif",
            [".webp"] = "image/webp",
            [".txt"] = "text/plain",
            [".csv"] = "text/csv",
            [".doc"] = "application/msword",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".xls"] = "application/vnd.ms-excel",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            [".ppt"] = "application/vnd.ms-powerpoint",
            [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            [".zip"] = "application/zip",
        };

    private static readonly IReadOnlyDictionary<string, byte[][]> SignaturesByExtension =
        new Dictionary<string, byte[][]>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = [[0x25, 0x50, 0x44, 0x46]],
            [".png"] = [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
            [".jpg"] = [[0xFF, 0xD8, 0xFF]],
            [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
            [".gif"] = [[0x47, 0x49, 0x46, 0x38]],

            [".zip"] = [[0x50, 0x4B, 0x03, 0x04], [0x50, 0x4B, 0x05, 0x06], [0x50, 0x4B, 0x07, 0x08]],
            [".docx"] = [[0x50, 0x4B, 0x03, 0x04]],
            [".xlsx"] = [[0x50, 0x4B, 0x03, 0x04]],
            [".pptx"] = [[0x50, 0x4B, 0x03, 0x04]],
        };

    public enum RejectionReason
    {
        None = 0,
        Empty,
        TooLarge,
        ExtensionNotAllowed,
        ContentTypeMismatch,
        SignatureMismatch,
    }

    public readonly record struct Verdict(RejectionReason Reason, string ContentType)
    {
        public bool Accepted => Reason == RejectionReason.None;
    }

    public static IReadOnlyCollection<string> AllowedExtensions =>
        [.. AllowedByExtension.Keys.OrderBy(x => x, StringComparer.Ordinal)];

    public static IReadOnlyCollection<string> AllowedContentTypes =>
        [.. AllowedByExtension.Values.Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal)];

    public static string ExtensionOf(string fileName) =>
        string.IsNullOrWhiteSpace(fileName) ? string.Empty : Path.GetExtension(fileName).ToLowerInvariant();

    public static bool IsAllowedExtension(string fileName) =>
        AllowedByExtension.ContainsKey(ExtensionOf(fileName));

    public static string CanonicalContentType(string fileName) =>
        AllowedByExtension.TryGetValue(ExtensionOf(fileName), out var contentType)
            ? contentType
            : FallbackContentType;

    public static Verdict Evaluate(string fileName, string? declaredContentType, ReadOnlySpan<byte> content)
    {
        if (content.Length == 0)
            return new Verdict(RejectionReason.Empty, FallbackContentType);

        if (content.Length > MaxFileSizeBytes)
            return new Verdict(RejectionReason.TooLarge, FallbackContentType);

        var extension = ExtensionOf(fileName);
        if (!AllowedByExtension.TryGetValue(extension, out var canonical))
            return new Verdict(RejectionReason.ExtensionNotAllowed, FallbackContentType);

        if (!string.IsNullOrWhiteSpace(declaredContentType)
            && !declaredContentType.Equals(FallbackContentType, StringComparison.OrdinalIgnoreCase)
            && !declaredContentType.Equals(canonical, StringComparison.OrdinalIgnoreCase)
            && AllowedByExtension.Values.Contains(declaredContentType, StringComparer.OrdinalIgnoreCase))
        {
            return new Verdict(RejectionReason.ContentTypeMismatch, canonical);
        }

        if (SignaturesByExtension.TryGetValue(extension, out var signatures) && !Matches(content, signatures))
            return new Verdict(RejectionReason.SignatureMismatch, canonical);

        return new Verdict(RejectionReason.None, canonical);
    }

    public static string Checksum(ReadOnlySpan<byte> content) =>
        Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();

    public static string SafeDisplayName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return "arquivo";

        var name = Path.GetFileName(fileName.Replace('\\', '/'));
        name = string.Join("_", name.Split(Path.GetInvalidFileNameChars()));
        name = name.Trim().TrimStart('.');

        return string.IsNullOrWhiteSpace(name) ? "arquivo" : name;
    }

    private static bool Matches(ReadOnlySpan<byte> content, byte[][] signatures)
    {
        foreach (var signature in signatures)
        {
            if (content.Length >= signature.Length && content[..signature.Length].SequenceEqual(signature))
                return true;
        }

        return false;
    }
}
