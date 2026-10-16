using BeTre.Leads.Application.Modules.Proposals.Interfaces;

namespace BeTre.Leads.Web.Common.Branding;

public sealed class ProposalBrandingAssets : IProposalBrandingAssets
{
    private readonly IWebHostEnvironment _env;
    private string? _headerLogo;
    private string? _watermarkLogo;

    public ProposalBrandingAssets(IWebHostEnvironment env)
    {
        _env = env;
    }

    public string GetHeaderLogoDataUri()
        => _headerLogo ??= ReadAsDataUri("betre-logo-header.png");

    public string GetWatermarkLogoDataUri()
        => _watermarkLogo ??= ReadAsDataUri("betre-symbol-watermark.png");

    private string ReadAsDataUri(string fileName)
    {
        var root = string.IsNullOrWhiteSpace(_env.WebRootPath)
            ? Path.Combine(_env.ContentRootPath, "wwwroot")
            : _env.WebRootPath;

        var path = Path.Combine(root, "assets", "branding", "proposals", fileName);

        if (!File.Exists(path))
            throw new FileNotFoundException($"Branding asset não encontrado: {path}");

        var bytes = File.ReadAllBytes(path);
        var ext = Path.GetExtension(path).ToLowerInvariant();

        var mime = ext switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".svg" => "image/svg+xml",
            _ => "application/octet-stream"
        };

        return $"data:{mime};base64,{Convert.ToBase64String(bytes)}";
    }
}