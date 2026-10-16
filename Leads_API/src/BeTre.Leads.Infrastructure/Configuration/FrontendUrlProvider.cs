using BeTre.Leads.Application.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace BeTre.Leads.Infrastructure.Configuration;

internal sealed class FrontendUrlProvider : IFrontendUrlProvider
{
    private readonly Uri _baseUri;

    public FrontendUrlProvider(IConfiguration configuration, IHostEnvironment environment)
    {
        var configured = configuration["FRONTEND_BASE_URL"];
        if (string.IsNullOrWhiteSpace(configured) && environment.IsDevelopment())
            configured = "http://localhost:4200";

        if (!Uri.TryCreate(configured, UriKind.Absolute, out var baseUri)
            || (baseUri.Scheme != Uri.UriSchemeHttps && !environment.IsDevelopment()))
        {
            throw new InvalidOperationException(
                "FRONTEND_BASE_URL must be an absolute HTTPS URL outside Development.");
        }

        _baseUri = baseUri;
        LoginUrl = new Uri(_baseUri, "/login").AbsoluteUri;
    }

    public string LoginUrl { get; }

    public string BuildResetPasswordUrl(string token) =>
        $"{new Uri(_baseUri, "/reset-password").AbsoluteUri}?token={Uri.EscapeDataString(token)}";

    public string BuildProposalShareUrl(string token) =>
        new Uri(_baseUri, $"/p/{Uri.EscapeDataString(token)}").AbsoluteUri;
}
