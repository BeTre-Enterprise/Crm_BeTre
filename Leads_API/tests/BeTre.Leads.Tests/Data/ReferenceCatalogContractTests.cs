using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

public partial class IntegrationTests
{

    private static readonly (string Route, Type Controller)[] ReferenceCatalogs =
    [
        ("commercial-sources", typeof(CommercialSourcesController)),
        ("opportunity-loss-reasons", typeof(OpportunityLossReasonsController)),
        ("lead-disqualification-reasons", typeof(LeadDisqualificationReasonsController)),
        ("opportunity-categories", typeof(OpportunityCategoriesController)),
        ("opportunity-stages", typeof(OpportunityStagesController)),
    ];

    private sealed record EndpointShape(string Method, string Template, string Capability, string Statuses);

    private static IReadOnlyList<EndpointShape> ShapeOf(Type controller)
    {
        var shapes = new List<EndpointShape>();

        var actions = controller.GetMethods(
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly | BindingFlags.FlattenHierarchy)
            .Concat(controller.BaseType?.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly) ?? [])
            .Distinct();

        foreach (var action in actions)
        {
            var route = action.GetCustomAttributes<HttpMethodAttribute>().FirstOrDefault();
            if (route is null)
                continue;

            var capability = action.GetCustomAttribute<AuthorizeAttribute>()?.Policy ?? "(anonimo)";

            var statuses = action.GetCustomAttributes<ProducesResponseTypeAttribute>()
                .Select(x => x.StatusCode)
                .OrderBy(x => x)
                .ToArray();

            shapes.Add(new EndpointShape(
                route.HttpMethods.Single(),
                route.Template ?? string.Empty,
                capability,
                string.Join(",", statuses)));
        }

        return shapes.OrderBy(x => x.Template, StringComparer.Ordinal).ThenBy(x => x.Method, StringComparer.Ordinal).ToArray();
    }

    [Fact]
    public void Todo_catalogo_de_referencia_expoe_o_mesmo_contrato()
    {

        var baseline = ShapeOf(typeof(CommercialSourcesController));
        Assert.NotEmpty(baseline);

        var divergences = new List<string>();

        foreach (var (route, controller) in ReferenceCatalogs)
        {
            var shape = ShapeOf(controller)
                .Where(x => x.Template != "reorder")
                .ToArray();

            var missing = baseline.Where(b => !shape.Any(s => s.Method == b.Method && s.Template == b.Template));
            foreach (var gap in missing)
                divergences.Add($"{route}: falta {gap.Method} {gap.Template}");

            foreach (var endpoint in shape)
            {
                var reference = baseline.FirstOrDefault(b => b.Method == endpoint.Method && b.Template == endpoint.Template);
                if (reference is null)
                {
                    divergences.Add($"{route}: {endpoint.Method} {endpoint.Template} nao existe no contrato de referencia");
                    continue;
                }

                if (endpoint.Capability != reference.Capability)
                    divergences.Add($"{route}: {endpoint.Method} {endpoint.Template} exige {endpoint.Capability}, esperado {reference.Capability}");

                if (endpoint.Statuses != reference.Statuses)
                    divergences.Add($"{route}: {endpoint.Method} {endpoint.Template} declara [{endpoint.Statuses}], esperado [{reference.Statuses}]");
            }
        }

        Assert.True(divergences.Count == 0,
            "Catalogo de referencia com contrato divergente:\n  " + string.Join("\n  ", divergences));
    }

    [Fact]
    public void Exclusao_de_referencia_exige_capability_propria()
    {
        foreach (var (route, controller) in ReferenceCatalogs)
        {
            var delete = ShapeOf(controller).SingleOrDefault(x => x.Method == "DELETE");

            Assert.True(delete is not null, $"{route} nao expoe exclusao.");
            Assert.Equal(Capabilities.PipelineConfigDelete, delete!.Capability);
        }

        Assert.Contains(Capabilities.PipelineConfigDelete, Capabilities.Destructive);
    }

    [Theory]
    [InlineData("commercial-sources")]
    [InlineData("opportunity-loss-reasons")]
    [InlineData("lead-disqualification-reasons")]
    public async Task Referencia_nunca_usada_pode_ser_excluida(string route)
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        var created = await client.PostAsJsonAsync($"/api/v1/{route}", new
        {
            code = $"engano-{suffix}",
            name = $"Criado por engano {suffix}",
            description = (string?)null,
            sortOrder = 700
        });
        created.EnsureSuccessStatusCode();
        var id = Guid.Parse((await ReadJson(created)).GetProperty("id").GetString()!);

        var deleted = await client.DeleteAsync($"/api/v1/{route}/{id}?reason=Criado%20por%20engano");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var gone = await client.GetAsync($"/api/v1/{route}/{id}");
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [Fact]
    public async Task Origem_usada_por_lead_responde_conflito_nomeando_a_dependencia()
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var sourceId = await CreateSourceAsync(client, $"em-uso-{suffix}", $"Em uso {suffix}");

        var lead = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Lead que prende a origem",
            email = $"prende-{suffix}@exemplo.com",
            message = "Mensagem",
            consentAccepted = true,
            sourceId
        });
        lead.EnsureSuccessStatusCode();

        var response = await client.DeleteAsync($"/api/v1/commercial-sources/{sourceId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var error = await ReadJson(response);
        Assert.Equal("reference_in_use", error.GetProperty("code").GetString());

        var message = error.GetProperty("message").GetString()!;
        Assert.Contains("leads", message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("1", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Etapa_com_oportunidade_responde_conflito_e_continua_na_lista()
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];

        var companyId = await CreateCompanyAsync(client, $"Empresa Etapa {suffix}");
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa Em Uso {suffix}", 900);
        await CreateOpportunityAsync(client, companyId, stageId, $"Negocio {suffix}");

        var response = await client.DeleteAsync($"/api/v1/opportunity-stages/{stageId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("reference_in_use", (await ReadJson(response)).GetProperty("code").GetString());

        var list = await client.GetAsync("/api/v1/opportunity-stages");
        list.EnsureSuccessStatusCode();
        Assert.Contains(
            (await ReadJson(list)).EnumerateArray().Select(x => x.GetProperty("id").GetString()),
            id => id == stageId.ToString());
    }

    [Fact]
    public async Task Inativar_continua_liberado_para_referencia_em_uso()
    {

        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var sourceId = await CreateSourceAsync(client, $"inativavel-{suffix}", $"Inativavel {suffix}");

        var lead = await client.PostAsJsonAsync("/api/v1/admin/leads", new
        {
            name = "Lead historico",
            email = $"historico-{suffix}@exemplo.com",
            message = "Mensagem",
            consentAccepted = true,
            sourceId
        });
        lead.EnsureSuccessStatusCode();

        var deactivated = await client.PostAsync($"/api/v1/commercial-sources/{sourceId}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
        Assert.False((await ReadJson(deactivated)).GetProperty("isActive").GetBoolean());

        var stillThere = await client.GetAsync($"/api/v1/commercial-sources/{sourceId}");
        stillThere.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Listagem_de_etapas_filtra_ativas_como_os_demais_catalogos()
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var stageId = await CreateOpportunityStageAsync(client, $"Etapa Aposentada {suffix}", 910);

        (await client.PostAsync($"/api/v1/opportunity-stages/{stageId}/deactivate", null)).EnsureSuccessStatusCode();

        var all = await client.GetAsync("/api/v1/opportunity-stages");
        all.EnsureSuccessStatusCode();
        Assert.Contains(
            (await ReadJson(all)).EnumerateArray().Select(x => x.GetProperty("id").GetString()),
            id => id == stageId.ToString());

        var active = await client.GetAsync("/api/v1/opportunity-stages?activeOnly=true");
        active.EnsureSuccessStatusCode();
        Assert.DoesNotContain(
            (await ReadJson(active)).EnumerateArray().Select(x => x.GetProperty("id").GetString()),
            id => id == stageId.ToString());
    }

    [Theory]
    [InlineData("opportunity-stages")]
    [InlineData("opportunity-categories")]
    public async Task Nome_repetido_e_recusado_tambem_nos_catalogos_antigos(string route)
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var name = $"Repetido {suffix}";

        var first = await client.PostAsJsonAsync($"/api/v1/{route}", new { name, sortOrder = 920, isActive = true });
        first.EnsureSuccessStatusCode();

        var duplicate = await client.PostAsJsonAsync($"/api/v1/{route}", new { name, sortOrder = 921, isActive = true });
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
    }

    [Fact]
    public async Task Exclusao_de_referencia_e_auditada()
    {
        var client = await AdminClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var sourceId = await CreateSourceAsync(client, $"auditada-{suffix}", $"Auditada {suffix}");

        (await client.DeleteAsync($"/api/v1/commercial-sources/{sourceId}?reason=Criado%20por%20engano")).EnsureSuccessStatusCode();

        var audit = await client.GetAsync($"/api/v1/audit-logs?entityType=CommercialSource&entityId={sourceId}");
        audit.EnsureSuccessStatusCode();

        var actions = (await ReadJson(audit)).GetProperty("items").EnumerateArray()
            .Select(x => x.GetProperty("action").GetString())
            .ToList();

        Assert.Contains("CommercialSourceDelete", actions);
    }

    [Fact]
    public async Task Papel_sem_capability_de_exclusao_recebe_403()
    {
        var factory = CreateFactory();
        var adminClient = await AdminClientAsync(factory);
        var managerClient = await ClientForRoleAsync(factory, AuthRoles.GestorComercial, "catalog-delete-manager@example.com");

        var suffix = Guid.NewGuid().ToString("N")[..6];
        var sourceId = await CreateSourceAsync(adminClient, $"protegida-{suffix}", $"Protegida {suffix}");

        var forbidden = await managerClient.DeleteAsync($"/api/v1/commercial-sources/{sourceId}?reason=Teste");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var stillThere = await adminClient.GetAsync($"/api/v1/commercial-sources/{sourceId}");
        stillThere.EnsureSuccessStatusCode();
    }
}
