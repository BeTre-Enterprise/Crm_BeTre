using BeTre.Leads.Application.Communication;
using BeTre.Leads.Application.Communication.Delivery;
using BeTre.Leads.Domain.Leads;

namespace BeTre.Leads.Tests.Communication;

internal sealed class FakeEmailDeliveryChannel : IEmailDeliveryChannel
{
    private readonly Exception? _failWith;

    public FakeEmailDeliveryChannel(Exception? failWith = null) => _failWith = failWith;

    public List<EmailMessage> Delivered { get; } = new();

    public EmailMessage Last => Delivered[^1];

    public Task DeliverAsync(EmailMessage message, CancellationToken ct)
    {
        if (_failWith is not null)
            return Task.FromException(_failWith);

        message.EnsureDeliverable();
        Delivered.Add(message);
        return Task.CompletedTask;
    }
}

public class EmailDeliveryTests
{
    private static readonly InternalRecipients Recipients = new(
        leadNotifications: new[] { "comercial@betre.com.br" },
        accessRequests: new[] { "acessos@betre.com.br" });

    private static (EmailComposer Composer, FakeEmailDeliveryChannel Channel) Build(
        InternalRecipients? recipients = null)
    {
        var channel = new FakeEmailDeliveryChannel();
        return (new EmailComposer(channel, recipients ?? Recipients), channel);
    }

    [Fact]
    public async Task Convite_de_acesso_leva_o_link_e_nao_leva_senha()
    {
        var (composer, channel) = Build();

        await composer.SendAccessInviteAsync(
            "Ana",
            "ana@example.com",
            "https://crm.betre.com.br/definir-senha?token=abc",
            new DateTime(2026, 9, 1, 12, 0, 0, DateTimeKind.Utc),
            CancellationToken.None);

        var sent = channel.Last;
        Assert.Equal("ana@example.com", Assert.Single(sent.To).Address);
        Assert.Contains("definir-senha?token=abc", sent.TextBody);
        Assert.Contains("01/09/2026 12:00", sent.TextBody);
        Assert.DoesNotContain("senha:", sent.TextBody, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Pedido_de_acesso_vai_para_a_equipe_e_responde_para_quem_pediu()
    {
        var (composer, channel) = Build();

        await composer.SendAccessRequestAsync(
            "Bruno",
            "bruno@example.com",
            "Empresa X",
            "Preciso de acesso",
            CancellationToken.None);

        var sent = channel.Last;
        Assert.Equal("acessos@betre.com.br", Assert.Single(sent.To).Address);

        Assert.Equal("bruno@example.com", Assert.Single(sent.ReplyTo).Address);
    }

    [Fact]
    public async Task Proposta_leva_o_pdf_como_anexo_e_o_corpo_como_html()
    {
        var (composer, channel) = Build();

        await composer.SendProposalAsync(
            new[] { "cliente@example.com", "CLIENTE@example.com" },
            "Proposta 001",
            "<p>Segue proposta</p>",
            new byte[] { 1, 2, 3 },
            "proposta-001.pdf",
            CancellationToken.None);

        var sent = channel.Last;

        Assert.Single(sent.To);

        Assert.Equal("<p>Segue proposta</p>", sent.HtmlBody);
        var attachment = Assert.Single(sent.Attachments);
        Assert.Equal("proposta-001.pdf", attachment.FileName);
        Assert.Equal("application/pdf", attachment.ContentType);
    }

    [Fact]
    public async Task Proposta_sem_pdf_nao_anexa_arquivo_vazio()
    {
        var (composer, channel) = Build();

        await composer.SendProposalAsync(
            new[] { "cliente@example.com" },
            "Proposta 002",
            "<p>Segue proposta</p>",
            Array.Empty<byte>(),
            "proposta-002.pdf",
            CancellationToken.None);

        Assert.Empty(channel.Last.Attachments);
    }

    [Fact]
    public async Task Aviso_de_lead_novo_vai_para_a_lista_interna_com_os_dados_do_lead()
    {
        var (composer, channel) = Build();
        var lead = NewLead();

        await composer.SendTeamNotificationAsync(lead, CancellationToken.None);

        var sent = channel.Last;
        Assert.Equal("comercial@betre.com.br", Assert.Single(sent.To).Address);
        Assert.Contains(lead.Name, sent.Subject);
        Assert.Contains(lead.Id.ToString(), sent.TextBody);
    }

    [Fact]
    public async Task Resposta_automatica_vai_para_quem_escreveu()
    {
        var (composer, channel) = Build();
        var lead = NewLead();

        await composer.SendAutoReplyAsync(lead, CancellationToken.None);

        Assert.Equal(lead.Email.ToString(), Assert.Single(channel.Last.To).Address);
    }

    [Fact]
    public async Task Lista_interna_vazia_falha_como_configuracao_e_nao_entrega_para_ninguem()
    {
        var (composer, channel) = Build(new InternalRecipients(
            leadNotifications: Array.Empty<string>(),
            accessRequests: new[] { "acessos@betre.com.br" }));

        var ex = await Assert.ThrowsAsync<EmailDeliveryException>(
            () => composer.SendTeamNotificationAsync(NewLead(), CancellationToken.None));

        Assert.Equal(EmailDeliveryFailure.Configuration, ex.Failure);

        Assert.Empty(channel.Delivered);
    }

    [Fact]
    public async Task Lista_interna_so_com_espacos_conta_como_vazia()
    {
        var (composer, _) = Build(new InternalRecipients(
            leadNotifications: new[] { "  ", "" },
            accessRequests: new[] { "acessos@betre.com.br" }));

        var ex = await Assert.ThrowsAsync<EmailDeliveryException>(
            () => composer.SendTeamNotificationAsync(NewLead(), CancellationToken.None));

        Assert.Equal(EmailDeliveryFailure.Configuration, ex.Failure);
    }

    [Theory]
    [InlineData(EmailDeliveryFailure.Transient, true)]
    [InlineData(EmailDeliveryFailure.Permanent, false)]
    [InlineData(EmailDeliveryFailure.Configuration, false)]
    public void Somente_falha_transitoria_e_segura_para_retry(
        EmailDeliveryFailure failure,
        bool retryable)
    {
        var ex = new EmailDeliveryException(failure, "falhou");

        Assert.Equal(retryable, ex.IsRetryable);
    }

    [Fact]
    public async Task Falha_do_canal_sobe_para_quem_chamou_sem_ser_engolida()
    {
        var channel = new FakeEmailDeliveryChannel(
            new EmailDeliveryException(EmailDeliveryFailure.Permanent, "caixa inexistente"));
        var composer = new EmailComposer(channel, Recipients);

        var ex = await Assert.ThrowsAsync<EmailDeliveryException>(
            () => composer.SendPasswordResetAsync(
                "Ana",
                "ana@example.com",
                "https://crm.betre.com.br/reset",
                CancellationToken.None));

        Assert.False(ex.IsRetryable);
    }

    [Fact]
    public void Mensagem_sem_destinatario_e_recusada_na_composicao()
    {
        var message = new EmailMessage
        {
            To = Array.Empty<EmailRecipient>(),
            Subject = "Assunto",
            TextBody = "Corpo",
        };

        var ex = Assert.Throws<EmailDeliveryException>(message.EnsureDeliverable);
        Assert.Equal(EmailDeliveryFailure.Permanent, ex.Failure);
    }

    [Fact]
    public void Mensagem_sem_corpo_nenhum_e_recusada_na_composicao()
    {
        var message = new EmailMessage
        {
            To = new[] { EmailRecipient.Parse("ana@example.com") },
            Subject = "Assunto",
        };

        var ex = Assert.Throws<EmailDeliveryException>(message.EnsureDeliverable);
        Assert.Equal(EmailDeliveryFailure.Permanent, ex.Failure);
    }

    [Fact]
    public void Mensagem_sem_assunto_e_recusada_na_composicao()
    {
        var message = new EmailMessage
        {
            To = new[] { EmailRecipient.Parse("ana@example.com") },
            Subject = "   ",
            TextBody = "Corpo",
        };

        var ex = Assert.Throws<EmailDeliveryException>(message.EnsureDeliverable);
        Assert.Equal(EmailDeliveryFailure.Permanent, ex.Failure);
    }

    [Fact]
    public void Existe_uma_unica_fronteira_de_entrega_de_email()
    {

        var deliveryPorts = typeof(IEmailDeliveryChannel).Assembly
            .GetTypes()
            .Where(t => t.IsInterface && t.Name.Contains("Email", StringComparison.Ordinal))
            .Where(t => t.GetMethods().Any(m =>
                m.GetParameters().Any(p => p.ParameterType == typeof(EmailMessage))))
            .Select(t => t.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(new[] { nameof(IEmailDeliveryChannel) }, deliveryPorts);
    }

    [Fact]
    public void A_application_nao_conhece_smtp()
    {

        var applicationTypes = typeof(EmailComposer).Assembly
            .GetTypes()
            .Where(t => t.FullName is { } name
                && (name.Contains("Smtp", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("HostGator", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("MailKit", StringComparison.OrdinalIgnoreCase)))
            .Select(t => t.FullName!)
            .ToArray();

        Assert.Empty(applicationTypes);
    }

    private static Lead NewLead() => Lead.Create(new LeadCreateParams(
        Name: "Carla",
        Email: "carla@example.com",
        Message: "Gostaria de um orcamento",
        ConsentAccepted: true,
        ConsentVersion: "v1",
        Phone: "11999999999",
        Company: "Empresa Y",
        Subject: "Orcamento",
        Service: "Consultoria",
        Source: "landing",
        Lang: "pt-BR",
        UtmSource: null,
        UtmMedium: null,
        UtmCampaign: null,
        UtmTerm: null,
        UtmContent: null,
        PagePath: "/contato",
        PageReferrer: null,
        ClientIp: "10.0.0.1",
        ClientUserAgent: "Test UA",
        CaptchaProvider: "turnstile",
        CaptchaScore: 0.9m,
        SpamScore: null));
}
