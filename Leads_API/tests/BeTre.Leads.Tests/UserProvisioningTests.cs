using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Moq;

public partial class IntegrationTests
{
    private sealed record CapturedInvite(string Name, string Email, string Url, DateTime ExpiresAt);

    private (WebApplicationFactory<Program> Factory, List<CapturedInvite> Invites) CreateFactoryCapturingInvites()
    {
        var invites = new List<CapturedInvite>();

        var factory = CreateFactory(services =>
        {
            var email = new Mock<IEmailSender>();

            email.Setup(sender => sender.SendAccessInviteAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .Callback<string, string, string, DateTime, CancellationToken>(
                    (name, address, url, expiresAt, _) => invites.Add(new CapturedInvite(name, address, url, expiresAt)))
                .Returns(Task.CompletedTask);

            email.Setup(sender => sender.SendPasswordResetAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            services.RemoveAll<IEmailSender>();
            services.AddScoped(_ => email.Object);
        });

        return (factory, invites);
    }

    private static async Task<HttpClient> AdminAsync(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));
        return client;
    }

    private static string TokenFromInviteUrl(string url) =>
        Uri.UnescapeDataString(url.Split("token=", StringSplitOptions.None)[1]);

    [Fact]
    public async Task Criar_usuario_envia_convite_e_nunca_uma_senha()
    {

        var (factory, invites) = CreateFactoryCapturingInvites();
        var admin = await AdminAsync(factory);

        var response = await admin.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Convidado",
            email = "convidado@example.com",
            roles = new[] { AuthRoles.Comercial }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var invite = Assert.Single(invites);
        Assert.Equal("convidado@example.com", invite.Email);
        Assert.Contains("token=", invite.Url, StringComparison.Ordinal);
        Assert.True(invite.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task Convidado_define_a_propria_senha_e_entra()
    {
        var (factory, invites) = CreateFactoryCapturingInvites();
        var admin = await AdminAsync(factory);

        await admin.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Convidado Ativo",
            email = "convidado-ativo@example.com",
            roles = new[] { AuthRoles.Leitura }
        });

        var anonymous = factory.CreateClient();

        var define = await anonymous.PostAsJsonAsync("/api/v1/auth/reset-password", new
        {
            token = TokenFromInviteUrl(invites.Single().Url),
            password = "SenhaDoTitular123!"
        });
        Assert.Equal(HttpStatusCode.NoContent, define.StatusCode);

        var login = await anonymous.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "convidado-ativo@example.com",
            password = "SenhaDoTitular123!"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Convite_vale_uma_vez_so()
    {

        var (factory, invites) = CreateFactoryCapturingInvites();
        var admin = await AdminAsync(factory);

        await admin.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Convidado Unico",
            email = "convidado-unico@example.com",
            roles = new[] { AuthRoles.Leitura }
        });

        var token = TokenFromInviteUrl(invites.Single().Url);
        var anonymous = factory.CreateClient();

        var first = await anonymous.PostAsJsonAsync("/api/v1/auth/reset-password", new
        {
            token,
            password = "PrimeiraSenha123!"
        });
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);

        var replay = await anonymous.PostAsJsonAsync("/api/v1/auth/reset-password", new
        {
            token,
            password = "SegundaSenha123!"
        });
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
    }

    [Fact]
    public async Task Redefinir_acesso_derruba_a_senha_atual_e_as_sessoes_abertas()
    {

        var (factory, invites) = CreateFactoryCapturingInvites();
        var admin = await AdminAsync(factory);

        await admin.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Acesso Comprometido",
            email = "comprometido@example.com",
            roles = new[] { AuthRoles.Leitura }
        });

        var anonymous = factory.CreateClient();
        await anonymous.PostAsJsonAsync("/api/v1/auth/reset-password", new
        {
            token = TokenFromInviteUrl(invites.Single().Url),
            password = "SenhaOriginal123!"
        });

        var loginBefore = await anonymous.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "comprometido@example.com",
            password = "SenhaOriginal123!"
        });
        Assert.Equal(HttpStatusCode.OK, loginBefore.StatusCode);

        var userId = (await ReadJson(await admin.GetAsync("/api/v1/users?query=comprometido")))
            .GetProperty("items")[0].GetProperty("id").GetString();

        var reissue = await admin.PostAsync($"/api/v1/users/{userId}/reset-password", null);
        Assert.Equal(HttpStatusCode.Accepted, reissue.StatusCode);

        var result = await ReadJson(reissue);
        Assert.True(result.GetProperty("revokedSessions").GetInt32() >= 1);

        Assert.False(result.TryGetProperty("inviteUrl", out _));
        Assert.False(result.TryGetProperty("token", out _));

        var loginAfter = await anonymous.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "comprometido@example.com",
            password = "SenhaOriginal123!"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, loginAfter.StatusCode);

        Assert.Equal(2, invites.Count);
    }

    [Fact]
    public async Task Usuario_com_historico_no_crm_nao_e_excluido()
    {

        var (factory, _) = CreateFactoryCapturingInvites();
        var admin = await AdminAsync(factory);

        var owner = await CreateUserAsync(factory.Services, AuthRoles.Comercial, "com-historico@example.com", "Historico123!test");

        var ownerClient = factory.CreateClient();
        ownerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            await LoginAndGetToken(ownerClient, "com-historico@example.com", "Historico123!test"));

        var companyId = await CreateCompanyAsync(admin, "Empresa Com Historico");
        var note = await ownerClient.PostAsJsonAsync("/api/v1/notes", new
        {
            entityType = "Company",
            entityId = companyId,
            text = "Nota que prende o usuario ao historico."
        });
        note.EnsureSuccessStatusCode();

        var response = await admin.DeleteAsync($"/api/v1/users/{owner.Id}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var message = (await ReadJson(response)).GetProperty("message").GetString() ?? string.Empty;
        Assert.Contains("notas", message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("desative", message, StringComparison.OrdinalIgnoreCase);

        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/v1/users/{owner.Id}/deactivate", null)).StatusCode);
    }

    [Fact]
    public async Task Usuario_criado_por_engano_e_sem_relacoes_pode_ser_excluido()
    {

        var (factory, _) = CreateFactoryCapturingInvites();
        var admin = await AdminAsync(factory);

        var created = await admin.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Engano",
            email = "engano@example.com",
            roles = new[] { AuthRoles.Leitura }
        });
        var userId = (await ReadJson(created)).GetProperty("id").GetString();

        var response = await admin.DeleteAsync($"/api/v1/users/{userId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Capabilities_efetivas_saem_da_matriz_e_nao_de_uma_copia()
    {
        var (factory, _) = CreateFactoryCapturingInvites();
        var admin = await AdminAsync(factory);

        var reader = await CreateUserAsync(factory.Services, AuthRoles.Leitura, "capacidades@example.com", "Leitura123!test");

        var response = await admin.GetAsync($"/api/v1/users/{reader.Id}/access");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await ReadJson(response);
        var capabilities = json.GetProperty("capabilities");

        Assert.Equal("all", capabilities.GetProperty(Capabilities.OpportunitiesRead).GetString());
        Assert.Equal("mine", capabilities.GetProperty(Capabilities.NotificationsManageOwn).GetString());

        Assert.False(capabilities.TryGetProperty(Capabilities.OpportunitiesWrite, out _));
        Assert.False(capabilities.TryGetProperty(Capabilities.UsersRead, out _));
    }

    [Fact]
    public async Task Ultimo_admin_continua_protegido_apos_a_mudanca()
    {

        var (factory, _) = CreateFactoryCapturingInvites();
        var admin = await AdminAsync(factory);

        var me = await ReadJson(await admin.GetAsync("/api/v1/auth/me"));
        var adminId = me.GetProperty("id").GetString();

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await admin.PostAsync($"/api/v1/users/{adminId}/deactivate", null)).StatusCode);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await admin.DeleteAsync($"/api/v1/users/{adminId}")).StatusCode);
    }

    [Fact]
    public async Task Sessao_ja_traz_as_capabilities_do_usuario()
    {

        var (factory, _) = CreateFactoryCapturingInvites();
        var admin = await AdminAsync(factory);

        var me = await ReadJson(await admin.GetAsync("/api/v1/auth/me"));
        var capabilities = me.GetProperty("capabilities");

        Assert.Equal("all", capabilities.GetProperty(Capabilities.UsersWrite).GetString());
        Assert.Equal("all", capabilities.GetProperty(Capabilities.LgpdAnonymize).GetString());
    }

    [Fact]
    public async Task Sessao_de_leitura_nao_traz_capability_de_escrita()
    {
        var (factory, _) = CreateFactoryCapturingInvites();
        await CreateUserAsync(factory.Services, AuthRoles.Leitura, "sessao-leitura@example.com", "Leitura123!test");

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            await LoginAndGetToken(client, "sessao-leitura@example.com", "Leitura123!test"));

        var me = await ReadJson(await client.GetAsync("/api/v1/auth/me"));
        var capabilities = me.GetProperty("capabilities");

        Assert.Equal("all", capabilities.GetProperty(Capabilities.OpportunitiesRead).GetString());
        Assert.False(capabilities.TryGetProperty(Capabilities.OpportunitiesWrite, out _));
        Assert.False(capabilities.TryGetProperty(Capabilities.UsersRead, out _));
    }
}
