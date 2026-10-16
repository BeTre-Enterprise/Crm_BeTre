using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BeTre.Leads.Application.Auth;

public partial class IntegrationTests
{
    private async Task<(HttpClient Client, Guid CompanyId)> ActivityContextAsync()
    {
        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, $"Atividades {Guid.NewGuid():N}"[..24]);
        return (client, companyId);
    }

    [Fact]
    public async Task Concluir_registra_desfecho_e_quem_concluiu()
    {
        var (client, companyId) = await ActivityContextAsync();

        var id = await CreateActivityAsync(client, links: new
        {
            type = "Call",
            subject = "Retomar proposta",
            dueAt = DateTime.UtcNow.AddDays(1),
            companyId
        });

        var resp = await client.PostAsJsonAsync($"/api/v1/activities/{id}/complete", new
        {
            outcome = "NoAnswer",
            outcomeNotes = "Caixa postal nas duas tentativas."
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);

        Assert.Equal("Done", json.GetProperty("status").GetString());
        Assert.Equal("NoAnswer", json.GetProperty("outcome").GetString());
        Assert.Equal("Caixa postal nas duas tentativas.", json.GetProperty("outcomeNotes").GetString());

        Assert.NotEqual(JsonValueKind.Null, json.GetProperty("completedByUserId").ValueKind);
        Assert.NotEqual(JsonValueKind.Null, json.GetProperty("completedByName").ValueKind);
    }

    [Fact]
    public async Task Concluir_sem_corpo_continua_valendo()
    {

        var (client, companyId) = await ActivityContextAsync();

        var id = await CreateActivityAsync(client, links: new
        {
            type = "Meeting",
            subject = "Reunião de kickoff",
            dueAt = DateTime.UtcNow.AddDays(1),
            companyId
        });

        var resp = await client.PostAsync($"/api/v1/activities/{id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var json = await ReadJson(resp);
        Assert.Equal("Done", json.GetProperty("status").GetString());
        Assert.Equal("Successful", json.GetProperty("outcome").GetString());
    }

    [Fact]
    public async Task Iniciar_marca_em_andamento_sem_sair_do_aberto()
    {
        var (client, companyId) = await ActivityContextAsync();

        var id = await CreateActivityAsync(client, links: new
        {
            type = "WhatsApp",
            subject = "Responder cliente",
            dueAt = DateTime.UtcNow.AddHours(-2),
            companyId
        });

        var started = await ReadJson(await client.PostAsync($"/api/v1/activities/{id}/start", null));
        Assert.Equal("InProgress", started.GetProperty("status").GetString());

        var overdue = await ReadJson(await client.GetAsync("/api/v1/activities?scope=Overdue&pageSize=100"));
        var ids = overdue.GetProperty("items").EnumerateArray()
            .Select(x => Guid.Parse(x.GetProperty("id").GetString()!))
            .ToList();
        Assert.Contains(id, ids);
    }

    [Fact]
    public async Task Cancelar_nao_apaga_e_nao_conta_como_concluida()
    {
        var (client, companyId) = await ActivityContextAsync();

        var id = await CreateActivityAsync(client, links: new
        {
            type = "Meeting",
            subject = "Reunião que não vai acontecer",
            dueAt = DateTime.UtcNow.AddDays(2),
            companyId
        });

        var resp = await client.PostAsJsonAsync($"/api/v1/activities/{id}/cancel", new
        {
            reason = "Cliente adiou o projeto."
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await ReadJson(resp);
        Assert.Equal("Cancelled", json.GetProperty("status").GetString());
        Assert.Equal("Cliente adiou o projeto.", json.GetProperty("cancellationReason").GetString());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("completedAt").ValueKind);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/activities/{id}")).StatusCode);

        var done = await ReadJson(await client.GetAsync($"/api/v1/activities?status=Done&companyId={companyId}"));
        Assert.Equal(0, done.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Concluir_recorrente_agenda_a_proxima_uma_vez_so()
    {
        var (client, companyId) = await ActivityContextAsync();
        var dueAt = DateTime.UtcNow.Date.AddDays(1).AddHours(14);

        var id = await CreateActivityAsync(client, links: new
        {
            type = "FollowUp",
            subject = "Follow-up quinzenal",
            dueAt,
            companyId,
            recurrence = "Weekly",
            recurrenceInterval = 2
        });

        var created = await ReadJson(await client.GetAsync($"/api/v1/activities/{id}"));
        Assert.Equal(1, created.GetProperty("seriesSequence").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, created.GetProperty("nextOccurrenceAt").ValueKind);

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsync($"/api/v1/activities/{id}/complete", null)).StatusCode);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync($"/api/v1/activities/{id}/complete", null)).StatusCode);

        var series = await ReadJson(
            await client.GetAsync($"/api/v1/activities?companyId={companyId}&pageSize=100"));

        Assert.Equal(2, series.GetProperty("total").GetInt32());

        var next = series.GetProperty("items").EnumerateArray()
            .Single(x => x.GetProperty("seriesSequence").GetInt32() == 2);

        Assert.Equal("Open", next.GetProperty("status").GetString());
        Assert.Equal(
            created.GetProperty("seriesId").GetString(),
            next.GetProperty("seriesId").GetString());
        Assert.Equal(dueAt.AddDays(14), next.GetProperty("dueAt").GetDateTime());
    }

    [Fact]
    public async Task Atividade_avulsa_nao_gera_proxima_ocorrencia()
    {
        var (client, companyId) = await ActivityContextAsync();

        var id = await CreateActivityAsync(client, links: new
        {
            type = "Call",
            subject = "Ligação única",
            dueAt = DateTime.UtcNow.AddDays(1),
            companyId
        });

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsync($"/api/v1/activities/{id}/complete", null)).StatusCode);

        var all = await ReadJson(await client.GetAsync($"/api/v1/activities?companyId={companyId}"));
        Assert.Equal(1, all.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Interacao_sem_vinculo_e_recusada_com_400()
    {
        var client = await AdminClientAsync();

        var resp = await client.PostAsJsonAsync("/api/v1/activities", new
        {
            type = "Call",
            subject = "Ligação sem dono da história",
            dueAt = DateTime.UtcNow.AddDays(1)
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Prioridade_baixa_nao_vira_normal_no_caminho()
    {

        var (client, companyId) = await ActivityContextAsync();

        var id = await CreateActivityAsync(client, links: new
        {
            type = "Task",
            subject = "Tarefa sem pressa",
            dueAt = DateTime.UtcNow.AddDays(5),
            companyId,
            priority = "Low"
        });

        var json = await ReadJson(await client.GetAsync($"/api/v1/activities/{id}"));
        Assert.Equal("Low", json.GetProperty("priority").GetString());
    }

    [Fact]
    public async Task Escopo_de_hoje_segue_o_fuso_de_quem_pergunta()
    {
        var (client, companyId) = await ActivityContextAsync();
        var timeZone = ResolveDeterministicAgendaTimeZone(DateTime.UtcNow);

        var todayId = await CreateActivityAsync(client, links: new
        {
            type = "Meeting",
            subject = "Reunião de hoje",
            dueAt = DateTime.UtcNow.AddHours(2),
            companyId
        });

        await CreateActivityAsync(client, links: new
        {
            type = "Meeting",
            subject = "Reunião da semana que vem",
            dueAt = DateTime.UtcNow.AddDays(7),
            companyId
        });

        var today = await ReadJson(await client.GetAsync(
            $"/api/v1/activities?scope=Today&companyId={companyId}&timeZone={AgendaTimeZoneQuery(timeZone)}"));

        Assert.Equal(1, today.GetProperty("total").GetInt32());
        Assert.Equal(todayId, Guid.Parse(today.GetProperty("items")[0].GetProperty("id").GetString()!));
    }

    [Fact]
    public async Task Overdue_antigo_e_o_escopo_novo_dizem_a_mesma_coisa()
    {
        var (client, companyId) = await ActivityContextAsync();

        await CreateActivityAsync(client, links: new
        {
            type = "Call",
            subject = "Ligação atrasada",
            dueAt = DateTime.UtcNow.AddDays(-3),
            companyId
        });

        var legacy = await ReadJson(await client.GetAsync($"/api/v1/activities?overdue=true&companyId={companyId}"));
        var scoped = await ReadJson(await client.GetAsync($"/api/v1/activities?scope=Overdue&companyId={companyId}"));

        Assert.Equal(1, legacy.GetProperty("total").GetInt32());
        Assert.Equal(legacy.GetProperty("total").GetInt32(), scoped.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Leitura_nao_inicia_nem_cancela_atividade()
    {
        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var companyId = await CreateCompanyAsync(adminClient, "Atividades RBAC");

        var id = await CreateActivityAsync(adminClient, links: new
        {
            type = "Call",
            subject = "Atividade protegida",
            dueAt = DateTime.UtcNow.AddDays(1),
            companyId
        });

        var readerClient = await ClientForRoleAsync(factory, AuthRoles.Leitura, "activities-lifecycle-read@example.com");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await readerClient.PostAsync($"/api/v1/activities/{id}/start", null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await readerClient.PostAsync($"/api/v1/activities/{id}/cancel", null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await readerClient.PostAsync($"/api/v1/activities/{id}/complete", null)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await readerClient.GetAsync($"/api/v1/activities/{id}")).StatusCode);
    }

    [Fact]
    public async Task Desfecho_da_atividade_chega_a_timeline_do_negocio()
    {

        var client = await AdminClientAsync();
        var companyId = await CreateCompanyAsync(client, "Timeline de atividade");
        var stageId = await CreateOpportunityStageAsync(client, $"ACT {Guid.NewGuid():N}"[..18], 91);
        var opportunityId = await CreateOpportunityAsync(client, companyId, stageId, "Negócio com atividade");

        var id = await CreateActivityAsync(client, links: new
        {
            type = "Call",
            subject = "Ligação decisiva",
            dueAt = DateTime.UtcNow.AddDays(1),
            companyId,
            opportunityId
        });

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/v1/activities/{id}/complete", new
            {
                outcome = "Declined",
                outcomeNotes = "Optaram por concorrente."
            })).StatusCode);

        var timeline = await ReadJson(await client.GetAsync(
            $"/api/v1/timeline?entityType=Opportunity&entityId={opportunityId}&eventType=ActivityCompleted"));

        var events = timeline.GetProperty("items").EnumerateArray().ToList();
        Assert.Single(events);

        var metadata = events[0].GetProperty("metadata");
        Assert.Equal("Declined", metadata.GetProperty("outcome").GetString());
        Assert.Equal("Optaram por concorrente.", metadata.GetProperty("outcomeNotes").GetString());
        Assert.Equal(id.ToString(), metadata.GetProperty("activityId").GetString());
        Assert.NotEqual(JsonValueKind.Null, metadata.GetProperty("completedByUserId").ValueKind);
    }
}
