namespace BeTre.Leads.Application.Modules.GlobalSearch.Dtos;

public sealed record GlobalSearchScope(IReadOnlySet<string> Capabilities)
{
    public bool Can(string capability) => Capabilities.Contains(capability);

    public static GlobalSearchScope Empty { get; } =
        new(new HashSet<string>(StringComparer.Ordinal));
}

public sealed record GlobalSearchRequest(
    string Query,
    int Limit,
    GlobalSearchScope Scope);
