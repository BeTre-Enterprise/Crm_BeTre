using System.Net;
using System.Net.Http.Json;
using BeTre.Leads.Domain.Deduplication;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public partial class IntegrationTests
{
    [Fact]
    public async Task CNPJ_duplicado_continua_bloqueado()
    {

        var client = await AdminClientAsync();
        var cnpj = "11.222.333/0001-81";

        var first = await client.PostAsJsonAsync("/api/v1/companies", new { name = $"Primeira {Guid.NewGuid():N}"[..24], cnpj });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/v1/companies", new { name = $"Segunda {Guid.NewGuid():N}"[..24], cnpj });
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Nome_igual_nao_bloqueia_cadastro_e_vira_candidato()
    {

        var client = await AdminClientAsync();
        var name = $"Silva Transportes {Guid.NewGuid():N}"[..30];

        var first = await client.PostAsJsonAsync("/api/v1/companies", new { name });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/v1/companies", new { name });
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);

        var secondId = Guid.Parse((await ReadJson(second)).GetProperty("id").GetString()!);
        var duplicates = await ReadJson(await client.GetAsync($"/api/v1/companies/duplicates?companyId={secondId}"));

        var reasons = duplicates.GetProperty("candidates").EnumerateArray()
            .SelectMany(x => x.GetProperty("matchReasons").EnumerateArray().Select(r => r.GetString()))
            .ToList();

        Assert.Contains("name", reasons);
    }

    [Fact]
    public async Task Acento_e_caixa_nao_escondem_a_duplicata()
    {

        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        await client.PostAsJsonAsync("/api/v1/companies", new { name = $"Açaí Comércio {suffix}" });
        var second = await client.PostAsJsonAsync("/api/v1/companies", new { name = $"ACAI  COMERCIO  {suffix}" });

        var secondId = Guid.Parse((await ReadJson(second)).GetProperty("id").GetString()!);
        var duplicates = await ReadJson(await client.GetAsync($"/api/v1/companies/duplicates?companyId={secondId}"));

        Assert.NotEmpty(duplicates.GetProperty("candidates").EnumerateArray());
    }

    [Fact]
    public async Task Telefone_com_e_sem_DDI_e_o_mesmo_telefone()
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = $"Contato A {suffix}",
            email = $"a.{suffix}@example.com",
            message = "x",
            consentAccepted = true,
            consentVersion = "v1",
            phone = "+55 (41) 99999-8888"
        });

        var second = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = $"Contato B {suffix}",
            email = $"b.{suffix}@example.com",
            message = "x",
            consentAccepted = true,
            consentVersion = "v1",
            phone = "41999998888"
        });

        var secondId = Guid.Parse((await ReadJson(second)).GetProperty("id").GetString()!);
        var duplicates = await ReadJson(await client.GetAsync($"/api/v1/admin/leads/duplicates?leadId={secondId}"));

        var reasons = duplicates.GetProperty("candidates").EnumerateArray()
            .SelectMany(x => x.GetProperty("matchReasons").EnumerateArray().Select(r => r.GetString()))
            .ToList();

        Assert.Contains("phone", reasons);
    }

    [Fact]
    public void Numero_que_nao_parece_brasileiro_nao_perde_digito()
    {

        Assert.Equal("15551234567", DuplicateNormalizer.Phone("+1 (555) 123-4567"));
        Assert.Equal("41999998888", DuplicateNormalizer.Phone("+55 41 99999-8888"));
        Assert.Equal("41999998888", DuplicateNormalizer.Phone("(41) 99999-8888"));
    }

    [Fact]
    public void Email_nao_e_reescrito_alem_de_caixa_e_espaco()
    {

        Assert.Equal("joao.silva@x.com", DuplicateNormalizer.Email("  Joao.Silva@X.com "));
        Assert.NotEqual(DuplicateNormalizer.Email("joaosilva@x.com"), DuplicateNormalizer.Email("joao.silva@x.com"));
        Assert.NotEqual(DuplicateNormalizer.Email("joao+crm@x.com"), DuplicateNormalizer.Email("joao@x.com"));
    }

    [Fact]
    public void Dominio_ignora_www_porta_e_caminho_mas_preserva_subdominio()
    {
        Assert.Equal("betre.com.br", DuplicateNormalizer.DomainOf("https://www.betre.com.br/contato?x=1"));
        Assert.Equal("betre.com.br", DuplicateNormalizer.DomainOf("http://betre.com.br:8080"));
        Assert.Equal("betre.com.br", DuplicateNormalizer.DomainOf("contato@betre.com.br"));

        Assert.Equal("loja.x.com", DuplicateNormalizer.DomainOf("https://loja.x.com"));

        Assert.Null(DuplicateNormalizer.DomainOf("nao tem"));
        Assert.Null(DuplicateNormalizer.DomainOf(""));
    }

    [Fact]
    public async Task Anonimizacao_de_LGPD_apaga_as_chaves_de_dedupe()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));

        var email = $"anon.{Guid.NewGuid():N}@example.com";
        var created = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Titular Anonimizar",
            email,
            message = "x",
            consentAccepted = true,
            consentVersion = "v1",
            phone = "41988887777"
        });
        var leadId = Guid.Parse((await ReadJson(created)).GetProperty("id").GetString()!);

        var anonymize = await client.PostAsJsonAsync("/api/v1/lgpd/anonymize", new
        {
            email,
            reason = "Solicitacao LGPD validada",
            scope = new { leads = true, contacts = true, activities = false }
        });
        anonymize.EnsureSuccessStatusCode();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LeadsDbContext>();
        var lead = await db.Leads.IgnoreQueryFilters().SingleAsync(x => x.Id == leadId);

        Assert.Null(lead.NormalizedPhone);
        Assert.NotEqual(DuplicateNormalizer.Email(email), lead.NormalizedEmail);
    }
}
