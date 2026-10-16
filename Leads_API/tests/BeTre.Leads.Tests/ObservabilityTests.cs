using System.Net;
using System.Text.Json;
using Serilog;
using Serilog.Events;

public partial class IntegrationTests
{
    private const string RequestIdHeader = "X-Request-Id";

    [Fact]
    public async Task Resposta_sempre_devolve_o_correlation_id()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.True(response.Headers.TryGetValues(RequestIdHeader, out var values));
        Assert.False(string.IsNullOrWhiteSpace(values!.Single()));
    }

    [Fact]
    public async Task Correlation_id_do_cliente_e_preservado()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(RequestIdHeader, "web-01.abc-123");

        var response = await client.GetAsync("/health/live");

        Assert.Equal("web-01.abc-123", response.Headers.GetValues(RequestIdHeader).Single());
    }

    [Fact]
    public async Task Correlation_id_perigoso_e_substituido_e_nao_ecoado()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation(
            RequestIdHeader,
            "ok FATAL invasao detectada");

        var response = await client.GetAsync("/health/live");

        var echoed = response.Headers.GetValues(RequestIdHeader).Single();
        Assert.DoesNotContain("FATAL", echoed);
        Assert.True(Guid.TryParse(echoed, out _));
    }

    [Fact]
    public async Task Erro_traz_no_corpo_o_mesmo_correlation_id_do_header()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(RequestIdHeader, "suporte-42");

        var response = await client.GetAsync("/api/v1/companies");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("suporte-42", response.Headers.GetValues(RequestIdHeader).Single());

        var json = await ReadJson(response);
        Assert.Equal("suporte-42", json.GetProperty("requestId").GetString());
    }

    [Fact]
    public async Task Health_responde_status_sem_contar_o_que_ha_por_tras()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadAsStringAsync();

        using var json = JsonDocument.Parse(body);
        Assert.True(json.RootElement.TryGetProperty("status", out _));
        Assert.True(json.RootElement.TryGetProperty("checks", out var checks));
        Assert.All(checks.EnumerateArray(), entry =>
        {
            Assert.True(entry.TryGetProperty("name", out _));
            Assert.True(entry.TryGetProperty("status", out _));
            Assert.False(entry.TryGetProperty("description", out _));
            Assert.False(entry.TryGetProperty("exception", out _));
            Assert.False(entry.TryGetProperty("data", out _));
        });

        foreach (var leak in new[] { "Server=", "Password=", "User Id=", "Data Source=", "Trusted_Connection" })
            Assert.DoesNotContain(leak, body, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class CapturingSink : Serilog.Core.ILogEventSink
    {
        private readonly List<LogEvent> _events = [];

        public IReadOnlyList<LogEvent> Events
        {
            get
            {
                lock (_events) return _events.ToList();
            }
        }

        public void Emit(LogEvent logEvent)
        {
            lock (_events) _events.Add(logEvent);
        }
    }

    [Fact]
    public async Task Request_log_nao_carrega_o_token_da_query_string()
    {

        var sink = new CapturingSink();
        var original = Log.Logger;

        var factory = CreateFactory();
        var client = factory.CreateClient();

        await client.GetAsync("/health/live");

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .Enrich.FromLogContext()
            .WriteTo.Sink(sink)
            .CreateLogger();

        try
        {
            await client.GetAsync("/health/live?token=segredo-que-nao-pode-vazar&page=2");

            var completions = sink.Events
                .Where(logEvent => logEvent.MessageTemplate.Text.Contains("responded", StringComparison.Ordinal))
                .Where(logEvent => logEvent.Properties.TryGetValue("RequestPathWithQuery", out var path)
                    && path.ToString().Contains("/health/live", StringComparison.Ordinal))
                .ToList();

            Assert.NotEmpty(completions);

            foreach (var completion in completions)
            {
                var rendered = completion.RenderMessage();
                var properties = string.Join(
                    " ",
                    completion.Properties.Select(property => $"{property.Key}={property.Value}"));

                Assert.DoesNotContain("segredo-que-nao-pode-vazar", rendered, StringComparison.Ordinal);
                Assert.DoesNotContain("segredo-que-nao-pode-vazar", properties, StringComparison.Ordinal);

                Assert.Contains("page=2", properties, StringComparison.Ordinal);
            }
        }
        finally
        {
            Log.CloseAndFlush();
            Log.Logger = original;
        }
    }
}
