using BeTre.Leads.Application.Auth.Contracts;
using BeTre.Leads.Domain.Auth;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Auth;

internal sealed class AuthUserRepository : IAuthUserRepository
{
    private readonly LeadsDbContext _db;

    public AuthUserRepository(LeadsDbContext db)
    {
        _db = db;
    }

    public Task<User?> GetByEmailWithRolesAsync(string email, CancellationToken ct)
    {
        var normalized = email.Trim().ToLowerInvariant();

        return _db.Users
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.Email == normalized, ct);
    }

    public Task<User?> GetByIdWithRolesAsync(Guid id, CancellationToken ct)
    {
        return _db.Users
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<RefreshToken?> GetRefreshTokenWithUserAsync(string tokenHash, CancellationToken ct)
    {
        return _db.RefreshTokens
            .Include(x => x.User)
            .ThenInclude(x => x.UserRoles)
            .ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash, ct);
    }

    public Task AddRefreshTokenAsync(RefreshToken refreshToken, CancellationToken ct)
    {
        return _db.RefreshTokens.AddAsync(refreshToken, ct).AsTask();
    }

    public async Task<int> RevokeAllActiveRefreshTokensAsync(Guid userId, DateTime nowUtc, CancellationToken ct)
    {

        var active = await _db.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null && token.ExpiresAt > nowUtc)
            .ToListAsync(ct);

        foreach (var token in active)
            token.Revoke();

        return active.Count;
    }
}
