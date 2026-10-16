namespace BeTre.Leads.Application.Auth.Contracts;

public sealed record LoginLockoutStatus(
    bool IsLocked,
    DateTime? LockedUntilUtc,
    int LockoutLevel,
    string IdentifierFingerprint);

public sealed record LoginFailureResult(
    bool IsLocked,
    TimeSpan LockoutDuration,
    int LockoutLevel,
    string IdentifierFingerprint);

public interface ILoginLockoutService
{
    Task<LoginLockoutStatus> GetStatusAsync(string email, CancellationToken ct);
    Task<LoginFailureResult> RegisterFailureAsync(string email, string? ipAddress, CancellationToken ct);
    Task ClearAsync(string email, CancellationToken ct);
}
