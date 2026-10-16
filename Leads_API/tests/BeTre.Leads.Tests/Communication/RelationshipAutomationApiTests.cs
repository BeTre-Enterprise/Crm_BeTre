using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BeTre.Leads.Application.Modules.Communication.Interfaces;
using BeTre.Leads.Application.Communication.Delivery;
using BeTre.Leads.Domain.Communication.Automation;
using BeTre.Leads.Tests.Communication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

public partial class IntegrationTests
{
    private sealed record AutomationScenario(
        WebApplicationFactory<Program> Factory,
        HttpClient Client,
        Guid ContactId,
        Guid TemplateId,
        Guid RuleId,
        RecordingEmailChannel Channel);

    private static readonly DateOnly BirthdayRun = new(2026, 5, 12);
    private static readonly TimeOnly Morning = new(10, 0);

    private async Task<AutomationScenario> ArrangeAutomationAsync(
        bool optIn = true,
        bool activateTemplate = true,
        bool activateRule = true,
        string? email = "aniversariante@example.com",
        string body = "Olá {{ contato.primeiroNome }}, tudo de bom.",
        string[]? variables = null)
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);

        var companyId = await CreateCompanyAsync(client, $"Empresa {Guid.NewGuid():N}");
        var contactResponse = await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "Ana Souza",
            email,
            isPrimary = true,
        });
        contactResponse.EnsureSuccessStatusCode();
        var contactId = (await contactResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        (await client.PostAsJsonAsync($"/api/v1/contacts/{contactId}/important-dates", new
        {
            type = "PersonBirthday",
            day = BirthdayRun.Day,
            month = BirthdayRun.Month,
            year = (int?)null,
            label = (string?)null,
            source = "crm",
        })).EnsureSuccessStatusCode();

        if (optIn)
        {
            (await client.PutAsJsonAsync($"/api/v1/contacts/{contactId}/communication-preferences", new
            {
                channel = "Email",
                purpose = "CommercialRelationship",
                state = "OptIn",
                legalBasis = "Consentimento no formulário",
                evidence = (string?)null,
                source = "crm",
            })).EnsureSuccessStatusCode();
        }

        var templateResponse = await client.PostAsJsonAsync("/api/v1/communication-templates", new
        {
            code = $"tpl-{Guid.NewGuid():N}",
            name = "Aniversário",
            category = "PersonBirthday",
            channel = "Email",
            purpose = "CommercialRelationship",
            subject = "Feliz aniversário!",
            body,
            variables = variables ?? new[] { "contato.primeiroNome" },
        });
        templateResponse.EnsureSuccessStatusCode();
        var templateId = (await templateResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        if (activateTemplate)
        {
            (await client.PostAsync($"/api/v1/communication-templates/{templateId}/activate", null))
                .EnsureSuccessStatusCode();
        }

        var ruleResponse = await client.PostAsJsonAsync("/api/v1/communication-automations", new
        {
            name = "Aniversário da pessoa",
            type = "PersonBirthday",
            templateId,
            sendHourLocal = 9,
        });
        ruleResponse.EnsureSuccessStatusCode();
        var ruleId = (await ruleResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        if (activateRule)
        {
            (await client.PostAsync($"/api/v1/communication-automations/{ruleId}/activate", null))
                .EnsureSuccessStatusCode();
        }

        var channel = (RecordingEmailChannel)factory.Services.GetRequiredService<IEmailDeliveryChannel>();

        return new AutomationScenario(factory, client, contactId, templateId, ruleId, channel);
    }

    private static async Task<AutomationRunSummary> RunAsync(
        WebApplicationFactory<Program> factory,
        DateOnly? day = null,
        TimeOnly? time = null)
    {
        using var scope = factory.Services.CreateScope();
        var automations = scope.ServiceProvider.GetRequiredService<IRelationshipAutomationService>();
        var summary = await automations.RunAsync(day ?? BirthdayRun, time ?? Morning, CancellationToken.None);
        return new AutomationRunSummary(summary.Processed, summary.Sent, summary.Skipped, summary.Failed);
    }

    private sealed record AutomationRunSummary(int Processed, int Sent, int Skipped, int Failed);

    private static async Task<JsonElement> DeliveriesAsync(HttpClient client) =>
        await client.GetFromJsonAsync<JsonElement>("/api/v1/communication-deliveries");

    [Fact]
    public async Task Rodar_o_job_duas_vezes_nao_duplica_mensagem()
    {
        var scenario = await ArrangeAutomationAsync();

        var first = await RunAsync(scenario.Factory);
        var second = await RunAsync(scenario.Factory);

        Assert.Equal(1, first.Sent);

        Assert.Equal(0, second.Processed);
        Assert.Equal(0, second.Sent);

        Assert.Equal(1, scenario.Channel.Count);
    }

    [Fact]
    public async Task Um_ano_novo_e_uma_ocorrencia_nova()
    {
        var scenario = await ArrangeAutomationAsync();

        await RunAsync(scenario.Factory, new DateOnly(2026, 5, 12));
        await RunAsync(scenario.Factory, new DateOnly(2027, 5, 12));

        Assert.Equal(2, scenario.Channel.Count);
    }

    [Fact]
    public async Task Opt_out_bloqueia_a_automacao()
    {
        var scenario = await ArrangeAutomationAsync(optIn: true);

        (await scenario.Client.PutAsJsonAsync(
            $"/api/v1/contacts/{scenario.ContactId}/communication-preferences",
            new
            {
                channel = "Email",
                purpose = "CommercialRelationship",
                state = "OptOut",
                legalBasis = (string?)null,
                evidence = (string?)null,
                source = "crm",
            })).EnsureSuccessStatusCode();

        var summary = await RunAsync(scenario.Factory);

        Assert.Equal(0, summary.Sent);
        Assert.Equal(1, summary.Skipped);
        Assert.Equal(0, scenario.Channel.Count);

        var deliveries = await DeliveriesAsync(scenario.Client);
        Assert.Equal("Skipped", deliveries[0].GetProperty("status").GetString());
        Assert.Equal("NotAllowed", deliveries[0].GetProperty("skipReason").GetString());
    }

    [Fact]
    public async Task Silencio_tambem_bloqueia_a_automacao()
    {

        var scenario = await ArrangeAutomationAsync(optIn: false);

        var summary = await RunAsync(scenario.Factory);

        Assert.Equal(1, summary.Skipped);
        Assert.Equal(0, scenario.Channel.Count);
    }

    [Fact]
    public async Task Contato_sem_endereco_e_pulado_com_motivo()
    {
        var scenario = await ArrangeAutomationAsync(email: null);

        await RunAsync(scenario.Factory);

        var deliveries = await DeliveriesAsync(scenario.Client);
        Assert.Equal("NoAddress", deliveries[0].GetProperty("skipReason").GetString());
        Assert.Equal(0, scenario.Channel.Count);
    }

    [Fact]
    public async Task Template_desativado_depois_de_ligar_a_regra_pula_o_envio()
    {
        var scenario = await ArrangeAutomationAsync();

        (await scenario.Client.PostAsync(
            $"/api/v1/communication-templates/{scenario.TemplateId}/deactivate", null))
            .EnsureSuccessStatusCode();

        await RunAsync(scenario.Factory);

        var deliveries = await DeliveriesAsync(scenario.Client);
        Assert.Equal("TemplateInactive", deliveries[0].GetProperty("skipReason").GetString());
    }

    [Fact]
    public async Task A_hora_da_regra_segura_o_envio()
    {
        var scenario = await ArrangeAutomationAsync();

        var early = await RunAsync(scenario.Factory, time: new TimeOnly(3, 0));

        Assert.Equal(0, early.Processed);
        Assert.Equal(0, scenario.Channel.Count);
    }

    [Fact]
    public async Task Regra_desligada_nao_manda_nada()
    {
        var scenario = await ArrangeAutomationAsync(activateRule: false);

        var summary = await RunAsync(scenario.Factory);

        Assert.Equal(0, summary.Processed);
        Assert.Equal(0, scenario.Channel.Count);
    }

    [Fact]
    public async Task Nao_da_para_ligar_regra_com_template_inativo()
    {

        var scenario = await ArrangeAutomationAsync(activateTemplate: false, activateRule: false);

        var response = await scenario.Client.PostAsync(
            $"/api/v1/communication-automations/{scenario.RuleId}/activate", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Nao_da_para_ligar_regra_com_variavel_que_a_automacao_nao_preenche()
    {
        var scenario = await ArrangeAutomationAsync(
            activateRule: false,
            body: "Olá {{ contato.apelido }}.",
            variables: new[] { "contato.apelido" });

        var response = await scenario.Client.PostAsync(
            $"/api/v1/communication-automations/{scenario.RuleId}/activate", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Regra_de_relacionamento_recusa_template_transacional()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);

        var templateResponse = await client.PostAsJsonAsync("/api/v1/communication-templates", new
        {
            code = $"tpl-{Guid.NewGuid():N}",
            name = "Transacional",
            category = "Other",
            channel = "Email",
            purpose = "Transactional",
            subject = "Aviso",
            body = "Corpo",
            variables = Array.Empty<string>(),
        });
        templateResponse.EnsureSuccessStatusCode();
        var templateId = (await templateResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        var response = await client.PostAsJsonAsync("/api/v1/communication-automations", new
        {
            name = "Regra torta",
            type = "PersonBirthday",
            templateId,
            sendHourLocal = 9,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Falha_transitoria_permite_retry_e_o_retry_entrega()
    {
        var scenario = await ArrangeAutomationAsync();
        scenario.Channel.FailWith = EmailDeliveryFailure.Transient;

        var summary = await RunAsync(scenario.Factory);
        Assert.Equal(1, summary.Failed);

        var deliveries = await DeliveriesAsync(scenario.Client);
        var deliveryId = deliveries[0].GetProperty("id").GetGuid();
        Assert.True(deliveries[0].GetProperty("canRetry").GetBoolean());

        scenario.Channel.FailWith = null;
        var retry = await scenario.Client.PostAsync(
            $"/api/v1/communication-deliveries/{deliveryId}/retry", null);
        retry.EnsureSuccessStatusCode();

        var retried = await retry.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Sent", retried.GetProperty("status").GetString());
        Assert.Equal(1, scenario.Channel.Count);
    }

    [Fact]
    public async Task Falha_permanente_nao_permite_retry()
    {
        var scenario = await ArrangeAutomationAsync();
        scenario.Channel.FailWith = EmailDeliveryFailure.Permanent;

        await RunAsync(scenario.Factory);

        var deliveries = await DeliveriesAsync(scenario.Client);
        var deliveryId = deliveries[0].GetProperty("id").GetGuid();

        Assert.False(deliveries[0].GetProperty("canRetry").GetBoolean());

        scenario.Channel.FailWith = null;
        var retry = await scenario.Client.PostAsync(
            $"/api/v1/communication-deliveries/{deliveryId}/retry", null);

        Assert.Equal(HttpStatusCode.BadRequest, retry.StatusCode);
        Assert.Equal(0, scenario.Channel.Count);
    }

    [Fact]
    public async Task Opt_out_entre_a_falha_e_o_retry_cancela_o_retry()
    {
        var scenario = await ArrangeAutomationAsync();
        scenario.Channel.FailWith = EmailDeliveryFailure.Transient;

        await RunAsync(scenario.Factory);

        var deliveries = await DeliveriesAsync(scenario.Client);
        var deliveryId = deliveries[0].GetProperty("id").GetGuid();

        (await scenario.Client.PutAsJsonAsync(
            $"/api/v1/contacts/{scenario.ContactId}/communication-preferences",
            new
            {
                channel = "Email",
                purpose = "CommercialRelationship",
                state = "OptOut",
                legalBasis = (string?)null,
                evidence = (string?)null,
                source = "crm",
            })).EnsureSuccessStatusCode();

        scenario.Channel.FailWith = null;
        var retry = await scenario.Client.PostAsync(
            $"/api/v1/communication-deliveries/{deliveryId}/retry", null);

        Assert.Equal(HttpStatusCode.BadRequest, retry.StatusCode);
        Assert.Equal(0, scenario.Channel.Count);
    }

    [Fact]
    public async Task O_retry_nao_reenvia_o_que_ja_foi_entregue()
    {
        var scenario = await ArrangeAutomationAsync();

        await RunAsync(scenario.Factory);
        var deliveries = await DeliveriesAsync(scenario.Client);
        var deliveryId = deliveries[0].GetProperty("id").GetGuid();

        var retry = await scenario.Client.PostAsync(
            $"/api/v1/communication-deliveries/{deliveryId}/retry", null);

        Assert.Equal(HttpStatusCode.BadRequest, retry.StatusCode);
        Assert.Equal(1, scenario.Channel.Count);
    }

    [Fact]
    public async Task Quem_nasceu_em_29_de_fevereiro_e_cumprimentado_em_ano_comum()
    {
        var factory = CreateFactory();
        var client = await AdminClientAsync(factory);

        var companyId = await CreateCompanyAsync(client, $"Empresa {Guid.NewGuid():N}");
        var contactResponse = await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "Bruno Lima",
            email = "bissexto@example.com",
            isPrimary = true,
        });
        contactResponse.EnsureSuccessStatusCode();
        var contactId = (await contactResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        (await client.PostAsJsonAsync($"/api/v1/contacts/{contactId}/important-dates", new
        {
            type = "PersonBirthday",
            day = 29,
            month = 2,
            year = (int?)null,
            label = (string?)null,
            source = "crm",
        })).EnsureSuccessStatusCode();

        (await client.PutAsJsonAsync($"/api/v1/contacts/{contactId}/communication-preferences", new
        {
            channel = "Email",
            purpose = "CommercialRelationship",
            state = "OptIn",
            legalBasis = "Consentimento",
            evidence = (string?)null,
            source = "crm",
        })).EnsureSuccessStatusCode();

        var templateResponse = await client.PostAsJsonAsync("/api/v1/communication-templates", new
        {
            code = $"tpl-{Guid.NewGuid():N}",
            name = "Aniversário",
            category = "PersonBirthday",
            channel = "Email",
            purpose = "CommercialRelationship",
            subject = "Parabéns!",
            body = "Olá {{ contato.primeiroNome }}.",
            variables = new[] { "contato.primeiroNome" },
        });
        var templateId = (await templateResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();
        (await client.PostAsync($"/api/v1/communication-templates/{templateId}/activate", null))
            .EnsureSuccessStatusCode();

        var ruleResponse = await client.PostAsJsonAsync("/api/v1/communication-automations", new
        {
            name = "Aniversário",
            type = "PersonBirthday",
            templateId,
            sendHourLocal = 9,
        });
        var ruleId = (await ruleResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();
        (await client.PostAsync($"/api/v1/communication-automations/{ruleId}/activate", null))
            .EnsureSuccessStatusCode();

        var channel = (RecordingEmailChannel)factory.Services.GetRequiredService<IEmailDeliveryChannel>();

        await RunAsync(factory, new DateOnly(2026, 2, 27));
        Assert.Equal(0, channel.Count);

        await RunAsync(factory, new DateOnly(2026, 2, 28));
        Assert.Equal(1, channel.Count);
    }

    [Fact]
    public async Task O_historico_nao_carrega_corpo_nem_endereco()
    {
        var scenario = await ArrangeAutomationAsync();
        await RunAsync(scenario.Factory);

        var raw = await scenario.Client.GetStringAsync("/api/v1/communication-deliveries");

        Assert.DoesNotContain("aniversariante@example.com", raw, StringComparison.Ordinal);
        Assert.DoesNotContain("tudo de bom", raw, StringComparison.Ordinal);

        var deliveries = await DeliveriesAsync(scenario.Client);
        Assert.Equal(1, deliveries[0].GetProperty("templateRevisionNumber").GetInt32());
    }

    [Fact]
    public async Task O_historico_filtra_por_status()
    {
        var scenario = await ArrangeAutomationAsync();
        await RunAsync(scenario.Factory);

        var sent = await scenario.Client.GetFromJsonAsync<JsonElement>(
            "/api/v1/communication-deliveries?status=Sent");
        var skipped = await scenario.Client.GetFromJsonAsync<JsonElement>(
            "/api/v1/communication-deliveries?status=Skipped");

        Assert.Equal(1, sent.GetArrayLength());
        Assert.Equal(0, skipped.GetArrayLength());
    }

    [Fact]
    public async Task Comercial_le_o_historico_e_nao_liga_regra()
    {
        var scenario = await ArrangeAutomationAsync();

        var sales = await ClientForRoleAsync(
            scenario.Factory, BeTre.Leads.Application.Auth.AuthRoles.Comercial,
            $"auto-sales-{Guid.NewGuid():N}@example.com");

        Assert.Equal(
            HttpStatusCode.OK,
            (await sales.GetAsync("/api/v1/communication-deliveries")).StatusCode);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await sales.PostAsync(
                $"/api/v1/communication-automations/{scenario.RuleId}/deactivate", null)).StatusCode);
    }
}

public partial class IntegrationTests
{
    private static async Task<JsonElement> ContactTimelineAsync(HttpClient client, Guid contactId) =>
        await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/timeline?entityType=Contact&entityId={contactId}&page=1&pageSize=50");

    [Fact]
    public async Task Comunicacao_enviada_aparece_uma_vez_na_timeline()
    {
        var scenario = await ArrangeAutomationAsync();

        await RunAsync(scenario.Factory);
        await RunAsync(scenario.Factory);

        var timeline = await ContactTimelineAsync(scenario.Client, scenario.ContactId);
        var sent = timeline.GetProperty("items").EnumerateArray()
            .Where(item => item.GetProperty("eventType").GetString() == "CommunicationSent")
            .ToArray();

        Assert.Single(sent);
    }

    [Fact]
    public async Task O_evento_diz_canal_finalidade_e_template_sem_o_conteudo()
    {
        var scenario = await ArrangeAutomationAsync();
        await RunAsync(scenario.Factory);

        var raw = await scenario.Client.GetStringAsync(
            $"/api/v1/timeline?entityType=Contact&entityId={scenario.ContactId}&page=1&pageSize=50");

        Assert.DoesNotContain("tudo de bom", raw, StringComparison.Ordinal);
        Assert.DoesNotContain("aniversariante@example.com", raw, StringComparison.Ordinal);

        var timeline = await ContactTimelineAsync(scenario.Client, scenario.ContactId);
        var sent = timeline.GetProperty("items").EnumerateArray()
            .First(item => item.GetProperty("eventType").GetString() == "CommunicationSent");

        Assert.Equal("Email", sent.GetProperty("channel").GetString());
    }

    [Fact]
    public async Task Retry_bem_sucedido_nao_cria_um_segundo_evento()
    {
        var scenario = await ArrangeAutomationAsync();
        scenario.Channel.FailWith = EmailDeliveryFailure.Transient;

        await RunAsync(scenario.Factory);

        var deliveries = await DeliveriesAsync(scenario.Client);
        var deliveryId = deliveries[0].GetProperty("id").GetGuid();

        scenario.Channel.FailWith = null;
        (await scenario.Client.PostAsync(
            $"/api/v1/communication-deliveries/{deliveryId}/retry", null)).EnsureSuccessStatusCode();

        var timeline = await ContactTimelineAsync(scenario.Client, scenario.ContactId);
        var communication = timeline.GetProperty("items").EnumerateArray()
            .Where(item => item.GetProperty("eventType").GetString()!.StartsWith("Communication", StringComparison.Ordinal))
            .ToArray();

        Assert.Single(communication);
        Assert.Equal("CommunicationSent", communication[0].GetProperty("eventType").GetString());
    }

    [Fact]
    public async Task Falha_transitoria_nao_polui_a_timeline_comercial()
    {
        var scenario = await ArrangeAutomationAsync();
        scenario.Channel.FailWith = EmailDeliveryFailure.Transient;

        await RunAsync(scenario.Factory);

        var timeline = await ContactTimelineAsync(scenario.Client, scenario.ContactId);
        var communication = timeline.GetProperty("items").EnumerateArray()
            .Where(item => item.GetProperty("eventType").GetString()!.StartsWith("Communication", StringComparison.Ordinal))
            .ToArray();

        Assert.Empty(communication);
    }

    [Fact]
    public async Task Falha_definitiva_aparece_na_timeline()
    {
        var scenario = await ArrangeAutomationAsync();
        scenario.Channel.FailWith = EmailDeliveryFailure.Permanent;

        await RunAsync(scenario.Factory);

        var timeline = await ContactTimelineAsync(scenario.Client, scenario.ContactId);
        var failed = timeline.GetProperty("items").EnumerateArray()
            .Where(item => item.GetProperty("eventType").GetString() == "CommunicationFailed")
            .ToArray();

        Assert.Single(failed);
    }

    [Fact]
    public async Task Opt_out_fica_no_historico_de_envio_e_nao_na_timeline()
    {
        var scenario = await ArrangeAutomationAsync(optIn: false);

        await RunAsync(scenario.Factory);

        var deliveries = await DeliveriesAsync(scenario.Client);
        Assert.Equal("Skipped", deliveries[0].GetProperty("status").GetString());

        var timeline = await ContactTimelineAsync(scenario.Client, scenario.ContactId);
        var communication = timeline.GetProperty("items").EnumerateArray()
            .Where(item => item.GetProperty("eventType").GetString()!.StartsWith("Communication", StringComparison.Ordinal))
            .ToArray();

        Assert.Empty(communication);
    }
}
