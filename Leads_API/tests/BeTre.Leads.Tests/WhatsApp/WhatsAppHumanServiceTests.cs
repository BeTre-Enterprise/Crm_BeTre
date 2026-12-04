using System.Net;
using System.Text;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Application.Modules.Activities.Interfaces;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Application.UseCases.WhatsApp;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.WhatsApp;
using BeTre.Leads.Infrastructure.Modules.WhatsApp;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BeTre.Leads.Tests.WhatsApp;

public sealed class WhatsAppHumanServiceTests
{
    private const string PhoneNumberId = "538148179379215";
    private static readonly DateTime Now = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

    private static readonly WhatsAppBotSettings Settings = new(
        Enabled: true,
        PhoneNumberId: PhoneNumberId,
        VerifyToken: "verify",
        AppSecret: "segredo",
        PrivacyNoticeUrl: "https://exemplo.test/privacidade",
        ConsentVersion: "wa-2026-12");

    // ---------- parser: respostas por botao ----------

    private static byte[] Payload(string message)
        => Encoding.UTF8.GetBytes(
            "{\"entry\":[{\"changes\":[{\"value\":{" +
            $"\"metadata\":{{\"phone_number_id\":\"{PhoneNumberId}\"}},\"messages\":[{message}]" +
            "}}]}]}");

    [Fact]
    public void Parser_le_o_id_do_botao_tocado()
    {
        var parsed = WhatsAppWebhookParser.Parse(Payload(
            "{\"id\":\"w1\",\"from\":\"5541999990000\",\"type\":\"interactive\"," +
            "\"interactive\":{\"type\":\"button_reply\",\"button_reply\":{\"id\":\"sim\",\"title\":\"Sim, pode registrar\"}}}"));

        parsed.Single().Text.Should().Be("sim");
        parsed.Single().HasText.Should().BeTrue();
    }

    [Fact]
    public void Parser_le_o_payload_de_botao_de_modelo()
    {
        var parsed = WhatsAppWebhookParser.Parse(Payload(
            "{\"id\":\"w2\",\"from\":\"5541999990000\",\"type\":\"button\",\"button\":{\"payload\":\"parar\",\"text\":\"Parar\"}}"));

        parsed.Single().Text.Should().Be("parar");
    }

    // ---------- conversa: janela de 24 h ----------

    [Fact]
    public void Janela_de_atendimento_fecha_24_horas_depois_da_ultima_mensagem_do_cliente()
    {
        var c = WhatsAppConversation.Start("5541999990000", Now);
        c.RegisterInbound(Now);

        c.IsServiceWindowOpen(Now.AddHours(23)).Should().BeTrue();
        c.IsServiceWindowOpen(Now.AddHours(24).AddMinutes(1)).Should().BeFalse();
        c.ServiceWindowEndsAt.Should().Be(Now.AddHours(24));
    }

    // ---------- resposta pela tela do lead ----------

    private sealed class FixedTime(DateTime now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(now, TimeSpan.Zero);
    }

    private sealed class ReplyHarness
    {
        public readonly Mock<IWhatsAppConversationRepository> Repo = new();
        public readonly Mock<IActivityRepository> Activities = new();
        public readonly Mock<IWhatsAppChannel> Channel = new();
        public readonly Mock<IUnitOfWork> Uow = new();
        public readonly List<Activity> Created = new();
        public readonly Guid LeadId = Guid.NewGuid();
        public readonly Guid UserId = Guid.NewGuid();
        public WhatsAppConversation Conversation { get; }

        public ReplyHarness(DateTime lastInbound, bool handedOff = true)
        {
            Conversation = WhatsAppConversation.Start("5541999990000", lastInbound);
            Conversation.RegisterInbound(lastInbound);
            if (handedOff)
            {
                var flow = new WhatsAppConversationFlow(Settings);
                foreach (var text in new[] { "sim", "site", "Maria", "Empresa", "m@e.com.br", "Preciso de ajuda" })
                    flow.Advance(Conversation, text, lastInbound);
                Conversation.HandOff(LeadId, lastInbound);
            }

            Repo.Setup(r => r.GetByLeadIdAsync(LeadId, It.IsAny<CancellationToken>())).ReturnsAsync(Conversation);
            Activities.Setup(a => a.AddAsync(It.IsAny<Activity>(), It.IsAny<CancellationToken>()))
                .Callback<Activity, CancellationToken>((a, _) => Created.Add(a))
                .Returns(Task.CompletedTask);
            Uow.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
            Channel.Setup(c => c.SendTextAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
        }

        public WhatsAppReplyService Service(WhatsAppBotSettings? settings = null)
        {
            var log = new WhatsAppLeadLog(Activities.Object, Repo.Object, Mock.Of<INotificationDispatcher>(),
                NullLogger<WhatsAppLeadLog>.Instance);
            return new WhatsAppReplyService(Repo.Object, log, Channel.Object, Uow.Object, settings ?? Settings,
                new FixedTime(Now), NullLogger<WhatsAppReplyService>.Instance);
        }
    }

    [Fact]
    public async Task Resposta_dentro_da_janela_sai_pelo_WhatsApp_e_fica_no_lead()
    {
        var h = new ReplyHarness(Now.AddHours(-2));

        var result = await h.Service().SendAsync(h.LeadId, "  Olá Maria, tudo bem?  ", h.UserId, CancellationToken.None);

        result.Error.Should().Be(WhatsAppReplyError.None);
        h.Channel.Verify(c => c.SendTextAsync("5541999990000", "Olá Maria, tudo bem?", It.IsAny<CancellationToken>()), Times.Once);
        var activity = h.Created.Single();
        activity.Subject.Should().Be(WhatsAppLeadLog.OutboundSubject);
        activity.LeadId.Should().Be(h.LeadId);
        activity.OwnerUserId.Should().Be(h.UserId);
        activity.Status.Should().Be(ActivityStatus.Done);
    }

    [Fact]
    public async Task Fora_da_janela_de_24_horas_nao_envia()
    {
        var h = new ReplyHarness(Now.AddHours(-25));

        var result = await h.Service().SendAsync(h.LeadId, "Olá", h.UserId, CancellationToken.None);

        result.Error.Should().Be(WhatsAppReplyError.WindowClosed);
        h.Channel.VerifyNoOtherCalls();
        h.Created.Should().BeEmpty();
    }

    [Fact]
    public async Task Cliente_que_pediu_para_parar_nao_recebe()
    {
        var h = new ReplyHarness(Now.AddHours(-1));
        h.Conversation.OptOut(Now.AddHours(-1));

        var result = await h.Service().SendAsync(h.LeadId, "Olá", h.UserId, CancellationToken.None);

        result.Error.Should().Be(WhatsAppReplyError.OptedOut);
        h.Channel.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Robo_desligado_nao_envia()
    {
        var h = new ReplyHarness(Now.AddHours(-1));

        var result = await h.Service(WhatsAppBotSettings.Disabled).SendAsync(h.LeadId, "Olá", h.UserId, CancellationToken.None);

        result.Error.Should().Be(WhatsAppReplyError.BotDisabled);
        h.Channel.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Texto_vazio_e_recusado(string? text)
    {
        var h = new ReplyHarness(Now.AddHours(-1));

        var result = await h.Service().SendAsync(h.LeadId, text, h.UserId, CancellationToken.None);

        result.Error.Should().Be(WhatsAppReplyError.InvalidText);
    }

    [Fact]
    public async Task Texto_longo_demais_e_recusado()
    {
        var h = new ReplyHarness(Now.AddHours(-1));

        var result = await h.Service().SendAsync(h.LeadId, new string('a', 4001), h.UserId, CancellationToken.None);

        result.Error.Should().Be(WhatsAppReplyError.InvalidText);
    }

    [Fact]
    public async Task Lead_sem_conversa_no_WhatsApp_nao_envia()
    {
        var h = new ReplyHarness(Now.AddHours(-1));

        var result = await h.Service().SendAsync(Guid.NewGuid(), "Olá", h.UserId, CancellationToken.None);

        result.Error.Should().Be(WhatsAppReplyError.NotFound);
    }

    [Fact]
    public async Task Falha_da_Meta_cancela_a_atividade_com_o_motivo()
    {
        var h = new ReplyHarness(Now.AddHours(-1));
        h.Channel.Setup(c => c.SendTextAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new WhatsAppSendException(401, "Unauthorized"));

        var result = await h.Service().SendAsync(h.LeadId, "Olá", h.UserId, CancellationToken.None);

        result.Error.Should().Be(WhatsAppReplyError.SendFailed);
        result.Detail.Should().Contain("token");
        h.Created.Single().Status.Should().Be(ActivityStatus.Cancelled);
    }

    [Fact]
    public async Task Status_mostra_a_janela_sem_expor_o_numero_inteiro()
    {
        var h = new ReplyHarness(Now.AddHours(-3));
        h.Repo.Setup(r => r.GetLeadMessagesAsync(h.LeadId, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<WhatsAppMessageView>());

        var status = await h.Service().GetStatusAsync(h.LeadId, CancellationToken.None);

        status.Available.Should().BeTrue();
        status.WindowOpen.Should().BeTrue();
        status.WindowEndsAt.Should().Be(Now.AddHours(21));
        status.PhoneSuffix.Should().Be("0000");
    }

    // ---------- adaptador da Graph API ----------

    private sealed class CountingHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++;
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            return new HttpResponseMessage(status) { Content = new StringContent("{}") };
        }
    }

    private static GraphApiWhatsAppChannel Channel(CountingHandler handler)
        => new(new HttpClient(handler) { BaseAddress = new Uri("https://graph.example.test/") },
            new WhatsAppGraphSettings(PhoneNumberId, "token-de-teste", "v23.0"),
            NullLogger<GraphApiWhatsAppChannel>.Instance);

    [Fact]
    public async Task Token_recusado_nao_e_reenviado()
    {
        var handler = new CountingHandler(HttpStatusCode.Unauthorized);

        var act = () => Channel(handler).SendTextAsync("5541999990000", "oi", CancellationToken.None);

        (await act.Should().ThrowAsync<WhatsAppSendException>()).Which.IsAuthFailure.Should().BeTrue();
        handler.Calls.Should().Be(1);
    }

    [Fact]
    public async Task Erro_temporario_da_Meta_tenta_de_novo()
    {
        var handler = new CountingHandler(HttpStatusCode.ServiceUnavailable);

        var act = () => Channel(handler).SendTextAsync("5541999990000", "oi", CancellationToken.None);

        await act.Should().ThrowAsync<WhatsAppSendException>();
        handler.Calls.Should().Be(2);
    }

    [Fact]
    public async Task Botoes_saem_no_formato_interativo_da_Meta()
    {
        var handler = new CountingHandler(HttpStatusCode.OK);

        await Channel(handler).SendButtonsAsync("5541999990000", "Posso registrar?",
            new[] { new WhatsAppButton("sim", "Sim"), new WhatsAppButton("nao", "Não") }, CancellationToken.None);

        handler.LastBody.Should().Contain("\"type\":\"interactive\"")
            .And.Contain("\"type\":\"reply\"")
            .And.Contain("\"id\":\"sim\"");
    }

    [Fact]
    public async Task Mais_de_tres_botoes_e_recusado_antes_de_chamar_a_Meta()
    {
        var handler = new CountingHandler(HttpStatusCode.OK);
        var buttons = Enumerable.Range(1, 4).Select(i => new WhatsAppButton($"b{i}", $"B{i}")).ToArray();

        var act = () => Channel(handler).SendButtonsAsync("5541999990000", "x", buttons, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>();
        handler.Calls.Should().Be(0);
    }
}
