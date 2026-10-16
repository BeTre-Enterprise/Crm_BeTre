using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

public partial class IntegrationTests
{
    private static async Task<Guid> CreateContactWithEmailAsync(HttpClient client, string email)
    {
        var companyId = await CreateCompanyAsync(client, $"Empresa {Guid.NewGuid():N}");
        var response = await client.PostAsJsonAsync("/api/v1/contacts", new
        {
            companyId,
            name = "Titular das preferências",
            email,
            isPrimary = true
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task Sem_nada_registrado_o_comercial_nao_sai_e_o_transacional_sai()
    {

        var client = await AdminClientAsync();
        var contactId = await CreateContactWithEmailAsync(client, $"silencio-{Guid.NewGuid():N}@example.com");

        var comercial = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/contacts/{contactId}/communication-preferences/can-send?channel=Email&purpose=CommercialRelationship");
        var transacional = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/contacts/{contactId}/communication-preferences/can-send?channel=Email&purpose=Transactional");

        Assert.False(comercial.GetProperty("allowed").GetBoolean());
        Assert.Equal("NoConsent", comercial.GetProperty("reason").GetString());
        Assert.True(transacional.GetProperty("allowed").GetBoolean());
    }

    [Fact]
    public async Task Opt_in_em_email_nao_libera_WhatsApp()
    {

        var client = await AdminClientAsync();
        var contactId = await CreateContactWithEmailAsync(client, $"canais-{Guid.NewGuid():N}@example.com");

        (await client.PutAsJsonAsync($"/api/v1/contacts/{contactId}/communication-preferences", new
        {
            channel = "Email",
            purpose = "CommercialRelationship",
            state = "OptIn",
            legalBasis = "Consentimento",
            evidence = "Marcou a caixa no formulário do site.",
            source = "site"
        })).EnsureSuccessStatusCode();

        var email = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/contacts/{contactId}/communication-preferences/can-send?channel=Email&purpose=CommercialRelationship");
        var whatsapp = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/contacts/{contactId}/communication-preferences/can-send?channel=WhatsApp&purpose=CommercialRelationship");

        Assert.True(email.GetProperty("allowed").GetBoolean());
        Assert.False(whatsapp.GetProperty("allowed").GetBoolean());
        Assert.Equal("NoConsent", whatsapp.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task O_opt_out_repetido_nao_falha_nem_duplica_evidencia()
    {

        var client = await AdminClientAsync();
        var contactId = await CreateContactWithEmailAsync(client, $"idempotente-{Guid.NewGuid():N}@example.com");

        var body = new
        {
            channel = "Email",
            purpose = "CommercialRelationship",
            state = "OptOut",
            legalBasis = (string?)null,
            evidence = "Clicou em descadastrar.",
            source = "link-descadastro"
        };

        var primeira = await client.PutAsJsonAsync($"/api/v1/contacts/{contactId}/communication-preferences", body);
        var segunda = await client.PutAsJsonAsync($"/api/v1/contacts/{contactId}/communication-preferences", body);

        Assert.Equal(HttpStatusCode.OK, primeira.StatusCode);
        Assert.Equal(HttpStatusCode.OK, segunda.StatusCode);

        var history = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/contacts/{contactId}/communication-preferences/history");

        Assert.Equal(1, history.GetArrayLength());
    }

    [Fact]
    public async Task O_historico_guarda_a_mudanca_sem_sobrescrever_a_evidencia_anterior()
    {

        var client = await AdminClientAsync();
        var contactId = await CreateContactWithEmailAsync(client, $"historico-{Guid.NewGuid():N}@example.com");
        var url = $"/api/v1/contacts/{contactId}/communication-preferences";

        (await client.PutAsJsonAsync(url, new
        {
            channel = "Email",
            purpose = "CommercialRelationship",
            state = "OptIn",
            legalBasis = "Consentimento",
            evidence = "Marcou a caixa no formulário.",
            source = "site"
        })).EnsureSuccessStatusCode();

        (await client.PutAsJsonAsync(url, new
        {
            channel = "Email",
            purpose = "CommercialRelationship",
            state = "OptOut",
            legalBasis = (string?)null,
            evidence = "Respondeu pedindo para sair.",
            source = "e-mail"
        })).EnsureSuccessStatusCode();

        var history = await client.GetFromJsonAsync<JsonElement>($"{url}/history");
        var entries = history.EnumerateArray().ToList();

        Assert.Equal(2, entries.Count);

        Assert.Equal("OptOut", entries[0].GetProperty("state").GetString());
        Assert.Equal("OptIn", entries[0].GetProperty("previousState").GetString());
        Assert.Equal("Respondeu pedindo para sair.", entries[0].GetProperty("evidence").GetString());

        Assert.Equal("OptIn", entries[1].GetProperty("state").GetString());
        Assert.Equal("Marcou a caixa no formulário.", entries[1].GetProperty("evidence").GetString());
        Assert.Equal(JsonValueKind.Null, entries[1].GetProperty("previousState").ValueKind);
    }

    [Fact]
    public async Task Um_opt_in_sem_base_legal_e_recusado()
    {

        var client = await AdminClientAsync();
        var contactId = await CreateContactWithEmailAsync(client, $"sembase-{Guid.NewGuid():N}@example.com");

        var response = await client.PutAsJsonAsync(
            $"/api/v1/contacts/{contactId}/communication-preferences",
            new
            {
                channel = "Email",
                purpose = "CommercialRelationship",
                state = "OptIn",
                legalBasis = (string?)null,
                evidence = "Alguém disse que pode.",
                source = "importação"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task O_bloqueio_do_canal_impede_ate_o_transacional()
    {
        var client = await AdminClientAsync();
        var contactId = await CreateContactWithEmailAsync(client, $"bloqueio-{Guid.NewGuid():N}@example.com");

        (await client.PutAsJsonAsync($"/api/v1/contacts/{contactId}/communication-preferences", new
        {
            channel = "Email",
            purpose = (string?)null,
            state = "Blocked",
            legalBasis = (string?)null,
            evidence = "Pedido formal registrado no chamado 8801.",
            source = "jurídico"
        })).EnsureSuccessStatusCode();

        var transacional = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/contacts/{contactId}/communication-preferences/can-send?channel=Email&purpose=Transactional");

        Assert.False(transacional.GetProperty("allowed").GetBoolean());
        Assert.Equal("ChannelBlocked", transacional.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task A_exportacao_LGPD_devolve_as_preferencias_do_titular()
    {
        var client = await AdminClientAsync();
        var email = $"export-pref-{Guid.NewGuid():N}@example.com";
        var contactId = await CreateContactWithEmailAsync(client, email);

        (await client.PutAsJsonAsync($"/api/v1/contacts/{contactId}/communication-preferences", new
        {
            channel = "Email",
            purpose = "CommercialRelationship",
            state = "OptOut",
            legalBasis = (string?)null,
            evidence = "Respondeu pedindo para sair.",
            source = "e-mail"
        })).EnsureSuccessStatusCode();

        var export = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/lgpd/data-subjects/export?email={Uri.EscapeDataString(email)}");

        Assert.Equal(1, export.GetProperty("summary").GetProperty("communicationPreferences").GetInt32());

        var entity = export.GetProperty("entities").EnumerateArray()
            .Single(x => x.GetProperty("entityType").GetString() == "CommunicationPreference");

        Assert.Equal("OptOut", entity.GetProperty("personalFields").GetProperty("state").GetString());
    }

    [Fact]
    public async Task A_anonimizacao_apaga_a_evidencia_e_preserva_o_opt_out()
    {

        var client = await AdminClientAsync();
        var email = $"anon-pref-{Guid.NewGuid():N}@example.com";
        var contactId = await CreateContactWithEmailAsync(client, email);

        (await client.PutAsJsonAsync($"/api/v1/contacts/{contactId}/communication-preferences", new
        {
            channel = "Email",
            purpose = "CommercialRelationship",
            state = "OptOut",
            legalBasis = (string?)null,
            evidence = "Respondeu: não quero mais receber nada de vocês.",
            source = "e-mail"
        })).EnsureSuccessStatusCode();

        var anonymize = await client.PostAsJsonAsync("/api/v1/lgpd/anonymize", new
        {
            email,
            reason = "Pedido do titular registrado no chamado 4713.",
            scope = new { leads = true, contacts = true, activities = true }
        });
        anonymize.EnsureSuccessStatusCode();

        Assert.Equal(
            1,
            (await anonymize.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("counts").GetProperty("communicationPreferences").GetInt32());

        var preferences = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/contacts/{contactId}/communication-preferences");

        Assert.Equal("OptOut", preferences[0].GetProperty("state").GetString());
        Assert.Equal(JsonValueKind.Null, preferences[0].GetProperty("evidence").ValueKind);

        var decision = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/contacts/{contactId}/communication-preferences/can-send?channel=Email&purpose=CommercialRelationship");

        Assert.False(decision.GetProperty("allowed").GetBoolean());
        Assert.Equal("OptedOut", decision.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task A_mudanca_de_preferencia_e_auditada()
    {
        var client = await AdminClientAsync();
        var contactId = await CreateContactWithEmailAsync(client, $"auditoria-{Guid.NewGuid():N}@example.com");

        (await client.PutAsJsonAsync($"/api/v1/contacts/{contactId}/communication-preferences", new
        {
            channel = "WhatsApp",
            purpose = "CommercialRelationship",
            state = "OptOut",
            legalBasis = (string?)null,
            evidence = "Pediu no próprio WhatsApp.",
            source = "whatsapp"
        })).EnsureSuccessStatusCode();

        var logs = await client.GetFromJsonAsync<JsonElement>(
            "/api/v1/audit-logs?action=CommunicationPreferenceChanged");

        Assert.True(logs.GetProperty("total").GetInt32() >= 1);
    }
}
