using BeTre.Leads.Application.Modules.CommercialRecords.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace BeTre.Leads.Infrastructure.Modules.CommercialRecords;

public sealed class AttachmentFileStorage : IAttachmentFileStorage
{
    private readonly string _rootPath;

    public AttachmentFileStorage(IConfiguration cfg, IHostEnvironment env)
    {
        var configured = cfg["Attachments:RootPath"];
        _rootPath = Path.GetFullPath(string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(env.ContentRootPath, "App_Data", "attachments")
            : configured);
    }

    public async Task<StoredAttachmentFile> SaveAsync(
        string entityType,
        Guid entityId,
        string extension,
        byte[] content,
        CancellationToken ct)
    {
        if (content.Length == 0)
            throw new InvalidOperationException("Arquivo vazio nao pode ser armazenado.");

        var folder = Sanitize(entityType);
        var safeExtension = SanitizeExtension(extension);
        var storageKey = $"{folder}/{entityId:N}/{Guid.NewGuid():N}{safeExtension}";

        var targetFullPath = ResolveExisting(storageKey)
            ?? throw new InvalidOperationException("StorageKey invalido.");

        Directory.CreateDirectory(Path.GetDirectoryName(targetFullPath)!);
        await File.WriteAllBytesAsync(targetFullPath, content, ct);

        return new StoredAttachmentFile(storageKey, content.Length);
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct)
    {
        var fullPath = ResolveExisting(storageKey);

        if (fullPath is null || !File.Exists(fullPath))
            return Task.FromResult<Stream?>(null);

        return Task.FromResult<Stream?>(File.OpenRead(fullPath));
    }

    private string? ResolveExisting(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
            return null;

        var relative = storageKey.Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, relative));

        return fullPath.StartsWith(_rootPath + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            ? fullPath
            : null;
    }

    private static string Sanitize(string value)
    {
        var cleaned = string.Join("_", (value ?? string.Empty).Split(Path.GetInvalidFileNameChars()))
            .Replace(".", string.Empty)
            .Trim();

        return string.IsNullOrWhiteSpace(cleaned) ? "outros" : cleaned;
    }

    private static string SanitizeExtension(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension) || !extension.StartsWith('.'))
            return string.Empty;

        var cleaned = string.Join(string.Empty, extension[1..].Where(char.IsAsciiLetterOrDigit));
        return cleaned.Length == 0 ? string.Empty : $".{cleaned.ToLowerInvariant()}";
    }
}
