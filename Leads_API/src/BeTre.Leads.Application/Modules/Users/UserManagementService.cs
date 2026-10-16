using System.Security.Cryptography;
using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Auth.Contracts;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Application.Modules.Users.Dtos;
using BeTre.Leads.Application.Modules.Users.Interfaces;
using BeTre.Leads.Domain.Auth;
using FluentValidation;
using FluentValidation.Results;

namespace BeTre.Leads.Application.Modules.Users;

public sealed class UserManagementService : IUserManagementService
{

    private static readonly TimeSpan InviteLifetime = TimeSpan.FromMinutes(30);

    private readonly IUserManagementRepository _repo;
    private readonly IPasswordHashService _passwords;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly IEmailSender _email;
    private readonly IFrontendUrlProvider _frontendUrls;
    private readonly IValidator<UserCreateRequest> _createValidator;
    private readonly IValidator<UserUpdateRequest> _updateValidator;
    private readonly IPasswordResetTokenService _accessTokens;
    private readonly IAuthUserRepository _authUsers;

    public UserManagementService(
        IUserManagementRepository repo,
        IPasswordHashService passwords,
        IUnitOfWork uow,
        IAuditWriter audit,
        IEmailSender email,
        IFrontendUrlProvider frontendUrls,
        IValidator<UserCreateRequest> createValidator,
        IValidator<UserUpdateRequest> updateValidator,
        IPasswordResetTokenService accessTokens,
        IAuthUserRepository authUsers)
    {
        _repo = repo;
        _passwords = passwords;
        _uow = uow;
        _audit = audit;
        _email = email;
        _frontendUrls = frontendUrls;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _accessTokens = accessTokens;
        _authUsers = authUsers;
    }

    public Task<PagedResult<UserDto>> SearchAsync(UserListRequest request, CancellationToken ct)
    {
        return _repo.SearchAsync(request, ct);
    }

    public Task<UserDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return _repo.GetDtoByIdAsync(id, ct);
    }

    public async Task<UserDto> CreateAsync(UserCreateRequest request, CancellationToken ct)
    {
        await _createValidator.ValidateAndThrowAsync(request, ct);
        var email = NormalizeEmail(request.email);

        if (await _repo.EmailExistsAsync(email, exceptId: null, ct))
            throw FieldValidation("email", "E-mail já cadastrado.");

        var roles = await ResolveRolesAsync(request.roles, ct);
        var pending = User.Create(request.name, email, "pending");

        var user = User.Create(pending.Name, pending.Email, _passwords.HashPassword(pending, UnguessableSecret()));
        foreach (var role in roles)
            user.AddRole(role);

        await _repo.AddAsync(user, ct);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(user.Id, ct) ?? Map(user);
        await WriteAuditAsync(AuditActions.UserCreate, user.Id, null, new
        {
            dto.Id,
            dto.Name,
            dto.Email,
            dto.Roles,
            dto.IsActive
        }, ct);

        await SendAccessInviteAsync(user, dto.Name, dto.Email, ct);

        return dto;
    }

    public async Task<UserDto?> UpdateAsync(Guid id, UserUpdateRequest request, CancellationToken ct)
    {
        await _updateValidator.ValidateAndThrowAsync(request, ct);
        var email = NormalizeEmail(request.email);

        var user = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (user is null)
            return null;

        if (await _repo.EmailExistsAsync(email, exceptId: id, ct))
            throw FieldValidation("email", "E-mail já cadastrado.");

        var roles = await ResolveRolesAsync(request.roles, ct);
        var oldValues = Snapshot(user);

        await EnsureCanChangeAdminRoleAsync(user, roles, ct);
        user.UpdateProfile(request.name, email);
        user.ReplaceRoles(roles);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(user);
        await WriteAuditAsync(AuditActions.UserUpdate, id, oldValues, new
        {
            dto.Id,
            dto.Name,
            dto.Email,
            dto.Roles,
            dto.IsActive
        }, ct);

        return dto;
    }

    public async Task<UserDto?> ActivateAsync(Guid id, CancellationToken ct)
    {
        var user = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (user is null)
            return null;

        var oldValues = Snapshot(user);
        user.Activate();
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(user);
        await WriteAuditAsync(AuditActions.UserActivate, id, oldValues, new { dto.Id, dto.IsActive }, ct);
        return dto;
    }

    public async Task<UserDto?> DeactivateAsync(Guid id, CancellationToken ct)
    {
        var user = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (user is null)
            return null;

        await EnsureCanDeactivateAsync(user, ct);

        var oldValues = Snapshot(user);
        user.Deactivate();
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(user);
        await WriteAuditAsync(AuditActions.UserDeactivate, id, oldValues, new { dto.Id, dto.IsActive }, ct);
        return dto;
    }

    public async Task<bool> DeleteAsync(Guid id, Guid actorUserId, CancellationToken ct)
    {
        var user = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (user is null)
            return false;

        EnsureCanDelete(user, actorUserId);

        var blockers = await _repo.GetDeletionBlockersAsync(id, ct);
        if (blockers.Count > 0)
        {

            var detail = string.Join(", ", blockers.Select(blocker => $"{blocker.count} {blocker.reference}"));

            throw new ValidationException(
                $"Usuario possui historico no CRM ({detail}) e nao pode ser excluido. " +
                "Redistribua os registros ou desative o acesso.");
        }

        var oldValues = new
        {
            user.Id,
            Roles = user.UserRoles.Select(x => x.Role.Name).OrderBy(x => x).ToArray(),
            user.IsActive
        };
        _repo.Remove(user);
        await _uow.CommitAsync(ct);

        await WriteAuditAsync(AuditActions.UserDelete, id, oldValues, new { deleted = true }, ct);
        return true;
    }

    public async Task<AccessInviteResultDto?> IssueAccessInviteAsync(Guid id, CancellationToken ct)
    {
        var user = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (user is null)
            return null;

        user.SetPasswordHash(_passwords.HashPassword(user, UnguessableSecret()));

        var revokedSessions = await _authUsers.RevokeAllActiveRefreshTokensAsync(user.Id, DateTime.UtcNow, ct);
        await _uow.CommitAsync(ct);

        var expiresAt = await SendAccessInviteAsync(user, user.Name, user.Email, ct);

        await WriteAuditAsync(
            AuditActions.UserResetPassword,
            id,
            null,
            new { user.Id, accessReissued = true, revokedSessions },
            ct);

        return new AccessInviteResultDto(user.Id, user.Email, expiresAt, revokedSessions);
    }

    public async Task<UserAccessDto?> GetAccessAsync(Guid id, CancellationToken ct)
    {
        var dto = await _repo.GetDtoByIdAsync(id, ct);
        if (dto is null)
            return null;

        var capabilities = Capabilities.All
            .Select(capability => (capability, scope: RoleCapabilityMatrix.Resolve(dto.Roles, capability)))
            .Where(entry => entry.scope != OwnershipScope.None)
            .ToDictionary(
                entry => entry.capability,
                entry => entry.scope.ToString().ToLowerInvariant(),
                StringComparer.Ordinal);

        return new UserAccessDto(dto, capabilities);
    }

    private async Task<DateTime> SendAccessInviteAsync(User user, string name, string email, CancellationToken ct)
    {
        var token = _accessTokens.Create(user);
        var expiresAt = DateTime.UtcNow.Add(InviteLifetime);

        await _email.SendAccessInviteAsync(name, email, _frontendUrls.BuildResetPasswordUrl(token), expiresAt, ct);

        return expiresAt;
    }

    private static string UnguessableSecret() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    private async Task<IReadOnlyCollection<Role>> ResolveRolesAsync(string[] requestedRoles, CancellationToken ct)
    {
        var normalized = requestedRoles
            .Select(role => AuthRoles.All.Single(valid => string.Equals(valid, role.Trim(), StringComparison.OrdinalIgnoreCase)))
            .OrderBy(x => x)
            .ToArray();

        var roles = await _repo.GetRolesByNamesAsync(normalized, ct);
        if (roles.Count != normalized.Length)
            throw FieldValidation("roles", "Um ou mais papéis não estão cadastrados no banco.");

        return roles;
    }

    private static ValidationException FieldValidation(string propertyName, string message)
    {
        return new ValidationException(new[] { new ValidationFailure(propertyName, message) });
    }

    private async Task EnsureCanDeactivateAsync(User user, CancellationToken ct)
    {
        if (!IsActiveAdmin(user))
            return;

        if (await _repo.CountActiveAdminsAsync(ct) <= 1)
            throw new ValidationException("Nao e permitido desativar o ultimo admin ativo.");
    }

    private async Task EnsureCanChangeAdminRoleAsync(User user, IReadOnlyCollection<Role> newRoles, CancellationToken ct)
    {
        if (!IsActiveAdmin(user) || newRoles.Any(x => x.Name == AuthRoles.Admin))
            return;

        if (await _repo.CountActiveAdminsAsync(ct) <= 1)
            throw new ValidationException("Nao e permitido remover o papel Admin do ultimo admin ativo.");
    }

    private static void EnsureCanDelete(User user, Guid actorUserId)
    {
        if (user.Id == actorUserId)
            throw new ValidationException("Nao e permitido excluir o proprio usuario pela administracao. Use Configuracoes para solicitar exclusao da conta.");

        if (HasAdminRole(user))
            throw new ValidationException("Nao e permitido excluir usuarios com papel Admin. Remova o papel Admin ou desative o acesso conforme a politica.");
    }

    private static bool IsActiveAdmin(User user)
    {
        return user.IsActive && user.UserRoles.Any(x => x.Role.Name == AuthRoles.Admin);
    }

    private static bool HasAdminRole(User user)
    {
        return user.UserRoles.Any(x => x.Role.Name == AuthRoles.Admin);
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    private static object Snapshot(User user)
    {
        return new
        {
            user.Id,
            user.Name,
            user.Email,
            Roles = user.UserRoles.Select(x => x.Role.Name).OrderBy(x => x).ToArray(),
            user.IsActive
        };
    }

    private async Task WriteAuditAsync(string action, Guid userId, object? oldValues, object newValues, CancellationToken ct)
    {
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: action,
            EntityType: "User",
            EntityId: userId.ToString(),
            OldValuesJson: oldValues is null ? null : JsonSerializer.Serialize(oldValues),
            NewValuesJson: JsonSerializer.Serialize(newValues)), ct);
    }

    private static UserDto Map(User user)
    {
        return new UserDto(
            user.Id,
            user.Name,
            user.Email,
            user.UserRoles.Select(x => x.Role.Name).OrderBy(x => x).ToArray(),
            user.IsActive,
            user.CreatedAt,
            user.UpdatedAt);
    }
}
