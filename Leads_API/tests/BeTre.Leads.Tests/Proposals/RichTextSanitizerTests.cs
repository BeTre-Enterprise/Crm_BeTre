using BeTre.Leads.Application.Modules.Proposals;

namespace BeTre.Leads.Tests.Proposals;

public sealed class RichTextSanitizerTests
{
    [Fact]
    public void Sanitize_KeepsAllowlistedFormattingWithoutAttributes()
    {
        var result = RichTextSanitizer.Sanitize(
            "<h3 onclick=\"alert(1)\">Título</h3><table style=\"color:red\"><tr><td>Valor</td></tr></table>");

        Assert.Equal("<h3>Título</h3><table><tr><td>Valor</td></tr></table>", result);
    }

    [Fact]
    public void Sanitize_RemovesExecutableAndEmbeddedContent()
    {
        var result = RichTextSanitizer.Sanitize(
            "<p>Seguro</p><script>alert(1)</script><iframe src=\"https://example.test\"></iframe><img src=x onerror=alert(1)>");

        Assert.Equal("<p>Seguro</p>", result);
    }
}
