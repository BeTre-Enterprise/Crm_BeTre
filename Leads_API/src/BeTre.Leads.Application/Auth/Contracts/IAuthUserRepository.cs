using BeTre.Leads.Domain.Auth;

namespace BeTre.Leads.Application.Auth.Contracts;

public interface IAuthUserRepository
{
    Task<User?> GetByEmailWithRolesAsync(string email, CancellationToken ct);
    Task<User?> GetByIdWithRolesAsync(Guid id, CancellationToken ct);
    Task<RefreshToken?> GetRefreshTokenWithUserAsync(string tokenHash, CancellationToken ct);
    Task AddRefreshTokenAsync(RefreshToken refreshToken, CancellationToken ct);

    Task<int> RevokeAllActiveRefreshTokensAsync(Guid userId, DateTime nowUtc, CancellationToken ct);
}
