namespace BeTre.Leads.Domain.Shared.ValueObjects;

public sealed class ConsentInfo
{

    public bool Accepted { get; }

    public string? Version { get; }

    public DateTime? Timestamp { get; }

    private ConsentInfo(bool accepted, string? version, DateTime? timestamp)
    {
        Accepted = accepted;
        Version = version;
        Timestamp = timestamp;
    }

    public static ConsentInfo Create(bool accepted, string? version)
    {
        return new ConsentInfo(
            accepted,
            version,
            accepted ? DateTime.UtcNow : null
        );
    }
}
