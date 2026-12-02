using System.Security.Cryptography;
using System.Text;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Application.Modules.Leads.Interfaces;
using BeTre.Leads.Application.UseCases.WhatsApp;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.WhatsApp;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BeTre.Leads.Tests.WhatsApp;

public sealed class WhatsAppBotTests
{
    private const string PhoneNumberId = "538148179379215";
    private const string Secret = "segredo-de-teste";
    private static readonly DateTime Now = new(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

    private static readonly WhatsAppBotSettings Settings = new(
        Enabled: true,
        PhoneNumberId: PhoneNumberId,
        VerifyToken: "verify",
        AppSecret: Secret,
        PrivacyNoticeUrl: "https://exemplo.test/privacidade",
        ConsentVersion: "wa-2026-12");

    // ---------- assinatura ----------

    private static string Sign(byte[] body, string secret)
        => "sha256=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body)).ToLowerInvariant();

    [Fact]
    public void Assinatura_valida_e_aceita()
    {
        var body = Encoding.UTF8.GetBytes("{\"a\":1}");
        WhatsAppSignatureValidator.IsValid(body, Sign(body, Secret), Secret).Should().BeTrue();
    }

    [Fact]
    public void Assinatura_com_segredo_errado_e_recusada()
    {
        var body = Encoding.UTF8.GetBytes("{\"a\":1}");
        WhatsAppSignatureValidator.IsValid(body, Sign(body, "outro"), Secret).Should().BeFalse();
    }

    [Fact]
    public void Assinatura_com_corpo_alterado_e_recusada()
    {
        var body = Encoding.UTF8.GetBytes("{\"a\":1}");
        var header = Sign(body, Secret);
        WhatsAppSignatureValidator.IsValid(Encoding.UTF8.GetBytes("{\"a\":2}"), header, Secret).Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("sha256=")]
    [InlineData("sha1=abc")]
    [InlineData("abc")]
    public void Assinatura_ausente_ou_malformada_e_recusada(string? header)
    {
        WhatsAppSignatureValidator.IsValid(Encoding.UTF8.GetBytes("{}"), header, Secret).Should().BeFalse();
    }

    [Fact]
    public void Assinatura_com_segredo_vazio_e_recusada()
    {
        var body = Encoding.UTF8.GetBytes("{}");
        WhatsAppSignatureValidator.IsValid(body, Sign(body, ""), "").Should().BeFalse();
    }

    // ---------- parser ----------

    private static byte[] Payload(string messagesJson)
        => Encoding.UTF8.GetBytes(
            "{\"object\":\"whatsapp_business_account\",\"entry\":[{\"changes\":[{\"value\":{" +
            $"\"metadata\":{{\"phone_number_id\":\"{PhoneNumberId}\"}}," +
            messagesJson + "}}]}]}");

    [Fact]
    public void Parser_extrai_mensagem_de_texto()
    {
        var body = Payload("\"messages\":[{\"id\":\"wamid.1\",\"from\":\"5541999990000\",\"type\":\"text\",\"text\":{\"body\":\"oi\"}}]");

        var result = WhatsAppWebhookParser.Parse(body);

        result.Should().ContainSingle();
        result[0].Id.Should().Be("wamid.1");
        result[0].From.Should().Be("5541999990000");
        result[0].Text.Should().Be("oi");
        result[0].PhoneNumberId.Should().Be(PhoneNumberId);
    }

    [Fact]
    public void Parser_mantem_tipo_nao_texto_sem_corpo()
    {
        var body = Payload("\"messages\":[{\"id\":\"wamid.2\",\"from\":\"5541999990000\",\"type\":\"image\"}]");

        var result = WhatsAppWebhookParser.Parse(body);

        result.Should().ContainSingle();
        result[0].Type.Should().Be("image");
        result[0].Text.Should().BeNull();
    }

    [Fact]
    public void Parser_ignora_notificacao_de_status()
    {
        var body = Payload("\"statuses\":[{\"id\":\"wamid.3\",\"status\":\"delivered\"}]");
        WhatsAppWebhookParser.Parse(body).Should().BeEmpty();
    }

    [Fact]
    public void Parser_tolera_estruturas_inesperadas()
    {
        WhatsAppWebhookParser.Parse(Encoding.UTF8.GetBytes("{}")).Should().BeEmpty();
        WhatsAppWebhookParser.Parse(Encoding.UTF8.GetBytes("{\"entry\":\"x\"}")).Should().BeEmpty();
        WhatsAppWebhookParser.Parse(Encoding.UTF8.GetBytes("{\"entry\":[{\"changes\":[{\"value\":{\"messages\":[{\"x\":1}]}}]}]}"))
            .Should().BeEmpty();
    }

    // ---------- roteiro ----------

    private static WhatsAppConversation NewConversation() => WhatsAppConversation.Start("5541999990000", Now);

    private static WhatsAppConversationFlow NewFlow() => new(Settings);

    [Fact]
    public void Saudacao_traz_aviso_automatico_e_link_de_privacidade()
    {
        var reply = NewFlow().Greeting().Replies.Single();

        reply.Should().Contain("atendimento automático");
        reply.Should().Contain("https://exemplo.test/privacidade");
        reply.Should().Contain("SIM ou NÃO");
    }

    [Theory]
    [InlineData("sim")]
    [InlineData("Sim!")]
    [InlineData("  SIM  ")]
    [InlineData("pode")]
    [InlineData("Aceito.")]
    public void Consentimento_afirmativo_avanca(string text)
    {
        var c = NewConversation();
        NewFlow().Advance(c, text, Now);

        c.State.Should().Be(WhatsAppConversationState.AskingName);
        c.ConsentVersion.Should().Be("wa-2026-12");
        c.ConsentAcceptedAt.Should().Be(Now);
    }

    [Theory]
    [InlineData("não")]
    [InlineData("Nao")]
    [InlineData("parar")]
    public void Consentimento_negado_encerra_sem_guardar_dados(string text)
    {
        var c = NewConversation();
        var result = NewFlow().Advance(c, text, Now);

        c.State.Should().Be(WhatsAppConversationState.Closed);
        c.ConsentAcceptedAt.Should().BeNull();
        c.ConsentVersion.Should().BeNull();
        result.ReadyToCreateLead.Should().BeFalse();
    }

    [Fact]
    public void Resposta_ambigua_no_consentimento_repete_a_pergunta()
    {
        var c = NewConversation();
        var result = NewFlow().Advance(c, "talvez", Now);

        c.State.Should().Be(WhatsAppConversationState.AwaitingConsent);
        result.Replies.Single().Should().Contain("SIM ou NÃO");
    }

    [Fact]
    public void Nao_coleta_dados_antes_do_consentimento()
    {
        var c = NewConversation();
        NewFlow().Advance(c, "Maria Silva", Now);

        c.Name.Should().BeNull();
        c.State.Should().Be(WhatsAppConversationState.AwaitingConsent);
    }

    private static WhatsAppConversation ConsentedConversation()
    {
        var c = NewConversation();
        NewFlow().Advance(c, "sim", Now);
        return c;
    }

    [Fact]
    public void Roteiro_completo_chega_ao_lead()
    {
        var flow = NewFlow();
        var c = ConsentedConversation();

        flow.Advance(c, "Maria Silva", Now);
        c.State.Should().Be(WhatsAppConversationState.AskingCompany);

        flow.Advance(c, "Silva & Cia", Now);
        c.State.Should().Be(WhatsAppConversationState.AskingEmail);

        flow.Advance(c, "maria@silva.com.br", Now);
        c.State.Should().Be(WhatsAppConversationState.AskingNeed);

        var result = flow.Advance(c, "Preciso de um site institucional", Now);

        result.ReadyToCreateLead.Should().BeTrue();
        c.Name.Should().Be("Maria Silva");
        c.Company.Should().Be("Silva & Cia");
        c.Email.Should().Be("maria@silva.com.br");
        c.Need.Should().Be("Preciso de um site institucional");
    }

    [Theory]
    [InlineData("sem arroba")]
    [InlineData("a@b")]
    [InlineData("maria @silva.com")]
    [InlineData("12345")]
    public void Email_invalido_nao_avanca(string text)
    {
        var flow = NewFlow();
        var c = ConsentedConversation();
        flow.Advance(c, "Maria", Now);
        flow.Advance(c, "Empresa", Now);

        var result = flow.Advance(c, text, Now);

        c.State.Should().Be(WhatsAppConversationState.AskingEmail);
        c.Email.Should().BeNull();
        result.Replies.Single().Should().Contain("e-mail");
    }

    [Fact]
    public void Nome_so_com_numeros_nao_avanca()
    {
        var c = ConsentedConversation();
        NewFlow().Advance(c, "12345", Now);

        c.State.Should().Be(WhatsAppConversationState.AskingName);
    }

    [Fact]
    public void Parar_no_meio_apaga_os_dados_parciais()
    {
        var flow = NewFlow();
        var c = ConsentedConversation();
        flow.Advance(c, "Maria Silva", Now);
        flow.Advance(c, "Empresa", Now);

        flow.Advance(c, "parar", Now);

        c.State.Should().Be(WhatsAppConversationState.Closed);
        c.Name.Should().BeNull();
        c.Company.Should().BeNull();
        c.ConsentAcceptedAt.Should().BeNull();
    }

    [Fact]
    public void Pedido_de_atendente_repete_a_pergunta_sem_sair_do_roteiro()
    {
        var flow = NewFlow();
        var c = ConsentedConversation();

        var result = flow.Advance(c, "quero falar com um atendente", Now);

        c.State.Should().Be(WhatsAppConversationState.AskingName);
        result.Replies.Should().HaveCount(2);
    }

    [Fact]
    public void Caracteres_de_controle_sao_removidos()
    {
        var c = ConsentedConversation();
        NewFlow().Advance(c, "Maria\u0000 Silva\n", Now);

        c.Name.Should().Be("Maria Silva");
    }

    // ---------- tratador ----------

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(Now, TimeSpan.Zero);
    }

    private sealed class FakeRepository : IWhatsAppConversationRepository
    {
        public readonly List<WhatsAppConversation> Conversations = new();
        public readonly HashSet<string> Messages = new();

        public Task<bool> MessageAlreadyProcessedAsync(string externalId, CancellationToken ct)
            => Task.FromResult(Messages.Contains(externalId));

        public Task AddProcessedMessageAsync(WhatsAppProcessedMessage message, CancellationToken ct)
        {
            Messages.Add(message.ExternalId);
            return Task.CompletedTask;
        }

        public Task<WhatsAppConversation?> GetByPhoneAsync(string phone, CancellationToken ct)
            => Task.FromResult(Conversations.FirstOrDefault(c => c.Phone == phone));

        public Task AddAsync(WhatsAppConversation conversation, CancellationToken ct)
        {
            Conversations.Add(conversation);
            return Task.CompletedTask;
        }
    }

    private sealed class Harness
    {
        public readonly FakeRepository Repo = new();
        public readonly Mock<ILeadRepository> Leads = new();
        public readonly Mock<IUnitOfWork> Uow = new();
        public readonly Mock<IWhatsAppChannel> Channel = new();
        public readonly Mock<IEmailSender> Email = new();
        public readonly Mock<IAuditWriter> Audit = new();
        public readonly List<Lead> CreatedLeads = new();
        public readonly List<string> Sent = new();
        public WhatsAppInboundHandler Handler { get; }

        public Harness(WhatsAppBotSettings? settings = null)
        {
            Uow.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
            Leads.Setup(l => l.AddAsync(It.IsAny<Lead>(), It.IsAny<CancellationToken>()))
                .Callback<Lead, CancellationToken>((l, _) => CreatedLeads.Add(l))
                .Returns(Task.CompletedTask);
            Channel.Setup(c => c.SendTextAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, string, CancellationToken>((_, t, _) => Sent.Add(t))
                .Returns(Task.CompletedTask);

            Handler = new WhatsAppInboundHandler(
                Repo, Leads.Object, Uow.Object, Channel.Object, Email.Object, Audit.Object,
                settings ?? Settings, new FixedTime(), NullLogger<WhatsAppInboundHandler>.Instance);
        }

        public Task<WhatsAppInboundResult> Say(string id, string text, string phone = "5541999990000", string phoneNumberId = PhoneNumberId)
            => Handler.HandleAsync(
                new[] { new WhatsAppInboundMessage(id, phoneNumberId, phone, "text", text) },
                CancellationToken.None);
    }

    [Fact]
    public async Task Primeiro_contato_recebe_saudacao_e_cria_conversa()
    {
        var h = new Harness();

        var result = await h.Say("m1", "oi");

        result.Processed.Should().Be(1);
        h.Repo.Conversations.Should().ContainSingle();
        h.Sent.Should().ContainSingle().Which.Should().Contain("atendimento automático");
        h.CreatedLeads.Should().BeEmpty();
    }

    [Fact]
    public async Task Conversa_completa_cria_lead_avisa_a_equipe_e_encaminha()
    {
        var h = new Harness();

        await h.Say("m1", "oi");
        await h.Say("m2", "sim");
        await h.Say("m3", "Maria Silva");
        await h.Say("m4", "Silva & Cia");
        await h.Say("m5", "maria@silva.com.br");
        var last = await h.Say("m6", "Preciso de um site");

        last.Failed.Should().Be(0);

        var lead = h.CreatedLeads.Should().ContainSingle().Subject;
        lead.Name.Should().Be("Maria Silva");
        lead.Source.Should().Be("whatsapp");
        lead.Phone.Should().Be("+5541999990000");
        lead.Company.Should().Be("Silva & Cia");
        lead.Message.Should().Be("Preciso de um site");
        lead.CaptchaProvider.Should().Be("whatsapp");
        lead.Consent.Accepted.Should().BeTrue();

        h.Email.Verify(e => e.SendTeamNotificationAsync(lead, It.IsAny<CancellationToken>()), Times.Once);
        h.Email.Verify(e => e.SendAutoReplyAsync(It.IsAny<Lead>(), It.IsAny<CancellationToken>()), Times.Never);

        var conversation = h.Repo.Conversations.Single();
        conversation.State.Should().Be(WhatsAppConversationState.HandedOff);
        conversation.LeadId.Should().Be(lead.Id);
        conversation.Name.Should().BeNull();
        conversation.Email.Should().BeNull();
        conversation.Need.Should().BeNull();

        h.Sent.Last().Should().Contain("equipe da BeTre vai retornar");
    }

    [Fact]
    public async Task Depois_do_encaminhamento_o_robo_nao_responde_mais()
    {
        var h = new Harness();
        foreach (var (id, text) in new[]
                 {
                     ("m1", "oi"), ("m2", "sim"), ("m3", "Maria"), ("m4", "Empresa"),
                     ("m5", "m@e.com.br"), ("m6", "Preciso de ajuda")
                 })
            await h.Say(id, text);

        var sentBefore = h.Sent.Count;
        await h.Say("m7", "alguém aí?");

        h.Sent.Count.Should().Be(sentBefore);
        h.CreatedLeads.Should().ContainSingle();
    }

    [Fact]
    public async Task Mensagem_repetida_nao_duplica_nada()
    {
        var h = new Harness();

        await h.Say("m1", "oi");
        var again = await h.Say("m1", "oi");

        again.Skipped.Should().Be(1);
        again.Processed.Should().Be(0);
        h.Sent.Should().HaveCount(1);
        h.Repo.Conversations.Should().ContainSingle();
    }

    [Fact]
    public async Task Recusa_de_consentimento_nao_grava_lead()
    {
        var h = new Harness();

        await h.Say("m1", "oi");
        await h.Say("m2", "não");

        h.CreatedLeads.Should().BeEmpty();
        h.Repo.Conversations.Single().State.Should().Be(WhatsAppConversationState.Closed);
    }

    [Fact]
    public async Task Depois_de_encerrada_uma_nova_mensagem_reinicia_o_pedido_de_consentimento()
    {
        var h = new Harness();

        await h.Say("m1", "oi");
        await h.Say("m2", "não");
        await h.Say("m3", "voltei");

        h.Repo.Conversations.Single().State.Should().Be(WhatsAppConversationState.AwaitingConsent);
        h.Sent.Last().Should().Contain("SIM ou NÃO");
    }

    [Fact]
    public async Task Mensagem_de_outro_numero_da_empresa_e_ignorada()
    {
        var h = new Harness();

        var result = await h.Say("m1", "oi", phoneNumberId: "999");

        result.Skipped.Should().Be(1);
        h.Repo.Conversations.Should().BeEmpty();
        h.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Robo_desligado_nao_processa_nem_responde()
    {
        var h = new Harness(WhatsAppBotSettings.Disabled);

        var result = await h.Say("m1", "oi");

        result.Processed.Should().Be(0);
        h.Repo.Conversations.Should().BeEmpty();
        h.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Tipo_nao_suportado_recebe_aviso_sem_avancar_o_roteiro()
    {
        var h = new Harness();
        await h.Say("m1", "oi");

        await h.Handler.HandleAsync(
            new[] { new WhatsAppInboundMessage("m2", PhoneNumberId, "5541999990000", "audio", null) },
            CancellationToken.None);

        h.Repo.Conversations.Single().State.Should().Be(WhatsAppConversationState.AwaitingConsent);
        h.Sent.Last().Should().Contain("mensagens de texto");
    }

    [Fact]
    public async Task Falha_do_envio_pela_Meta_nao_derruba_o_processamento()
    {
        var h = new Harness();
        h.Channel.Setup(c => c.SendTextAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("falha"));

        var result = await h.Say("m1", "oi");

        result.Failed.Should().Be(0);
        result.Processed.Should().Be(1);
        h.Repo.Conversations.Should().ContainSingle();
    }

    [Fact]
    public async Task Falha_ao_avisar_a_equipe_nao_desfaz_o_lead()
    {
        var h = new Harness();
        h.Email.Setup(e => e.SendTeamNotificationAsync(It.IsAny<Lead>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("smtp fora"));

        foreach (var (id, text) in new[]
                 {
                     ("m1", "oi"), ("m2", "sim"), ("m3", "Maria"), ("m4", "Empresa"),
                     ("m5", "m@e.com.br"), ("m6", "Preciso de ajuda")
                 })
            await h.Say(id, text);

        h.CreatedLeads.Should().ContainSingle();
        h.Repo.Conversations.Single().State.Should().Be(WhatsAppConversationState.HandedOff);
    }

    [Fact]
    public async Task Falha_de_persistencia_e_reportada_para_a_Meta_reenviar()
    {
        var h = new Harness();
        h.Uow.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("db"));

        var result = await h.Say("m1", "oi");

        result.Failed.Should().Be(1);
        h.Sent.Should().BeEmpty();
    }
}
