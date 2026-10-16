using System.Security.Cryptography;
using System.Text;
using BeTre.Leads.Application.Auth.Contracts;
using BeTre.Leads.Domain.Auth;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace BeTre.Leads.Infrastructure.Auth;

internal sealed class LoginLockoutService : ILoginLockoutService
{
    private readonly LeadsDbContext _db;
    private readonly TimeProvider _timeProvider;
    private readonly byte[] _hashKey;

    public LoginLockoutService(LeadsDbContext db, IConfiguration configuration, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
        var key = configuration["LOGIN_LOCKOUT_HASH_KEY"] ?? configuration["JWT_SECRET"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
            throw new InvalidOperationException("LOGIN_LOCKOUT_HASH_KEY or JWT_SECRET must have at least 32 characters.");
        _hashKey = Encoding.UTF8.GetBytes(key);
    }

    public async Task<LoginLockoutStatus> GetStatusAsync(string email, CancellationToken ct)
    {
        var emailHash = Hash(email);
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        try
        {
            var entry = await _db.LoginLockouts.AsNoTracking().SingleOrDefaultAsync(x => x.EmailHash == emailHash, ct);
            return new LoginLockoutStatus(
                entry?.IsLocked(now) == true,
                entry?.LockedUntilUtc,
                entry?.LockoutLevel ?? 0,
                Fingerprint(emailHash));
        }
        catch (Exception ex) when (IsMissingLockoutTable(ex))
        {
            return new LoginLockoutStatus(false, null, 0, Fingerprint(emailHash));
        }
    }

    public async Task<LoginFailureResult> RegisterFailureAsync(string email, string? ipAddress, CancellationToken ct)
    {
        var emailHash = Hash(email);
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                var entry = await _db.LoginLockouts.SingleOrDefaultAsync(x => x.EmailHash == emailHash, ct);
                var now = _timeProvider.GetUtcNow().UtcDateTime;

                if (entry is null)
                {
                    entry = new LoginLockout(emailHash, now);
                    _db.LoginLockouts.Add(entry);
                }

                if (entry.IsLocked(now))
                {
                    return new LoginFailureResult(true, entry.LockedUntilUtc!.Value - now, entry.LockoutLevel, Fingerprint(emailHash));
                }

                var duration = entry.RegisterFailure(now, ipAddress);
                await _db.SaveChangesAsync(ct);
                return new LoginFailureResult(duration > TimeSpan.Zero, duration, entry.LockoutLevel, Fingerprint(emailHash));
            }
            catch (Exception ex) when (IsMissingLockoutTable(ex))
            {
                DetachLockoutEntries();
                return new LoginFailureResult(false, TimeSpan.Zero, 0, Fingerprint(emailHash));
            }
            catch (DbUpdateException) when (attempt < 2)
            {
                DetachLockoutEntries();
            }
        }

        throw new InvalidOperationException("Unable to register login failure after concurrency retries.");
    }

    public async Task ClearAsync(string email, CancellationToken ct)
    {
        var emailHash = Hash(email);
        try
        {
            var entry = await _db.LoginLockouts.SingleOrDefaultAsync(x => x.EmailHash == emailHash, ct);
            if (entry is null)
                return;

            _db.LoginLockouts.Remove(entry);
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (IsMissingLockoutTable(ex))
        {
            DetachLockoutEntries();
        }
    }

    private string Hash(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return Convert.ToHexString(HMACSHA256.HashData(_hashKey, Encoding.UTF8.GetBytes(normalized)));
    }

    private static string Fingerprint(string emailHash) => emailHash[..12];

    private static bool IsMissingLockoutTable(Exception ex)
    {
        if (ex is PostgresException pg && pg.SqlState == PostgresErrorCodes.UndefinedTable)
            return pg.MessageText.Contains("AuthLoginLockouts", StringComparison.OrdinalIgnoreCase);

        return ex.InnerException is not null && IsMissingLockoutTable(ex.InnerException);
    }

    private void DetachLockoutEntries()
    {
        foreach (var entry in _db.ChangeTracker.Entries<LoginLockout>())
            entry.State = EntityState.Detached;
    }
}
