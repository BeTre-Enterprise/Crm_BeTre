using System.Text.Json;
using System.Text.RegularExpressions;

namespace BeTre.Leads.Tests.Security;

public sealed class SecretsInRepositoryTests
{
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LeadsApi.sln")))
                return directory.FullName;

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Raiz do repositorio nao encontrada.");
    }

    private static IEnumerable<string> ConfigurationFiles()
    {
        var root = RepositoryRoot();

        return Directory
            .EnumerateFiles(root, "appsettings*.json", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));
    }

    private static readonly string[] MustBeEmpty =
    [
        "ConnectionStrings:Default",
        "JWT_SECRET",
        "SEED_ADMIN_PASSWORD",
        "CAPTCHA_SECRET",
        "SMTP_PASSWORD",
        "Smtp:Password",
    ];

    private static string? ReadPath(JsonElement root, string path)
    {
        var current = root;

        foreach (var segment in path.Split(':'))
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(segment, out var next))
                return null;

            current = next;
        }

        return current.ValueKind == JsonValueKind.String ? current.GetString() : null;
    }

    [Fact]
    public void Configuration_files_never_carry_a_filled_secret()
    {
        var offenders = new List<string>();

        foreach (var file in ConfigurationFiles())
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));

            foreach (var key in MustBeEmpty)
            {
                var value = ReadPath(document.RootElement, key);

                if (!string.IsNullOrWhiteSpace(value))
                    offenders.Add($"{Path.GetFileName(file)}:{key}");
            }
        }

        Assert.True(offenders.Count == 0,
            $"Segredo preenchido em arquivo versionado: {string.Join(", ", offenders)}. " +
            "Configuracao sensivel entra por variavel de ambiente.");
    }

    [Fact]
    public void No_connection_string_with_a_password_is_committed()
    {

        var root = RepositoryRoot();
        var pattern = new Regex(@"(Password|Pwd)\s*=\s*[^;""\s]{3,}", RegexOptions.IgnoreCase);

        var offenders = new List<string>();

        foreach (var file in ConfigurationFiles())
        {
            var content = File.ReadAllText(file);
            var match = pattern.Match(content);

            if (match.Success)
                offenders.Add($"{Path.GetRelativePath(root, file)} ({match.Value})");
        }

        Assert.True(offenders.Count == 0, $"Senha em arquivo versionado: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void No_environment_file_is_committed()
    {
        var root = RepositoryRoot();

        var offenders = Directory
            .EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}")
                && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !path.Contains($"{Path.DirectorySeparatorChar}node_modules{Path.DirectorySeparatorChar}"))
            .Select(path => Path.GetFileName(path))
            .Where(name => name.Equals(".env", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith(".env.", StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(".pfx", StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(".pem", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        Assert.True(offenders.Count == 0, $"Arquivo de segredo no repositorio: {string.Join(", ", offenders)}");
    }
}
