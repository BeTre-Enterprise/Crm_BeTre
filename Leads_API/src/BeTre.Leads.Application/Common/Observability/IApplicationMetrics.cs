namespace BeTre.Leads.Application.Common.Observability;

public interface IApplicationMetrics
{

    void Count(string name, IReadOnlyDictionary<string, string>? tags = null);

    void Duration(string name, TimeSpan elapsed, IReadOnlyDictionary<string, string>? tags = null);
}

public sealed class NoOpApplicationMetrics : IApplicationMetrics
{
    public void Count(string name, IReadOnlyDictionary<string, string>? tags = null)
    {
    }

    public void Duration(string name, TimeSpan elapsed, IReadOnlyDictionary<string, string>? tags = null)
    {
    }
}
