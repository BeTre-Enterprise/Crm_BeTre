namespace BeTre.Leads.Domain.Auth;

public sealed class LoginLockout
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string EmailHash { get; private set; } = default!;
    public int FailedCount { get; private set; }
    public int LockoutLevel { get; private set; }
    public DateTime WindowStartedAtUtc { get; private set; }
    public DateTime? LockedUntilUtc { get; private set; }
    public DateTime? LastFailedAtUtc { get; private set; }
    public string? LastIpAddress { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    private LoginLockout() { }

    public LoginLockout(string emailHash, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(emailHash))
            throw new ArgumentException("Email hash is required.", nameof(emailHash));

        EmailHash = emailHash;
        WindowStartedAtUtc = nowUtc;
        CreatedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
    }

    public bool IsLocked(DateTime nowUtc) => LockedUntilUtc > nowUtc;

    public TimeSpan RegisterFailure(DateTime nowUtc, string? ipAddress)
    {
        if (nowUtc - WindowStartedAtUtc >= TimeSpan.FromMinutes(15))
        {
            FailedCount = 0;
            WindowStartedAtUtc = nowUtc;
        }

        FailedCount++;
        LastFailedAtUtc = nowUtc;
        LastIpAddress = string.IsNullOrWhiteSpace(ipAddress) ? null : ipAddress[..Math.Min(ipAddress.Length, 64)];
        UpdatedAtUtc = nowUtc;

        if (FailedCount < 5)
            return TimeSpan.Zero;

        FailedCount = 0;
        WindowStartedAtUtc = nowUtc;
        LockoutLevel = Math.Min(LockoutLevel + 1, 3);
        var duration = LockoutLevel switch
        {
            1 => TimeSpan.FromMinutes(15),
            2 => TimeSpan.FromMinutes(30),
            _ => TimeSpan.FromMinutes(60)
        };
        LockedUntilUtc = nowUtc.Add(duration);
        return duration;
    }
}
