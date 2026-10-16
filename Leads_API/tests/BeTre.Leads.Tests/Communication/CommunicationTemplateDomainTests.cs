using BeTre.Leads.Domain.Communication;
using BeTre.Leads.Domain.Communication.Templates;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Tests.Communication;

public class CommunicationTemplateDomainTests
{
    private static CommunicationTemplate NewTemplate(
        CommunicationChannel channel = CommunicationChannel.Email,
        string? subject = "Feliz aniversario, {{ contato.nome }}!",
        string body = "Ola {{ contato.nome }}, a equipe deseja tudo de bom.",
        string[]? variables = null) =>
        CommunicationTemplate.Create(
            code: "aniversario-pessoa",
            name: "Aniversario da pessoa",
            category: CommunicationTemplateCategory.PersonBirthday,
            channel: channel,
            purpose: CommunicationPurpose.CommercialRelationship,
            subject: subject,
            body: body,
            allowedVariables: variables ?? new[] { "contato.nome" },
            actorId: null);

    [Fact]
    public void Template_nasce_inativo_na_revisao_1()
    {
        var template = NewTemplate();

        Assert.False(template.IsActive);
        Assert.Equal(1, template.CurrentRevisionNumber);
        Assert.Single(template.Revisions);
    }

    [Fact]
    public void Ativar_e_desativar_sao_idempotentes()
    {
        var template = NewTemplate();

        template.Activate(null);
        template.Activate(null);
        Assert.True(template.IsActive);

        template.Deactivate(null);
        template.Deactivate(null);
        Assert.False(template.IsActive);
    }

    [Fact]
    public void Variavel_usada_e_nao_declarada_recusa_a_gravacao()
    {

        var ex = Assert.Throws<DomainException>(() => NewTemplate(
            subject: "Oi",
            body: "Ola {{ nmoe }}",
            variables: new[] { "nome" }));

        Assert.Contains("nmoe", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Variavel_declarada_e_nao_usada_e_aceita()
    {

        var template = NewTemplate(
            subject: "Oi",
            body: "Ola {{ contato.nome }}",
            variables: new[] { "contato.nome", "empresa.nome" });

        Assert.Equal(2, template.CurrentRevision().Variables().Count);
    }

    [Theory]
    [InlineData("nome com espaco")]
    [InlineData("1nome")]
    [InlineData("nome;drop")]
    [InlineData("nome()")]
    public void Nome_de_variavel_fora_do_padrao_e_recusado(string name)
    {
        Assert.Throws<DomainException>(() => NewTemplate(
            subject: "Oi",
            body: "Ola mundo",
            variables: new[] { name }));
    }

    [Fact]
    public void Email_sem_assunto_e_recusado()
    {
        Assert.Throws<DomainException>(() => NewTemplate(subject: null, body: "Ola", variables: Array.Empty<string>()));
    }

    [Fact]
    public void WhatsApp_com_assunto_e_recusado()
    {

        Assert.Throws<DomainException>(() => NewTemplate(
            channel: CommunicationChannel.WhatsApp,
            subject: "Assunto",
            body: "Ola",
            variables: Array.Empty<string>()));
    }

    [Fact]
    public void Nova_revisao_nao_apaga_a_anterior()
    {
        var template = NewTemplate();
        var first = template.CurrentRevision();

        template.AddRevision(
            "Parabens, {{ contato.nome }}!",
            "Texto novo para {{ contato.nome }}.",
            new[] { "contato.nome" },
            null);

        Assert.Equal(2, template.CurrentRevisionNumber);
        Assert.Equal(2, template.Revisions.Count);

        var kept = template.Revisions.Single(revision => revision.Number == 1);
        Assert.Equal(first.Body, kept.Body);
    }

    [Fact]
    public void Revisao_nao_tem_metodo_de_escrita()
    {

        var writers = typeof(CommunicationTemplateRevision)
            .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Where(method => !method.IsSpecialName)
            .Where(method => method.DeclaringType == typeof(CommunicationTemplateRevision))
            .Where(method => method.Name != nameof(CommunicationTemplateRevision.Variables))
            .Select(method => method.Name)
            .ToArray();

        Assert.Empty(writers);
    }

    [Fact]
    public void O_codigo_nao_muda_ao_editar_a_identidade()
    {
        var template = NewTemplate();

        template.UpdateIdentity(
            "Outro nome",
            CommunicationTemplateCategory.Relationship,
            CommunicationChannel.Email,
            CommunicationPurpose.Transactional,
            null);

        Assert.Equal("aniversario-pessoa", template.Code);
        Assert.Equal("Outro nome", template.Name);
    }

    [Fact]
    public void A_finalidade_do_template_e_a_mesma_das_preferencias()
    {

        var property = typeof(CommunicationTemplate).GetProperty(nameof(CommunicationTemplate.Purpose))!;

        Assert.Equal(typeof(CommunicationPurpose), property.PropertyType);
    }

    [Fact]
    public void Nao_existe_um_segundo_enum_de_finalidade_no_modulo_de_templates()
    {
        var rival = typeof(CommunicationTemplate).Assembly
            .GetTypes()
            .Where(type => type.IsEnum)
            .Where(type => type.Namespace?.Contains("Communication", StringComparison.Ordinal) == true)
            .Where(type => type != typeof(CommunicationPurpose))
            .Where(type => type.Name.Contains("Purpose", StringComparison.OrdinalIgnoreCase)
                || type.Name.Contains("Finalidade", StringComparison.OrdinalIgnoreCase))
            .Select(type => type.Name)
            .ToArray();

        Assert.Empty(rival);
    }
}
