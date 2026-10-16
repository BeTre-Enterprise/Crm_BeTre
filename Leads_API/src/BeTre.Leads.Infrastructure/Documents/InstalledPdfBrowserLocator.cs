using BeTre.Leads.Application.Modules.Proposals.Documents;

namespace BeTre.Leads.Infrastructure.Documents;

public sealed class InstalledPdfBrowserLocator : IPdfBrowserLocator
{
    private static readonly string[] WindowsCandidates =
    [
        @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
        @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
        @"C:\Program Files\Google\Chrome\Application\chrome.exe",
        @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"
    ];

    private static readonly string[] UnixCandidates =
    [
        "/usr/bin/google-chrome",
        "/usr/bin/google-chrome-stable",
        "/usr/bin/chromium",
        "/usr/bin/chromium-browser",
        "/usr/bin/microsoft-edge",
        "/snap/bin/chromium"
    ];

    public string? ResolveExecutable()
    {
        var configured = Environment.GetEnvironmentVariable("BETRE_PDF_BROWSER_PATH");
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured))
            return configured;

        var candidates = OperatingSystem.IsWindows() ? WindowsCandidates : UnixCandidates;
        return candidates.FirstOrDefault(File.Exists);
    }
}
