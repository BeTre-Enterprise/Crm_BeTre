using System.Net;
using System.Security.Cryptography;
using System.Text;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Domain.WhatsApp;
using BeTre.Leads.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace BeTre.Leads.Tests.WhatsApp;

/// <summary>Endpoint do webhook com o robo desligado e ligado (banco em memoria, canal simulado).</summary>
[Collection("WhatsAppWebhookEnv")]
public sealed class WhatsAppWebhookEndpointTests : IDisposable
{
    private const string Secret = "segredo-de-teste-do-app";
    private const string VerifyToken = "token-de-verificacao";
    private const string PhoneNumberId = "538148179379215";

    private static readonly string[] EnvKeys =
    {
        "WHATSAPP_ENABLED", "WHATSAPP_PHONE_NUMBER_ID", "WHATSAPP_VERIFY_TOKEN", "WHATSAPP_APP_SECRET",
        "WHATSAPP_ACCESS_TOKEN", "WHATSAPP_PRIVACY_NOTICE_URL", "WHATSAPP_CONSENT_VERSION"
    };

    public WhatsAppWebhookEndpointTests()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__Default",
            "Host=127.0.0.1;Port=5432;Database=crm_betre_tests;Username=crm_betre;Password=crm_betre");
        Environment.SetEnvironmentVariable("CAPTCHA_BYPASS", "true");
        Environment.SetEnvironmentVariable("JWT_SECRET", "test-jwt-secret-with-at-least-32-characters");
        Environment.SetEnvironmentVariable("JWT_ISSUER", "betre-leads-tests");
        Environment.SetEnvironmentVariable("JWT_AUDIENCE", "betre-leads-tests");
        Environment.SetEnvironmentVariable("JWT_EXPIRES_MINUTES", "60");
        Environment.SetEnvironmentVariable("SEED_ADMIN_EMAIL", "admin@example.com");
        Environment.SetEnvironmentVariable("SEED_ADMIN_PASSWORD", "Admin123!test");
        Environment.SetEnvironmentVariable("SEED_ADMIN_NAME", "Admin Test");
        Environment.SetEnvironmentVariable("ACTIVITY_REMINDERS_ENABLED", "false");
    }

    public void Dispose()
    {
        foreach (var key in EnvKeys)
            Environment.SetEnvironmentVariable(key, null);
    }

    private static void EnableBot()
    {
        Environment.SetEnvironmentVariable("WHATSAPP_ENABLED", "true");
        Environment.SetEnvironmentVariable("WHATSAPP_PHONE_NUMBER_ID", PhoneNumberId);
        Environment.SetEnvironmentVariable("WHATSAPP_VERIFY_TOKEN", VerifyToken);
        Environment.SetEnvironmentVariable("WHATSAPP_APP_SECRET", Secret);
        Environment.SetEnvironmentVariable("WHATSAPP_ACCESS_TOKEN", "token-de-teste");
        Environment.SetEnvironmentVariable("WHATSAPP_PRIVACY_NOTICE_URL", "https://exemplo.test/privacidade");
        Environment.SetEnvironmentVariable("WHATSAPP_CONSENT_VERSION", "wa-teste");
    }

    private static WebApplicationFactory<Program> CreateFactory(Mock<IWhatsAppChannel> channel)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("hostBuilder:reloadConfigOnChange", "false");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<LeadsDbContext>();
                services.RemoveAll<DbContextOptions>();
                services.RemoveAll<DbContextOptions<LeadsDbContext>>();
                services.RemoveAll<IDbContextFactory<LeadsDbContext>>();

                var dbName = $"whatsapp-tests-{Guid.NewGuid()}";
                services.AddDbContext<LeadsDbContext>(o => o.UseInMemoryDatabase(dbName));

                services.RemoveAll<IEmailSender>();
                services.AddSingleton(new Mock<IEmailSender>().Object);

                services.RemoveAll<IWhatsAppChannel>();
                services.AddSingleton(channel.Object);
            });
        });
    }

    private static Mock<IWhatsAppChannel> NewChannel()
    {
        var channel = new Mock<IWhatsAppChannel>();
        channel.Setup(c => c.SendTextAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        channel.Setup(c => c.SendButtonsAsync(It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<IReadOnlyList<WhatsAppButton>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return channel;
    }

    private static HttpRequestMessage Post(string json, string? signature)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/whatsapp/webhook")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        if (signature is not null)
            request.Headers.Add("X-Hub-Signature-256", signature);
        return request;
    }

    private static string Sign(string json)
        => "sha256=" + Convert.ToHexString(
            HMACSHA256.HashData(Encoding.UTF8.GetBytes(Secret), Encoding.UTF8.GetBytes(json))).ToLowerInvariant();

    private static string MessageJson(string id, string text)
        => "{\"object\":\"whatsapp_business_account\",\"entry\":[{\"changes\":[{\"value\":{" +
           $"\"metadata\":{{\"phone_number_id\":\"{PhoneNumberId}\"}}," +
           $"\"messages\":[{{\"id\":\"{id}\",\"from\":\"5541999990000\",\"type\":\"text\",\"text\":{{\"body\":\"{text}\"}}}}]" +
           "}}]}]}";

    [Fact]
    public async Task Com_o_robo_desligado_o_endpoint_responde_404()
    {
        foreach (var key in EnvKeys)
            Environment.SetEnvironmentVariable(key, null);

        var channel = NewChannel();
        using var factory = CreateFactory(channel);
        using var client = factory.CreateClient();

        var get = await client.GetAsync($"/api/v1/whatsapp/webhook?hub.mode=subscribe&hub.verify_token={VerifyToken}&hub.challenge=abc");
        var json = MessageJson("wamid.1", "oi");
        var post = await client.SendAsync(Post(json, Sign(json)));

        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
        post.StatusCode.Should().Be(HttpStatusCode.NotFound);
        channel.Verify(c => c.SendTextAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        channel.Verify(c => c.SendButtonsAsync(It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<IReadOnlyList<WhatsAppButton>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Verificacao_com_token_correto_devolve_o_desafio()
    {
        EnableBot();
        using var factory = CreateFactory(NewChannel());
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/whatsapp/webhook?hub.mode=subscribe&hub.verify_token={VerifyToken}&hub.challenge=12345");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be("12345");
    }

    [Theory]
    [InlineData("errado")]
    [InlineData("")]
    public async Task Verificacao_com_token_errado_e_recusada(string token)
    {
        EnableBot();
        using var factory = CreateFactory(NewChannel());
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/whatsapp/webhook?hub.mode=subscribe&hub.verify_token={token}&hub.challenge=12345");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Mensagem_sem_assinatura_ou_com_assinatura_errada_e_recusada_sem_processar()
    {
        EnableBot();
        var channel = NewChannel();
        using var factory = CreateFactory(channel);
        using var client = factory.CreateClient();
        var json = MessageJson("wamid.2", "oi");

        var semAssinatura = await client.SendAsync(Post(json, null));
        var errada = await client.SendAsync(Post(json, "sha256=" + new string('0', 64)));

        semAssinatura.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        errada.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        channel.Verify(c => c.SendTextAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        channel.Verify(c => c.SendButtonsAsync(It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<IReadOnlyList<WhatsAppButton>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Mensagem_assinada_cria_conversa_e_responde_uma_unica_vez_mesmo_se_reenviada()
    {
        EnableBot();
        var channel = NewChannel();
        using var factory = CreateFactory(channel);
        using var client = factory.CreateClient();
        var json = MessageJson("wamid.3", "oi");

        var first = await client.SendAsync(Post(json, Sign(json)));
        var retry = await client.SendAsync(Post(json, Sign(json)));

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        retry.StatusCode.Should().Be(HttpStatusCode.OK);
        channel.Verify(
            c => c.SendButtonsAsync("5541999990000", It.Is<string>(t => t.Contains("atendimento automático")),
                It.Is<IReadOnlyList<WhatsAppButton>>(b => b.Count == 2), It.IsAny<CancellationToken>()),
            Times.Once);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        (await db.WhatsAppConversations.CountAsync()).Should().Be(1);
        (await db.WhatsAppProcessedMessages.CountAsync()).Should().Be(1);
        (await db.WhatsAppConversations.SingleAsync()).State.Should().Be(WhatsAppConversationState.AwaitingConsent);
    }

    [Fact]
    public async Task Corpo_assinado_mas_malformado_responde_400()
    {
        EnableBot();
        using var factory = CreateFactory(NewChannel());
        using var client = factory.CreateClient();
        const string json = "{nao e json";

        var response = await client.SendAsync(Post(json, Sign(json)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}

[CollectionDefinition("WhatsAppWebhookEnv", DisableParallelization = true)]
public sealed class WhatsAppWebhookEnvCollection
{
}
