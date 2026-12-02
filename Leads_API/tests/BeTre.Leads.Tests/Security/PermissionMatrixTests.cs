using System.Reflection;
using System.Text.RegularExpressions;
using BeTre.Leads.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace BeTre.Leads.Tests.Security;

public sealed class PermissionMatrixTests
{
    private const string MatrixRelativePath = "docs/security/permission-matrix.md";

    private static string ReadMatrixDocument()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                MatrixRelativePath.Replace('/', Path.DirectorySeparatorChar));

            if (File.Exists(candidate))
                return File.ReadAllText(candidate);

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Nao foi possivel localizar {MatrixRelativePath}.");
    }

    private static IReadOnlyList<string> DocumentedCapabilities()
    {
        var document = ReadMatrixDocument();

        return Regex.Matches(document, @"`([a-z][a-z-]*\.[a-z][a-z-]*)`")
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    [Fact]
    public void Capability_names_are_unique_and_follow_the_naming_contract()
    {
        Assert.Equal(Capabilities.All.Count, Capabilities.All.Distinct(StringComparer.Ordinal).Count());

        foreach (var capability in Capabilities.All)
        {
            Assert.Matches("^[a-z][a-z-]*\\.[a-z][a-z-]*$", capability);
        }
    }

    [Fact]
    public void Every_capability_constant_is_listed_in_all()
    {
        var declared = typeof(Capabilities)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToList();

        Assert.Equal(declared.OrderBy(name => name, StringComparer.Ordinal),
            Capabilities.All.OrderBy(name => name, StringComparer.Ordinal));
    }

    [Fact]
    public void Every_capability_is_documented_and_every_documented_capability_exists()
    {
        var documented = DocumentedCapabilities();

        var missing = Capabilities.All.Except(documented, StringComparer.Ordinal).ToList();
        Assert.True(missing.Count == 0,
            $"Capabilities fora de {MatrixRelativePath}: {string.Join(", ", missing)}");

        var unknown = documented.Except(Capabilities.All, StringComparer.Ordinal).ToList();
        Assert.True(unknown.Count == 0,
            $"{MatrixRelativePath} cita capability que nao existe: {string.Join(", ", unknown)}");
    }

    [Fact]
    public void Read_only_role_never_receives_a_capability_that_changes_business_data()
    {

        var granted = RoleCapabilityMatrix.ForRole(AuthRoles.Leitura).Keys;

        var mutations = granted
            .Except(Capabilities.ReadOnly, StringComparer.Ordinal)
            .Except([Capabilities.NotificationsManageOwn], StringComparer.Ordinal)
            .ToList();

        Assert.True(mutations.Count == 0,
            $"`Leitura` recebeu capability de escrita: {string.Join(", ", mutations)}");
    }

    [Fact]
    public void The_only_write_capability_of_the_read_only_role_is_scoped_to_the_user()
    {

        var scope = RoleCapabilityMatrix.Resolve([AuthRoles.Leitura], Capabilities.NotificationsManageOwn);

        Assert.Equal(OwnershipScope.Mine, scope);
    }

    [Fact]
    public void Destructive_and_sensitive_capabilities_never_reach_the_plain_sales_role()
    {
        foreach (var capability in Capabilities.Destructive.Concat(Capabilities.Sensitive))
        {
            var scope = RoleCapabilityMatrix.Resolve([AuthRoles.Comercial], capability);

            Assert.True(scope is OwnershipScope.None or OwnershipScope.Mine,
                $"`Comercial` alcanca `{capability}` com escopo {scope}.");
        }
    }

    [Fact]
    public void Sensitive_capabilities_are_granted_by_name_never_by_role_family()
    {
        foreach (var capability in Capabilities.Sensitive)
        {
            Assert.Equal(OwnershipScope.None, RoleCapabilityMatrix.Resolve([AuthRoles.Leitura], capability));
        }

        string[] adminOnly =
        [
            Capabilities.LgpdRead, Capabilities.LgpdExport, Capabilities.LgpdAnonymize,
            Capabilities.UsersRead, Capabilities.UsersWrite,
            Capabilities.UsersResetPassword, Capabilities.UsersDelete,
        ];

        foreach (var capability in adminOnly)
        {
            Assert.Equal(OwnershipScope.All, RoleCapabilityMatrix.Resolve([AuthRoles.Admin], capability));
            Assert.Equal(OwnershipScope.None, RoleCapabilityMatrix.Resolve([AuthRoles.GestorComercial], capability));
        }
    }

    [Fact]
    public void Administrator_holds_every_capability()
    {
        foreach (var capability in Capabilities.All)
        {
            Assert.Equal(OwnershipScope.All, RoleCapabilityMatrix.Resolve([AuthRoles.Admin], capability));
        }
    }

    [Fact]
    public void Roles_add_up_to_the_widest_scope_never_the_narrowest()
    {

        var combined = RoleCapabilityMatrix.Resolve(
            [AuthRoles.Comercial, AuthRoles.GestorComercial],
            Capabilities.OpportunitiesDelete);

        Assert.Equal(OwnershipScope.All, combined);
    }

    [Fact]
    public void Team_scope_is_reserved_and_granted_to_nobody()
    {

        foreach (var role in AuthRoles.All)
        {
            var team = RoleCapabilityMatrix.ForRole(role)
                .Where(grant => grant.Value == OwnershipScope.Team)
                .Select(grant => grant.Key)
                .ToList();

            Assert.True(team.Count == 0, $"`{role}` recebeu escopo `team` em: {string.Join(", ", team)}");
        }
    }

    [Fact]
    public void Unknown_role_receives_nothing()
    {
        Assert.Empty(RoleCapabilityMatrix.ForRole("Financeiro"));
        Assert.False(RoleCapabilityMatrix.Allows(["Financeiro"], Capabilities.LeadsRead));
    }

    [Fact]
    public void Every_controller_endpoint_appears_in_the_matrix_document()
    {

        var document = ReadMatrixDocument();

        var actions = ControllerActions();

        Assert.NotEmpty(actions);

        var undocumented = new List<string>();

        foreach (var action in actions)
        {
            var name = $"{action.DeclaringType!.Name}.{action.Name}";

            if (!MatrixMentions(document, action))
                undocumented.Add(name);
        }

        Assert.True(undocumented.Count == 0,
            $"Endpoints sem linha em {MatrixRelativePath}: {string.Join(", ", undocumented)}");
    }

    private static readonly IReadOnlyDictionary<string, string> AuthorizationExceptions =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["LeadsController.Create"] = "captura publica do site, com rate limit e captcha",
            ["AuthController.Login"] = "autenticacao",
            ["AuthController.Refresh"] = "autenticacao pelo refresh cookie",
            ["AuthController.ForgotPassword"] = "autenticacao",
            ["AuthController.ResetPassword"] = "autenticacao pelo token do e-mail",
            ["AuthController.RequestAccess"] = "pedido publico de acesso",
            ["AuthController.Logout"] = "apenas limpa o cookie",
            ["AuthController.Me"] = "responde sobre a propria conta do token",
            ["AuthController.RequestEmailChange"] = "acao sobre a propria conta do token",
            ["AuthController.AdminCheck"] = "sonda de papel: a resposta e o proprio status",

            ["WhatsAppWebhookController.Verify"] = "verificacao da Meta pelo token; desligado por configuracao",
            ["WhatsAppWebhookController.Receive"] = "chamada da Meta autenticada pela assinatura do corpo; desligado por configuracao",

            ["PublicProposalsController.View"] = "link publico da versao, com token e rate limit",
            ["PublicProposalsController.Document"] = "link publico da versao, com token e rate limit",
            ["PublicProposalsController.Accept"] = "decisao do cliente pelo link publico",
            ["PublicProposalsController.Reject"] = "decisao do cliente pelo link publico",
        };

    [Fact]
    public void Every_endpoint_declares_a_capability_or_is_a_documented_exception()
    {

        var offenders = new List<string>();

        foreach (var action in ControllerActions())
        {
            var name = $"{action.DeclaringType!.Name}.{action.Name}";
            if (AuthorizationExceptions.ContainsKey(name)) continue;

            var policies = action.GetCustomAttributes<AuthorizeAttribute>()
                .Concat(action.DeclaringType.GetCustomAttributes<AuthorizeAttribute>())
                .Select(attribute => attribute.Policy)
                .Where(policy => policy is not null)
                .ToList();

            if (policies.Any(policy => Capabilities.All.Contains(policy!, StringComparer.Ordinal)))
                continue;

            offenders.Add(name);
        }

        Assert.True(offenders.Count == 0,
            $"Endpoints sem capability declarada: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void Documented_authorization_exceptions_still_exist()
    {

        var actions = ControllerActions()
            .Select(action => $"{action.DeclaringType!.Name}.{action.Name}")
            .ToHashSet(StringComparer.Ordinal);

        var stale = AuthorizationExceptions.Keys.Where(name => !actions.Contains(name)).ToList();

        Assert.True(stale.Count == 0, $"Excecoes de autorizacao orfas: {string.Join(", ", stale)}");
    }

    private static IReadOnlyList<MethodInfo> ControllerActions() =>
        typeof(Program).Assembly
            .GetTypes()
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract)
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(method => method.GetCustomAttributes<HttpMethodAttribute>().Any())
            .ToList();

    private static bool MatrixMentions(string document, MethodInfo action)
    {
        var httpAttribute = action.GetCustomAttributes<HttpMethodAttribute>().First();
        var verb = httpAttribute.HttpMethods.First().ToUpperInvariant();

        var controller = action.DeclaringType!;

        var controllerRoute = controller
            .GetCustomAttributes<RouteAttribute>()
            .Select(attribute => attribute.Template)
            .FirstOrDefault() ?? string.Empty;

        controllerRoute = controllerRoute.Replace(
            "[controller]",
            controller.Name.Replace("Controller", string.Empty).ToLowerInvariant());

        var template = httpAttribute.Template ?? string.Empty;

        var path = template.StartsWith("~", StringComparison.Ordinal)
            || template.StartsWith("/", StringComparison.Ordinal)
            ? template.TrimStart('~')
            : $"/{controllerRoute.Trim('/')}/{template}";

        path = Normalize(path);

        foreach (var line in document.Split('\n'))
        {
            if (!line.Contains(verb, StringComparison.Ordinal)) continue;
            if (Normalize(line).Contains(path, StringComparison.Ordinal)) return true;
        }

        return false;
    }

    private static string Normalize(string value)
    {
        var normalized = Regex.Replace(value, @"\{[^}]*\}", "{}");
        normalized = Regex.Replace(normalized, "/+", "/");
        return normalized.TrimEnd('/');
    }
}
