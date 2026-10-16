using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Auth.Contracts;
using BeTre.Leads.Application.Auth.Dtos;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.Notifications;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Domain.Auth;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BeTre.Leads.Application.Auth;

public sealed class AuthService : IAuthService
{
    private readonly IAuthUserRepository _users;
    private readonly IPasswordHashService _passwords;
    private readonly IJwtTokenService _tokens;
    private readonly IPasswordResetTokenService _passwordResetTokens;
    private readonly IEmailSender _email;
    private readonly IUnitOfWork _uow;
    private readonly IFrontendUrlProvider _frontendUrls;
    private readonly IAuditWriter _audit;
    private readonly INotificationDispatcher _notifications;

    public AuthService(
        IAuthUserRepository users,
        IPasswordHashService passwords,
        IJwtTokenService tokens,
        IPasswordResetTokenService passwordResetTokens,
        IEmailSender email,
        IUnitOfWork uow,
        IFrontendUrlProvider frontendUrls,
        IAuditWriter audit,
        INotificationDispatcher notifications)
    {
        _audit = audit;
        _notifications = notifications;
        _users = users;
        _passwords = passwords;
        _tokens = tokens;
        _passwordResetTokens = passwordResetTokens;
        _email = email;
        _uow = uow;
        _frontendUrls = frontendUrls;
    }

    public async Task<AuthResult?> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return null;

        var user = await _users.GetByEmailWithRolesAsync(request.Email, ct);

        if (user is null || !user.IsActive || !_passwords.VerifyPassword(user, request.Password))
            return null;

        return await CreateAuthResultAsync(user, ct);
    }

    public async Task<AuthResult?> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return null;

        var tokenHash = _tokens.HashRefreshToken(refreshToken);
        var persisted = await _users.GetRefreshTokenWithUserAsync(tokenHash, ct);
        var now = DateTime.UtcNow;

        if (persisted is null)
            return null;

        if (persisted.RevokedAt is not null)
        {
            var revoked = await _users.RevokeAllActiveRefreshTokensAsync(persisted.UserId, now, ct);

            await _notifications.DispatchAsync(new NotificationDispatchRequest(
                persisted.UserId,
                NotificationCatalog.SecuritySessionsRevoked,
                "Sessoes encerradas por seguranca",
                "Detectamos o uso de um token de acesso ja revogado e encerramos todas as suas sessoes. "
                + "Se nao foi voce, troque a senha agora.",
                persisted.UserId,
                Discriminator: now.Ticks.ToString(),
                MetadataJson: JsonSerializer.Serialize(new
                {
                    revokedSessions = revoked,
                    detectedAtUtc = now
                })), ct);

            await _uow.CommitAsync(ct);

            await _audit.WriteAsync(new AuditWriteRequest(
                Action: AuditActions.RefreshTokenReuseDetected,
                EntityType: "Auth",
                EntityId: persisted.UserId.ToString(),
                ActorUserId: persisted.UserId,
                MetadataJson: JsonSerializer.Serialize(new
                {
                    revokedSessions = revoked,
                    originalRevokedAt = persisted.RevokedAt,
                })), ct);

            return null;
        }

        if (!persisted.IsActive(now) || !persisted.User.IsActive)
            return null;

        var newRawToken = _tokens.CreateRefreshToken();
        var newHash = _tokens.HashRefreshToken(newRawToken);
        var expiresAt = _tokens.GetRefreshTokenExpiresAt();

        persisted.Revoke(newHash);
        await _users.AddRefreshTokenAsync(new RefreshToken(persisted.UserId, newHash, expiresAt), ct);
        await _uow.CommitAsync(ct);

        return new AuthResult(_tokens.CreateToken(ToDto(persisted.User)), newRawToken, expiresAt);
    }

    public async Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return;

        var persisted = await _users.GetRefreshTokenWithUserAsync(_tokens.HashRefreshToken(refreshToken), ct);
        if (persisted is null)
            return;

        persisted.Revoke();
        await _uow.CommitAsync(ct);
    }

    public async Task<AuthUserDto?> GetCurrentUserAsync(Guid userId, CancellationToken ct)
    {
        var user = await _users.GetByIdWithRolesAsync(userId, ct);

        if (user is null || !user.IsActive)
            return null;

        return ToDto(user);
    }

    public async Task RequestPasswordResetAsync(ForgotPasswordRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            return;

        var user = await _users.GetByEmailWithRolesAsync(request.Email, ct);
        if (user is null || !user.IsActive)
            return;

        var token = _passwordResetTokens.Create(user);
        await _email.SendPasswordResetAsync(
            user.Name,
            user.Email,
            _frontendUrls.BuildResetPasswordUrl(token),
            ct);
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Token) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            request.Password.Length < 10 ||
            request.Password.Length > 200)
            return false;

        var payload = _passwordResetTokens.Validate(request.Token);
        if (payload is null)
            return false;

        var user = await _users.GetByIdWithRolesAsync(payload.UserId, ct);
        if (user is null || !user.IsActive ||
            !CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(payload.PasswordFingerprint),
                SHA256.HashData(Encoding.UTF8.GetBytes(user.PasswordHash))))
            return false;

        user.SetPasswordHash(_passwords.HashPassword(user, request.Password));
        await _uow.CommitAsync(ct);
        return true;
    }

    public Task RequestAccessAsync(AccessRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Email) ||
            !request.Email.Contains('@'))
            throw new ArgumentException("Nome e e-mail válidos são obrigatórios.");

        return _email.SendAccessRequestAsync(
            request.Name.Trim(),
            request.Email.Trim().ToLowerInvariant(),
            request.Company?.Trim(),
            request.Message?.Trim(),
            ct);
    }

    private static AuthUserDto ToDto(User user)
    {
        var roles = user.UserRoles
            .Select(x => x.Role.Name)
            .OrderBy(x => x)
            .ToArray();

        return new AuthUserDto(user.Id, user.Name, user.Email, roles, user.IsActive, ResolveCapabilities(roles));
    }

    private static IReadOnlyDictionary<string, string> ResolveCapabilities(IReadOnlyList<string> roles)
    {
        return Capabilities.All
            .Select(capability => (capability, scope: RoleCapabilityMatrix.Resolve(roles, capability)))
            .Where(entry => entry.scope != OwnershipScope.None)
            .ToDictionary(
                entry => entry.capability,
                entry => entry.scope.ToString().ToLowerInvariant(),
                StringComparer.Ordinal);
    }

    private async Task<AuthResult> CreateAuthResultAsync(User user, CancellationToken ct)
    {
        var rawRefreshToken = _tokens.CreateRefreshToken();
        var expiresAt = _tokens.GetRefreshTokenExpiresAt();
        await _users.AddRefreshTokenAsync(new RefreshToken(user.Id, _tokens.HashRefreshToken(rawRefreshToken), expiresAt), ct);
        await _uow.CommitAsync(ct);

        return new AuthResult(_tokens.CreateToken(ToDto(user)), rawRefreshToken, expiresAt);
    }
}
