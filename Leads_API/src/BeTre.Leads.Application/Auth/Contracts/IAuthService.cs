using BeTre.Leads.Application.Auth.Dtos;

namespace BeTre.Leads.Application.Auth.Contracts;

public interface IAuthService
{
    Task<AuthResult?> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<AuthResult?> RefreshAsync(string refreshToken, CancellationToken ct);
    Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken ct);
    Task<AuthUserDto?> GetCurrentUserAsync(Guid userId, CancellationToken ct);
    Task RequestPasswordResetAsync(ForgotPasswordRequest request, CancellationToken ct);
    Task<bool> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct);
    Task RequestAccessAsync(AccessRequest request, CancellationToken ct);
}
