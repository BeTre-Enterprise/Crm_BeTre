using System.Text;
using BeTre.Leads.Application.Modules.CommercialRecords;

namespace BeTre.Leads.Tests.Security;

public sealed class AttachmentPolicyTests
{
    private static byte[] Pdf(string tail = "conteudo") =>
        [.. new byte[] { 0x25, 0x50, 0x44, 0x46 }, .. Encoding.UTF8.GetBytes(tail)];

    private static byte[] Png() =>
        [.. new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, .. Encoding.UTF8.GetBytes("dados")];

    [Fact]
    public void Accepts_a_pdf_that_is_really_a_pdf()
    {
        var verdict = AttachmentPolicy.Evaluate("proposta.pdf", "application/pdf", Pdf());

        Assert.True(verdict.Accepted);
        Assert.Equal("application/pdf", verdict.ContentType);
    }

    [Fact]
    public void Rejects_an_empty_file()
    {
        var verdict = AttachmentPolicy.Evaluate("vazio.pdf", "application/pdf", []);

        Assert.Equal(AttachmentPolicy.RejectionReason.Empty, verdict.Reason);
    }

    [Fact]
    public void Rejects_a_file_over_the_per_file_limit()
    {
        var oversized = new byte[AttachmentPolicy.MaxFileSizeBytes + 1];
        oversized[0] = 0x25;
        oversized[1] = 0x50;
        oversized[2] = 0x44;
        oversized[3] = 0x46;

        var verdict = AttachmentPolicy.Evaluate("grande.pdf", "application/pdf", oversized);

        Assert.Equal(AttachmentPolicy.RejectionReason.TooLarge, verdict.Reason);
    }

    [Theory]
    [InlineData("payload.svg")]
    [InlineData("pagina.html")]
    [InlineData("script.js")]
    [InlineData("programa.exe")]
    [InlineData("shell.sh")]
    [InlineData("macro.docm")]
    [InlineData("sem-extensao")]
    public void Rejects_an_extension_with_no_commercial_use(string fileName)
    {

        var verdict = AttachmentPolicy.Evaluate(fileName, "application/octet-stream", Pdf());

        Assert.Equal(AttachmentPolicy.RejectionReason.ExtensionNotAllowed, verdict.Reason);
    }

    [Fact]
    public void Rejects_a_png_renamed_to_pdf()
    {

        var verdict = AttachmentPolicy.Evaluate("disfarcado.pdf", "application/pdf", Png());

        Assert.Equal(AttachmentPolicy.RejectionReason.SignatureMismatch, verdict.Reason);
    }

    [Fact]
    public void Rejects_a_declared_type_that_contradicts_the_extension()
    {

        var verdict = AttachmentPolicy.Evaluate("imagem.png", "application/pdf", Png());

        Assert.Equal(AttachmentPolicy.RejectionReason.ContentTypeMismatch, verdict.Reason);
    }

    [Fact]
    public void Accepts_a_declared_type_that_is_merely_generic()
    {

        var verdict = AttachmentPolicy.Evaluate("imagem.png", "application/octet-stream", Png());

        Assert.True(verdict.Accepted);
        Assert.Equal("image/png", verdict.ContentType);
    }

    [Fact]
    public void Accepts_a_format_without_a_stable_signature()
    {

        var verdict = AttachmentPolicy.Evaluate("notas.txt", "text/plain", Encoding.UTF8.GetBytes("qualquer texto"));

        Assert.True(verdict.Accepted);
        Assert.Equal("text/plain", verdict.ContentType);
    }

    [Fact]
    public void Canonical_content_type_comes_from_the_extension_not_from_the_client()
    {

        Assert.Equal("application/pdf", AttachmentPolicy.CanonicalContentType("qualquer.PDF"));
        Assert.Equal(AttachmentPolicy.FallbackContentType, AttachmentPolicy.CanonicalContentType("qualquer.svg"));
    }

    [Theory]
    [InlineData("../../../etc/passwd", "passwd")]
    [InlineData("..\\..\\windows\\system32\\config", "config")]
    [InlineData("/etc/shadow", "shadow")]
    [InlineData("C:\\Users\\ana\\segredo.pdf", "segredo.pdf")]
    [InlineData(".ssh", "ssh")]
    [InlineData("   ", "arquivo")]
    [InlineData("", "arquivo")]
    public void Display_name_never_carries_a_path(string sent, string expected)
    {

        Assert.Equal(expected, AttachmentPolicy.SafeDisplayName(sent));
    }

    [Fact]
    public void Checksum_is_stable_and_changes_with_the_content()
    {
        var first = AttachmentPolicy.Checksum(Pdf("a"));
        var again = AttachmentPolicy.Checksum(Pdf("a"));
        var other = AttachmentPolicy.Checksum(Pdf("b"));

        Assert.Equal(first, again);
        Assert.NotEqual(first, other);
        Assert.Equal(64, first.Length);
        Assert.Equal(first, first.ToLowerInvariant());
    }
}
