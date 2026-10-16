using System.Net.Http.Json;

public partial class IntegrationTests
{
    private async Task<(Guid LeadId, Guid SourceId, Guid StageId)> SeedConvertibleLeadWithSourceAsync(
        HttpClient client,
        string name)
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var sourceId = await CreateSourceAsync(client, $"indicacao-{suffix}", $"Indicacao {suffix}");
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa Origem {suffix}", 820);

        var lead = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name,
            email = $"{suffix}@exemplo.com",
            message = "Fui indicado pelo Joao da Acme.",
            consentAccepted = true,
            company = $"Empresa {suffix}",
            service = "Aplicativo",
            subject = "Orcamento",
            sourceId,
            utmSource = "newsletter",
            utmCampaign = "black-friday",
            pagePath = "/servicos/aplicativos",
        });
        lead.EnsureSuccessStatusCode();

        return (Guid.Parse((await ReadJson(lead)).GetProperty("id").GetString()!), sourceId, stageId);
    }

    [Fact]
    public async Task A_origem_do_lead_acompanha_a_oportunidade()
    {
        var client = await AdminClientAsync();
        var (leadId, sourceId, stageId) = await SeedConvertibleLeadWithSourceAsync(client, "Lead Indicado");

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa Do Indicado" },
            contact = new { name = "Lead Indicado" },
            createOpportunity = true,
            opportunity = new { title = "Negocio da indicacao", stageId },
        });
        response.EnsureSuccessStatusCode();

        var result = await ReadJson(response);
        Assert.Equal(sourceId.ToString(), result.GetProperty("sourceId").GetString());

        var opportunityId = result.GetProperty("opportunityId").GetString();
        var opportunity = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}"));
        Assert.Equal(sourceId.ToString(), opportunity.GetProperty("sourceId").GetString());
        Assert.Equal(leadId.ToString(), opportunity.GetProperty("convertedFromLeadId").GetString());
    }

    [Fact]
    public async Task A_origem_pode_ser_sobrescrita_explicitamente()
    {

        var client = await AdminClientAsync();
        var (leadId, _, stageId) = await SeedConvertibleLeadWithSourceAsync(client, "Lead Que Mudou De Origem");
        var otherSource = await CreateSourceAsync(
            client,
            $"evento-{Guid.NewGuid():N}"[..14],
            $"Evento {Guid.NewGuid():N}"[..16]);

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa Do Evento" },
            contact = new { name = "Lead Que Mudou De Origem" },
            createOpportunity = true,
            opportunity = new { title = "Negocio do evento", stageId, sourceId = otherSource },
        });
        response.EnsureSuccessStatusCode();

        Assert.Equal(otherSource.ToString(), (await ReadJson(response)).GetProperty("sourceId").GetString());
    }

    [Fact]
    public async Task Origem_inativa_e_recusada_no_override()
    {
        var client = await AdminClientAsync();
        var (leadId, _, stageId) = await SeedConvertibleLeadWithSourceAsync(client, "Lead Com Origem Ruim");
        var retired = await CreateSourceAsync(
            client,
            $"aposentada-{Guid.NewGuid():N}"[..18],
            $"Aposentada {Guid.NewGuid():N}"[..20]);

        (await client.PostAsync($"/api/v1/commercial-sources/{retired}/deactivate", null)).EnsureSuccessStatusCode();

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa Qualquer" },
            contact = new { name = "Lead Com Origem Ruim" },
            createOpportunity = true,
            opportunity = new { title = "Negocio com origem aposentada", stageId, sourceId = retired },
        });

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Converter_sem_oportunidade_ainda_devolve_a_origem_do_lead()
    {
        var client = await AdminClientAsync();
        var (leadId, sourceId, _) = await SeedConvertibleLeadWithSourceAsync(client, "Lead Sem Negocio");

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa Sem Negocio" },
            contact = new { name = "Lead Sem Negocio" },
            createOpportunity = false,
        });
        response.EnsureSuccessStatusCode();

        var result = await ReadJson(response);
        Assert.Equal(sourceId.ToString(), result.GetProperty("sourceId").GetString());
        Assert.Null(result.GetProperty("opportunityId").GetString());
    }

    [Fact]
    public async Task O_resultado_traz_o_contexto_que_o_emissor_precisa()
    {

        var client = await AdminClientAsync();
        var (leadId, _, stageId) = await SeedConvertibleLeadWithSourceAsync(client, "Lead Com Contexto");

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa Com Contexto" },
            contact = new { name = "Lead Com Contexto" },
            createOpportunity = true,
            opportunity = new { title = "Negocio com contexto", stageId },
        });
        response.EnsureSuccessStatusCode();

        var result = await ReadJson(response);
        var context = result.GetProperty("context");

        Assert.Equal("newsletter", context.GetProperty("utmSource").GetString());
        Assert.Equal("black-friday", context.GetProperty("utmCampaign").GetString());
        Assert.Equal("/servicos/aplicativos", context.GetProperty("pagePath").GetString());
        Assert.Equal("Fui indicado pelo Joao da Acme.", context.GetProperty("message").GetString());
        Assert.Equal("Aplicativo", context.GetProperty("service").GetString());
        Assert.True(context.GetProperty("score").GetInt32() > 0);
        Assert.Equal("Normal", context.GetProperty("priority").GetString());

        Assert.NotNull(result.GetProperty("convertedByUserId").GetString());
    }

    [Fact]
    public async Task O_contexto_da_conversao_nao_carrega_ip_nem_user_agent()
    {

        var client = await AdminClientAsync();
        var (leadId, _, _) = await SeedConvertibleLeadWithSourceAsync(client, "Lead Sem PII Tecnica");

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa Sem PII" },
            contact = new { name = "Lead Sem PII Tecnica" },
            createOpportunity = false,
        });
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("clientIp", payload, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("userAgent", payload, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task O_owner_do_lead_e_o_padrao_da_conversao()
    {

        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);
        var owner = await CreateUserAsync(
            factory.Services,
            BeTre.Leads.Application.Auth.AuthRoles.Comercial,
            $"owner-conversao-{Guid.NewGuid():N}@example.com",
            "Role123!test");

        var (leadId, _, stageId) = await SeedConvertibleLeadWithSourceAsync(client, "Lead Com Dono");
        (await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/assign-owner", new { ownerUserId = owner.Id }))
            .EnsureSuccessStatusCode();

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa Com Dono" },
            contact = new { name = "Lead Com Dono" },
            createOpportunity = true,
            opportunity = new { title = "Negocio com dono", stageId },
        });
        response.EnsureSuccessStatusCode();

        var result = await ReadJson(response);
        Assert.Equal(owner.Id.ToString(), result.GetProperty("ownerUserId").GetString());

        var opportunityId = result.GetProperty("opportunityId").GetString();
        var opportunity = await ReadJson(await client.GetAsync($"/api/v1/opportunities/{opportunityId}"));
        Assert.Equal(owner.Id.ToString(), opportunity.GetProperty("ownerUserId").GetString());
    }

    [Fact]
    public async Task Owner_inexistente_no_wizard_e_recusado()
    {
        var client = await AdminClientAsync();
        var (leadId, _, _) = await SeedConvertibleLeadWithSourceAsync(client, "Lead Com Dono Fantasma");

        var response = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa Qualquer" },
            contact = new { name = "Lead Com Dono Fantasma" },
            ownerUserId = Guid.NewGuid(),
            createOpportunity = false,
        });

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Da_empresa_convertida_e_possivel_voltar_ao_lead()
    {
        var client = await AdminClientAsync();
        var (leadId, _, stageId) = await SeedConvertibleLeadWithSourceAsync(client, "Lead Navegavel");

        var conversion = await client.PostAsJsonAsync($"/api/v1/admin/leads/{leadId}/convert", new
        {
            company = new { name = "Empresa Navegavel" },
            contact = new { name = "Lead Navegavel" },
            createOpportunity = true,
            opportunity = new { title = "Negocio navegavel", stageId },
        });
        conversion.EnsureSuccessStatusCode();
        var result = await ReadJson(conversion);

        foreach (var (key, param) in new[]
                 {
                     ("companyId", "companyId"),
                     ("contactId", "contactId"),
                     ("opportunityId", "opportunityId"),
                 })
        {
            var id = result.GetProperty(key).GetString();
            var response = await client.GetAsync($"/api/v1/admin/leads/converted-into?{param}={id}");
            response.EnsureSuccessStatusCode();

            var leads = (await ReadJson(response)).EnumerateArray()
                .Select(x => x.GetProperty("id").GetString())
                .ToList();

            Assert.Contains(leadId.ToString(), leads);
        }
    }

    [Fact]
    public async Task O_caminho_de_volta_exige_ao_menos_um_alvo()
    {

        var client = await AdminClientAsync();

        var response = await client.GetAsync("/api/v1/admin/leads/converted-into");

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }
}
