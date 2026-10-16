using System.Reflection;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Infrastructure.Persistence;
using BeTre.Leads.Web.Middleware;

namespace BeTre.Leads.Tests.Architecture;

public sealed class LayerDependencyTests
{
    private static readonly Assembly Domain = typeof(Lead).Assembly;
    private static readonly Assembly Application = typeof(IUnitOfWork).Assembly;
    private static readonly Assembly Infrastructure = typeof(LeadsDbContext).Assembly;
    private static readonly Assembly Web = typeof(ExceptionHandlingMiddleware).Assembly;

    private const string DomainName = "BeTre.Leads.Domain";
    private const string ApplicationName = "BeTre.Leads.Application";
    private const string InfrastructureName = "BeTre.Leads.Infrastructure";
    private const string WebName = "BeTre.Leads.Web";

    private static string[] ReferencesOf(Assembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Select(x => x.Name ?? string.Empty)
            .ToArray();

    private static void AssertDoesNotReference(Assembly assembly, params string[] forbiddenAssemblyNames)
    {
        var references = ReferencesOf(assembly);
        var violations = forbiddenAssemblyNames.Where(references.Contains).ToArray();

        Assert.True(
            violations.Length == 0,
            $"{assembly.GetName().Name} nao pode referenciar {string.Join(", ", violations)} (ADR-0001).");
    }

    private static void AssertHasNoPackagePrefix(Assembly assembly, params string[] forbiddenPrefixes)
    {
        var violations = ReferencesOf(assembly)
            .Where(name => forbiddenPrefixes.Any(p => name.StartsWith(p, StringComparison.Ordinal)))
            .ToArray();

        Assert.True(
            violations.Length == 0,
            $"{assembly.GetName().Name} nao pode depender de {string.Join(", ", violations)} (ADR-0001).");
    }

    [Fact]
    public void Domain_nao_referencia_nenhuma_outra_camada()
    {
        AssertDoesNotReference(Domain, ApplicationName, InfrastructureName, WebName);
    }

    [Fact]
    public void Domain_nao_referencia_pacotes_de_infraestrutura_ou_web()
    {

        AssertHasNoPackagePrefix(
            Domain,
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore",
            "Microsoft.Extensions",
            "FluentValidation",
            "MailKit",
            "MimeKit",
            "Serilog",
            "OpenTelemetry",
            "Swashbuckle",
            "Polly");
    }

    [Fact]
    public void Application_nao_referencia_infrastructure_nem_web()
    {
        AssertDoesNotReference(Application, InfrastructureName, WebName);
    }

    [Fact]
    public void Application_nao_depende_de_ef_core_nem_de_aspnet()
    {

        AssertHasNoPackagePrefix(Application, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore");
    }

    [Fact]
    public void Application_referencia_domain()
    {
        Assert.Contains(DomainName, ReferencesOf(Application));
    }

    [Fact]
    public void Infrastructure_nao_referencia_web()
    {
        AssertDoesNotReference(Infrastructure, WebName);
    }

    [Fact]
    public void Infrastructure_referencia_application_e_domain()
    {
        var references = ReferencesOf(Infrastructure);
        Assert.Contains(ApplicationName, references);
        Assert.Contains(DomainName, references);
    }

    [Fact]
    public void DbContext_vive_apenas_na_infrastructure()
    {

        var violations = new[] { Domain, Application, Web }
            .SelectMany(assembly => assembly.GetTypes()
                .Where(t => t.BaseType?.FullName == "Microsoft.EntityFrameworkCore.DbContext")
                .Select(t => $"{assembly.GetName().Name}:{t.FullName}"))
            .ToArray();

        Assert.True(
            violations.Length == 0,
            $"DbContext so pode existir na Infrastructure; encontrado em {string.Join(", ", violations)}.");
    }

    [Fact]
    public void Entidades_de_dominio_nao_usam_data_annotations_de_persistencia()
    {

        var violations = Domain.GetTypes()
            .SelectMany(type => type
                .GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .SelectMany(member => member.GetCustomAttributesData())
                .Select(attribute => new { type, attribute }))
            .Where(x => x.attribute.AttributeType.Namespace is
                "System.ComponentModel.DataAnnotations" or
                "System.ComponentModel.DataAnnotations.Schema")
            .Select(x => $"{x.type.FullName} -> {x.attribute.AttributeType.Name}")
            .Distinct()
            .ToArray();

        Assert.True(
            violations.Length == 0,
            $"O mapeamento e responsabilidade da Infrastructure; encontrado: {string.Join(", ", violations)}.");
    }

    [Fact]
    public void Dominio_e_aplicacao_nao_leem_configuracao_do_ambiente()
    {
        var sources = Directory
            .EnumerateFiles(SolutionDirectory(), "*.cs", SearchOption.AllDirectories)
            .Where(path =>
                path.Contains(Path.Combine("src", DomainName), StringComparison.Ordinal) ||
                path.Contains(Path.Combine("src", ApplicationName), StringComparison.Ordinal));

        var violations = sources
            .Where(path => File.ReadAllText(path).Contains(
                "Environment.GetEnvironmentVariable", StringComparison.Ordinal))
            .Select(path => Path.GetFileName(path))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            violations.Length == 0,
            "Configuracao se resolve na composition root (ADR-0010). Leitura de ambiente em: "
                + string.Join(", ", violations));
    }

    private static string SolutionDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LeadsApi.sln")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        return directory!.FullName;
    }
}
