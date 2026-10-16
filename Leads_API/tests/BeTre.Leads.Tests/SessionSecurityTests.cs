using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using BeTre.Leads.Application.Audit;

public partial class IntegrationTests
{
    private const string RefreshCookieName = "betre.crm.refreshToken";

    private static HttpClient CookielessClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private static string RefreshCookieFrom(HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith(RefreshCookieName, StringComparison.Ordinal));

    private static string RefreshTokenValue(string setCookie) =>
        setCookie.Split(';')[0].Split('=', 2)[1];

    private static async Task<HttpResponseMessage> LoginRawAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin@example.com",
            password = "Admin123!test"
        });

        response.EnsureSuccessStatusCode();
        return response;
    }

    [Fact]
    public async Task Cookie_de_refresh_nao_e_legivel_por_script_e_so_viaja_para_auth()
    {
        var factory = CreateFactory();
        var client = CookielessClient(factory);

        var cookie = RefreshCookieFrom(await LoginRawAsync(client));

        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("path=/api/v1/auth", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Refresh_rotaciona_o_token_a_cada_uso()
    {
        var factory = CreateFactory();
        var client = CookielessClient(factory);

        var first = RefreshCookieFrom(await LoginRawAsync(client));

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        request.Headers.Add("Cookie", $"{RefreshCookieName}={RefreshTokenValue(first)}");
        var refreshed = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        Assert.NotEqual(RefreshTokenValue(first), RefreshTokenValue(RefreshCookieFrom(refreshed)));
    }

    [Fact]
    public async Task Token_de_refresh_reapresentado_derruba_a_sessao_inteira()
    {

        var factory = CreateFactory();
        var client = CookielessClient(factory);

        var original = RefreshTokenValue(RefreshCookieFrom(await LoginRawAsync(client)));

        var firstUse = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        firstUse.Headers.Add("Cookie", $"{RefreshCookieName}={original}");
        var rotated = await client.SendAsync(firstUse);
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);

        var current = RefreshTokenValue(RefreshCookieFrom(rotated));

        var replay = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        replay.Headers.Add("Cookie", $"{RefreshCookieName}={original}");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(replay)).StatusCode);

        var afterDetection = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        afterDetection.Headers.Add("Cookie", $"{RefreshCookieName}={current}");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(afterDetection)).StatusCode);
    }

    [Fact]
    public async Task Reuso_de_refresh_fica_registrado_no_audit()
    {
        var factory = CreateFactory();
        var client = CookielessClient(factory);

        var original = RefreshTokenValue(RefreshCookieFrom(await LoginRawAsync(client)));

        var firstUse = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        firstUse.Headers.Add("Cookie", $"{RefreshCookieName}={original}");
        await client.SendAsync(firstUse);

        var replay = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        replay.Headers.Add("Cookie", $"{RefreshCookieName}={original}");
        await client.SendAsync(replay);

        var adminClient = factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(adminClient));

        var audit = await adminClient.GetAsync($"/api/v1/audit-logs?action={AuditActions.RefreshTokenReuseDetected}");
        audit.EnsureSuccessStatusCode();

        var json = await ReadJson(audit);
        Assert.True(json.GetProperty("total").GetInt32() >= 1);
    }

    [Fact]
    public async Task Logout_apaga_o_cookie_com_os_mesmos_atributos()
    {

        var factory = CreateFactory();
        var client = CookielessClient(factory);

        var loginCookie = RefreshCookieFrom(await LoginRawAsync(client));

        var logout = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        logout.Headers.Add("Cookie", $"{RefreshCookieName}={RefreshTokenValue(loginCookie)}");
        var response = await client.SendAsync(logout);

        var cleared = RefreshCookieFrom(response);
        Assert.Contains("path=/api/v1/auth", cleared, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cleared, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("expires=Thu, 01 Jan 1970", cleared, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Token_revogado_no_logout_nao_serve_mais()
    {
        var factory = CreateFactory();
        var client = CookielessClient(factory);

        var token = RefreshTokenValue(RefreshCookieFrom(await LoginRawAsync(client)));

        var logout = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        logout.Headers.Add("Cookie", $"{RefreshCookieName}={token}");
        await client.SendAsync(logout);

        var refresh = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        refresh.Headers.Add("Cookie", $"{RefreshCookieName}={token}");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(refresh)).StatusCode);
    }

    [Fact]
    public async Task Resposta_da_api_nega_execucao_e_enquadramento()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());

        var csp = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("default-src 'none'", csp, StringComparison.Ordinal);
        Assert.Contains("frame-ancestors 'none'", csp, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Erro_de_login_nao_diz_se_a_conta_existe()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();

        var unknown = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "nao-existe@example.com",
            password = "QualquerCoisa123!"
        });

        var wrongPassword = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin@example.com",
            password = "SenhaErrada123!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);

        var unknownBody = await ReadJson(unknown);
        var wrongBody = await ReadJson(wrongPassword);

        Assert.Equal(unknownBody.GetProperty("code").GetString(), wrongBody.GetProperty("code").GetString());
        Assert.Equal(unknownBody.GetProperty("message").GetString(), wrongBody.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Recuperacao_de_senha_responde_igual_para_conta_que_existe_e_que_nao_existe()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();

        var known = await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = "admin@example.com" });
        var unknown = await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = "ninguem@example.com" });

        Assert.Equal(HttpStatusCode.Accepted, known.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
    }
}
