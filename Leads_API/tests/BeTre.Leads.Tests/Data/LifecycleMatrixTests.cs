using System.Reflection;
using System.Text.RegularExpressions;
using BeTre.Leads.Domain.Shared.Lifecycle;

namespace BeTre.Leads.Tests.Data;

public sealed class LifecycleMatrixTests
{
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LeadsApi.sln")))
                return directory.FullName;

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Raiz do repositorio nao encontrada.");
    }

    private static IEnumerable<string> SourceFiles(string relativeDirectory)
    {
        return Directory
            .EnumerateFiles(Path.Combine(RepositoryRoot(), relativeDirectory), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));
    }

    private static Type? DomainType(string aggregate) =>
        typeof(LifecyclePolicy).Assembly.GetTypes().SingleOrDefault(type => type.Name == aggregate);

    [Fact]
    public void Every_aggregate_in_the_matrix_exists_in_the_domain()
    {

        var missing = LifecyclePolicy.All
            .Where(rule => DomainType(rule.Aggregate) is null)
            .Select(rule => rule.Aggregate)
            .ToList();

        Assert.True(missing.Count == 0, $"Aggregate na matriz sem tipo no dominio: {string.Join(", ", missing)}");
    }

    [Fact]
    public void Every_aggregate_that_can_be_soft_deleted_carries_the_state_and_the_operation()
    {
        var offenders = new List<string>();

        foreach (var rule in LifecyclePolicy.All.Where(x => x.Allowed.Contains(LifecycleOperation.SoftDelete)))
        {
            var type = DomainType(rule.Aggregate)!;

            if (type.GetProperty("IsDeleted") is null)
                offenders.Add($"{rule.Aggregate}: sem IsDeleted");

            if (type.GetProperty("DeletedAt") is null)
                offenders.Add($"{rule.Aggregate}: sem DeletedAt");

            if (type.GetMethod("SoftDelete", BindingFlags.Public | BindingFlags.Instance) is null)
                offenders.Add($"{rule.Aggregate}: sem SoftDelete()");
        }

        Assert.True(offenders.Count == 0, string.Join("; ", offenders));
    }

    [Fact]
    public void Every_aggregate_that_can_be_archived_can_be_unarchived()
    {

        var offenders = LifecyclePolicy.All
            .Where(rule => rule.Allowed.Contains(LifecycleOperation.Archive))
            .Where(rule => DomainType(rule.Aggregate)!.GetMethod("Unarchive") is null)
            .Select(rule => rule.Aggregate)
            .ToList();

        Assert.True(offenders.Count == 0, $"Arquivavel sem volta: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void Every_aggregate_that_can_be_deactivated_can_be_reactivated()
    {
        var offenders = LifecyclePolicy.All
            .Where(rule => rule.Allowed.Contains(LifecycleOperation.Deactivate))
            .Where(rule => DomainType(rule.Aggregate)!.GetMethod("Deactivate") is null
                || DomainType(rule.Aggregate)!.GetMethod("Activate") is null)
            .Select(rule => rule.Aggregate)
            .ToList();

        Assert.True(offenders.Count == 0,
            $"Inativavel sem reativacao: {string.Join(", ", offenders)}. "
            + "Inativar por engano acontece; sem Activate a saida vira UPDATE no banco.");
    }

    [Fact]
    public void Soft_deleted_aggregates_are_hidden_by_a_query_filter()
    {

        var configurations = SourceFiles("src/BeTre.Leads.Infrastructure/Persistence/Configurations")
            .ToDictionary(path => Path.GetFileNameWithoutExtension(path), File.ReadAllText);

        var offenders = new List<string>();

        foreach (var rule in LifecyclePolicy.All.Where(x => x.Allowed.Contains(LifecycleOperation.SoftDelete)))
        {
            var key = $"{rule.Aggregate}Configuration";

            if (!configurations.TryGetValue(key, out var source))
            {
                offenders.Add($"{rule.Aggregate}: sem {key}");
                continue;
            }

            if (!source.Contains("HasQueryFilter", StringComparison.Ordinal))
                offenders.Add($"{rule.Aggregate}: {key} sem HasQueryFilter");
        }

        Assert.True(offenders.Count == 0, string.Join("; ", offenders));
    }

    private static readonly string[] AggregateInternalRemovals =
    [
        "ProposalRepository.cs",
        "EstimateRepository.cs",
        "UserManagementRepository.cs",
    ];

    private static readonly string[] TransientRecords =
    [
        "LoginLockoutService.cs",
        "RefreshTokenRepository.cs",
    ];

    [Fact]
    public void No_code_removes_a_row_of_an_aggregate_the_matrix_protects()
    {

        var pattern = new Regex(@"\.(Remove|RemoveRange|ExecuteDelete|ExecuteDeleteAsync)\s*\(", RegexOptions.Compiled);
        var hardDeletable = LifecyclePolicy.All
            .Where(rule => rule.Allowed.Contains(LifecycleOperation.HardDelete))
            .Select(rule => rule.Aggregate)
            .ToHashSet(StringComparer.Ordinal);

        var offenders = new List<string>();
        var root = RepositoryRoot();

        foreach (var directory in new[] { "src/BeTre.Leads.Application", "src/BeTre.Leads.Infrastructure" })
        {
            foreach (var file in SourceFiles(directory))
            {
                var name = Path.GetFileName(file);

                if (AggregateInternalRemovals.Contains(name) || TransientRecords.Contains(name))
                    continue;

                var source = File.ReadAllText(file);

                foreach (Match match in pattern.Matches(source))
                {
                    var line = source[..match.Index].Count(c => c == '\n') + 1;
                    var statement = source[match.Index..Math.Min(source.Length, match.Index + 120)].Split('\n')[0];

                    var path = Path.GetRelativePath(root, file).Replace('\\', '/');

                    if (hardDeletable.Any(aggregate => BelongsToModule(path, aggregate)))
                        continue;

                    offenders.Add($"{Path.GetRelativePath(root, file)}:{line} — {statement.Trim()}");
                }
            }
        }

        Assert.True(offenders.Count == 0,
            "Remocao de linha fora do que a matriz autoriza:\n  " + string.Join("\n  ", offenders)
            + "\nUse a operacao da matriz (soft delete, archive, deactivate) ou justifique o aggregate em LifecyclePolicy.");
    }

    private static bool BelongsToModule(string relativePath, string aggregate)
    {
        var module = aggregate switch
        {
            "RateCardRate" or "LaborRole" => "Modules/RateCard/",
            "User" => "Modules/Users/",
            "ServiceCatalogItem" => "Modules/ServiceCatalog/",

            "OpportunityStage" or "OpportunityCategory" => "Modules/Opportunities/",
            "OpportunityLossReason" or "LeadDisqualificationReason" => "Modules/CommercialReasons/",

            _ => $"Modules/{aggregate}s/"
        };

        return relativePath.Contains(module, StringComparison.Ordinal);
    }

    [Fact]
    public void The_documentation_describes_the_same_matrix_as_the_code()
    {

        var doc = File.ReadAllText(Path.Combine(RepositoryRoot(), "docs/data/lifecycle-matrix.md"));

        var documented = Regex
            .Matches(doc, @"^\|\s*`(?<aggregate>[A-Za-z]+)`\s*\|(?<operations>[^|]*)\|", RegexOptions.Multiline)
            .ToDictionary(
                match => match.Groups["aggregate"].Value,
                match => match.Groups["operations"].Value);

        var problems = new List<string>();

        foreach (var rule in LifecyclePolicy.All)
        {
            if (!documented.TryGetValue(rule.Aggregate, out var cell))
            {
                problems.Add($"{rule.Aggregate} nao esta na tabela do documento");
                continue;
            }

            foreach (var operation in Enum.GetValues<LifecycleOperation>())
            {
                var inDoc = cell.Contains(operation.ToString(), StringComparison.OrdinalIgnoreCase);
                var inCode = rule.Allowed.Contains(operation);

                if (inDoc != inCode)
                    problems.Add($"{rule.Aggregate}: {operation} no documento={inDoc}, no codigo={inCode}");
            }
        }

        foreach (var aggregate in documented.Keys.Except(LifecyclePolicy.All.Select(rule => rule.Aggregate)))
            problems.Add($"{aggregate} esta no documento e nao existe na matriz");

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void The_matrix_never_leaves_an_aggregate_without_a_way_out()
    {

        var silent = LifecyclePolicy.All
            .Where(rule => rule.Allowed.Count == 0 && rule.Rationale.Length < 40)
            .Select(rule => rule.Aggregate)
            .ToList();

        Assert.True(silent.Count == 0,
            $"Aggregate sem operacao e sem justificativa: {string.Join(", ", silent)}");
    }
}
