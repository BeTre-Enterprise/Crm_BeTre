using BeTre.Leads.Domain.Communication;
using BeTre.Leads.Domain.Communication.Templates;

namespace BeTre.Leads.Tests.Communication;

public class TemplateRendererTests
{
    private static CommunicationTemplateRevision Revision(
        string? subject = "Feliz aniversario, {{ nome }}!",
        string body = "Ola {{ nome }}, tudo de bom.",
        params string[] variables) =>
        CommunicationTemplate.Create(
            "aniversario", "Aniversario",
            CommunicationTemplateCategory.PersonBirthday,
            CommunicationChannel.Email,
            CommunicationPurpose.CommercialRelationship,
            subject, body,
            variables.Length > 0 ? variables : new[] { "nome" },
            null).CurrentRevision();

    [Fact]
    public void Renderiza_trocando_o_nome_pelo_valor()
    {
        var result = TemplateRenderer.Render(
            Revision(),
            new Dictionary<string, string> { ["nome"] = "Ana" });

        Assert.True(result.Succeeded);
        Assert.Equal("Feliz aniversario, Ana!", result.Subject);
        Assert.Equal("Ola Ana, tudo de bom.", result.Body);
    }

    [Fact]
    public void Variavel_faltando_bloqueia_em_vez_de_render_vazio()
    {
        var result = TemplateRenderer.Render(
            Revision(),
            new Dictionary<string, string>());

        Assert.False(result.Succeeded);
        Assert.Equal(TemplateRenderFailure.MissingVariable, result.Failure);
        Assert.Equal(new[] { "nome" }, result.Offending);
    }

    [Fact]
    public void Valor_em_branco_conta_como_faltando()
    {
        var result = TemplateRenderer.Render(
            Revision(),
            new Dictionary<string, string> { ["nome"] = "   " });

        Assert.False(result.Succeeded);
        Assert.Equal(TemplateRenderFailure.MissingVariable, result.Failure);
    }

    [Fact]
    public void Valor_para_variavel_nao_declarada_bloqueia()
    {
        var result = TemplateRenderer.Render(
            Revision(),
            new Dictionary<string, string> { ["nome"] = "Ana", ["sobrenome"] = "Souza" });

        Assert.False(result.Succeeded);
        Assert.Equal(TemplateRenderFailure.UnknownVariable, result.Failure);
        Assert.Equal(new[] { "sobrenome" }, result.Offending);
    }

    [Fact]
    public void O_valor_nao_e_reinterpretado_como_template()
    {
        var result = TemplateRenderer.Render(
            Revision(),
            new Dictionary<string, string> { ["nome"] = "{{ segredo }}" });

        Assert.True(result.Succeeded);
        Assert.Equal("Ola {{ segredo }}, tudo de bom.", result.Body);
    }

    [Fact]
    public void Renderizacao_e_deterministica()
    {
        var revision = Revision();
        var values = new Dictionary<string, string> { ["nome"] = "Ana" };

        Assert.Equal(
            TemplateRenderer.Render(revision, values).Body,
            TemplateRenderer.Render(revision, values).Body);
    }

    [Fact]
    public void Nome_com_marcacao_nao_vira_marcacao_no_html()
    {
        var result = TemplateRenderer.Render(
            Revision(),
            new Dictionary<string, string> { ["nome"] = "<script>alert(1)</script>" });

        var html = TemplateRenderer.ToSafeHtml(result.Body!);

        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;script&gt;", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Texto_do_proprio_template_tambem_e_escapado()
    {

        var html = TemplateRenderer.ToSafeHtml("<b>oi</b>");

        Assert.Equal("&lt;b&gt;oi&lt;/b&gt;", html);
    }

    [Fact]
    public void Quebra_de_linha_vira_br()
    {
        Assert.Equal("uma<br>outra", TemplateRenderer.ToSafeHtml("uma\noutra"));
        Assert.Equal("uma<br>outra", TemplateRenderer.ToSafeHtml("uma\r\noutra"));
    }
}
