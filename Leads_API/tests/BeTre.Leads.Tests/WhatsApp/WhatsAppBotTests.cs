using System.Security.Cryptography;
using System.Text;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Application.Modules.Activities.Interfaces;
using BeTre.Leads.Application.Modules.Leads.Interfaces;
using BeTre.Leads.Application.Modules.Notifications;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Application.UseCases.WhatsApp;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.Notifications;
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

        c.State.Should().Be(WhatsAppConversationState.AskingTopic);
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
        var flow = NewFlow();
        flow.Advance(c, "sim", Now);
        flow.Advance(c, "site", Now);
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
        public readonly List<Guid> Team = new() { Guid.Parse("11111111-1111-1111-1111-111111111111") };

        public Task<bool> MessageAlreadyProcessedAsync(string externalId, CancellationToken ct)
            => Task.FromResult(Messages.Contains(externalId));

        public Task AddProcessedMessageAsync(WhatsAppProcessedMessage message, CancellationToken ct)
        {
            Messages.Add(message.ExternalId);
            return Task.CompletedTask;
        }

        public Task<WhatsAppConversation?> GetByPhoneAsync(string phone, CancellationToken ct)
            => Task.FromResult(Conversations.FirstOrDefault(c => c.Phone == phone));

        public Task<WhatsAppConversation?> GetByLeadIdAsync(Guid leadId, CancellationToken ct)
            => Task.FromResult(Conversations.FirstOrDefault(c => c.LeadId == leadId));

        public Task AddAsync(WhatsAppConversation conversation, CancellationToken ct)
        {
            Conversations.Add(conversation);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Guid>> GetTeamRecipientsAsync(Guid? leadId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<Guid>>(Team);

        public Task<IReadOnlyList<WhatsAppMessageView>> GetLeadMessagesAsync(Guid leadId, int take, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<WhatsAppMessageView>>(Array.Empty<WhatsAppMessageView>());
    }

    private sealed class Harness
    {
        public readonly FakeRepository Repo = new();
        public readonly Mock<ILeadRepository> Leads = new();
        public readonly Mock<IUnitOfWork> Uow = new();
        public readonly Mock<IWhatsAppChannel> Channel = new();
        public readonly Mock<IEmailSender> Email = new();
        public readonly Mock<IAuditWriter> Audit = new();
        public readonly Mock<IActivityRepository> Activities = new();
        public readonly Mock<INotificationDispatcher> Notifications = new();
        public readonly List<Lead> CreatedLeads = new();
        public readonly List<Activity> CreatedActivities = new();
        public readonly List<NotificationDispatchRequest> Dispatched = new();
        public readonly List<string> Sent = new();
        public readonly List<IReadOnlyList<WhatsAppButton>?> SentButtons = new();
        public WhatsAppInboundHandler Handler { get; }

        public Harness(WhatsAppBotSettings? settings = null)
        {
            Uow.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
            Leads.Setup(l => l.AddAsync(It.IsAny<Lead>(), It.IsAny<CancellationToken>()))
                .Callback<Lead, CancellationToken>((l, _) => CreatedLeads.Add(l))
                .Returns(Task.CompletedTask);
            Channel.Setup(c => c.SendTextAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, string, CancellationToken>((_, t, _) => { Sent.Add(t); SentButtons.Add(null); })
                .Returns(Task.CompletedTask);
            Channel.Setup(c => c.SendButtonsAsync(It.IsAny<string>(), It.IsAny<string>(),
                    It.IsAny<IReadOnlyList<WhatsAppButton>>(), It.IsAny<CancellationToken>()))
                .Callback<string, string, IReadOnlyList<WhatsAppButton>, CancellationToken>((_, t, b, _) =>
                {
                    Sent.Add(t);
                    SentButtons.Add(b);
                })
                .Returns(Task.CompletedTask);
            Activities.Setup(a => a.AddAsync(It.IsAny<Activity>(), It.IsAny<CancellationToken>()))
                .Callback<Activity, CancellationToken>((a, _) => CreatedActivities.Add(a))
                .Returns(Task.CompletedTask);
            Notifications.Setup(n => n.DispatchAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>()))
                .Callback<NotificationDispatchRequest, CancellationToken>((r, _) => Dispatched.Add(r))
                .ReturnsAsync((Notification?)null);

            var log = new WhatsAppLeadLog(Activities.Object, Repo, Notifications.Object, NullLogger<WhatsAppLeadLog>.Instance);
            Handler = new WhatsAppInboundHandler(
                Repo, Leads.Object, Uow.Object, Channel.Object, Email.Object, Audit.Object, log,
                settings ?? Settings, Time, NullLogger<WhatsAppInboundHandler>.Instance);
        }

        public MutableTime Time { get; } = new();

        public Task<WhatsAppInboundResult> Say(string id, string text, string phone = "5541999990000", string phoneNumberId = PhoneNumberId)
            => Send(id, "text", text, phone, phoneNumberId);

        public Task<WhatsAppInboundResult> Send(string id, string type, string? text, string phone = "5541999990000", string phoneNumberId = PhoneNumberId)
            => Handler.HandleAsync(
                new[] { new WhatsAppInboundMessage(id, phoneNumberId, phone, type, text) },
                CancellationToken.None);

        public async Task CompleteLeadAsync()
        {
            foreach (var (id, text) in new[]
                     {
                         ("m1", "oi"), ("m2", "sim"), ("m2b", "site"), ("m3", "Maria"), ("m4", "Empresa"),
                         ("m5", "m@e.com.br"), ("m6", "Preciso de ajuda")
                     })
                await Say(id, text);
        }
    }

    private sealed class MutableTime : TimeProvider
    {
        public DateTime Current { get; set; } = Now;
        public override DateTimeOffset GetUtcNow() => new(Current, TimeSpan.Zero);
    }

    [Fact]
    public async Task Primeiro_contato_recebe_saudacao_com_botoes_e_cria_conversa()
    {
        var h = new Harness();

        var result = await h.Say("m1", "oi");

        result.Processed.Should().Be(1);
        h.Repo.Conversations.Should().ContainSingle();
        h.Sent.Should().ContainSingle().Which.Should().Contain("atendimento automático");
        h.SentButtons.Single()!.Select(b => b.Id).Should().Equal("sim", "nao");
        h.CreatedLeads.Should().BeEmpty();
    }

    [Fact]
    public async Task Toque_nos_botoes_conduz_o_roteiro()
    {
        var h = new Harness();
        await h.Say("m1", "oi");

        await h.Send("m2", "interactive", "sim");
        h.Repo.Conversations.Single().State.Should().Be(WhatsAppConversationState.AskingTopic);
        h.SentButtons.Last()!.Select(b => b.Id).Should().Equal("site", "sistema", "outro");

        await h.Send("m3", "interactive", "sistema");
        var c = h.Repo.Conversations.Single();
        c.State.Should().Be(WhatsAppConversationState.AskingName);
        c.Topic.Should().Be(WhatsAppTopic.System);
        h.SentButtons.Last().Should().BeNull();
    }

    [Fact]
    public async Task Assunto_escrito_tambem_e_aceito_e_resposta_estranha_repete_os_botoes()
    {
        var h = new Harness();
        await h.Say("m1", "oi");
        await h.Say("m2", "sim");

        await h.Say("m3", "banana");
        h.Repo.Conversations.Single().State.Should().Be(WhatsAppConversationState.AskingTopic);
        h.SentButtons.Last().Should().NotBeNull();

        await h.Say("m4", "quero um site novo");
        h.Repo.Conversations.Single().Topic.Should().Be(WhatsAppTopic.Website);
    }

    [Fact]
    public async Task Botoes_respeitam_os_limites_da_Meta()
    {
        var h = new Harness();
        await h.Say("m1", "oi");
        await h.Say("m2", "sim");

        foreach (var buttons in h.SentButtons.Where(b => b is not null))
        {
            buttons!.Count.Should().BeInRange(1, WhatsAppButton.MaxButtons);
            buttons.Should().OnlyContain(b => b.Title.Length <= WhatsAppButton.MaxTitleLength);
        }

        h.Sent.Should().OnlyContain(t => t.Length <= 1024);
    }

    [Fact]
    public async Task Depois_do_encaminhamento_registra_no_lead_avisa_a_equipe_e_confirma_uma_vez()
    {
        var h = new Harness();
        await h.CompleteLeadAsync();
        var leadId = h.CreatedLeads.Single().Id;
        var sentBefore = h.Sent.Count;

        await h.Say("m7", "alguém aí?");
        await h.Say("m8", "mais uma coisa");

        h.CreatedActivities.Should().HaveCount(2);
        h.CreatedActivities.Should().OnlyContain(a => a.LeadId == leadId
                                                      && a.Subject == WhatsAppLeadLog.InboundSubject);
        h.CreatedActivities[0].Body.Should().Be("alguém aí?");
        h.Dispatched.Should().HaveCount(2)
            .And.OnlyContain(d => d.Type == NotificationCatalog.WhatsAppMessageReceived && d.RelatedEntityId == leadId);

        h.Sent.Count.Should().Be(sentBefore + 1, "a confirmacao automatica sai no maximo a cada 12 horas");
        h.Sent.Last().Should().Contain("Recebemos a sua mensagem");
        h.CreatedLeads.Should().ContainSingle();
    }

    [Fact]
    public async Task Confirmacao_automatica_volta_depois_de_12_horas()
    {
        var h = new Harness();
        await h.CompleteLeadAsync();
        await h.Say("m7", "oi");
        var sentBefore = h.Sent.Count;

        h.Time.Current = Now.AddHours(13);
        await h.Say("m8", "oi de novo");

        h.Sent.Count.Should().Be(sentBefore + 1);
    }

    [Fact]
    public async Task Midia_depois_do_encaminhamento_vira_aviso_no_lead()
    {
        var h = new Harness();
        await h.CompleteLeadAsync();

        await h.Send("m7", "image", null);

        h.CreatedActivities.Single().Body.Should().Contain("uma foto");
    }

    [Fact]
    public async Task Parar_depois_do_encaminhamento_registra_opt_out_e_confirma()
    {
        var h = new Harness();
        await h.CompleteLeadAsync();

        await h.Say("m7", "PARAR");

        var c = h.Repo.Conversations.Single();
        c.State.Should().Be(WhatsAppConversationState.HandedOff);
        c.OptedOutAt.Should().Be(Now);
        h.CreatedActivities.Single().Body.Should().Contain("não receber mais mensagens");
        h.Sent.Last().Should().Contain("não vamos mais enviar mensagens");
        h.Dispatched.Last().Discriminator.Should().Be("optout", "o pedido de parar nao pode sumir no agrupamento de 15 minutos");
    }

    [Fact]
    public async Task Cliente_que_volta_a_escrever_depois_do_opt_out_reabre_a_conversa()
    {
        var h = new Harness();
        await h.CompleteLeadAsync();
        await h.Say("m7", "parar");

        await h.Say("m8", "mudei de ideia, quero conversar");

        h.Repo.Conversations.Single().OptedOutAt.Should().BeNull();
    }

    [Fact]
    public async Task Falha_de_envio_avisa_a_equipe_no_CRM()
    {
        var h = new Harness();
        h.Channel.Setup(c => c.SendButtonsAsync(It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<IReadOnlyList<WhatsAppButton>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new WhatsAppSendException(401, "Unauthorized"));

        var result = await h.Say("m1", "oi");

        result.Failed.Should().Be(0);
        var alert = h.Dispatched.Should().ContainSingle().Subject;
        alert.Type.Should().Be(NotificationCatalog.WhatsAppDeliveryFailed);
        alert.Message.Should().Contain("token");
        alert.Message.Should().NotContain("5541999990000");
        alert.RelatedEntityId.Should().Be(WhatsAppLeadLog.ChannelAlertId, "token vencido e problema do canal, nao da conversa");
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
                     ("m1", "oi"), ("m2", "sim"), ("m2b", "sistema"), ("m3", "Maria"), ("m4", "Empresa"),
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
