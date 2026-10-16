namespace BeTre.Leads.Application.Modules.Users.Dtos;

public sealed record UserListRequest(
    int page = 1,
    int pageSize = 20,
    string? query = null,
    bool? isActive = null,
    string? role = null,
    string? sortBy = null,
    string? sortDir = null);

public sealed record UserCreateRequest(
    string name,
    string email,
    string[] roles);

public sealed record UserUpdateRequest(
    string name,
    string email,
    string[] roles);

public sealed record AccessInviteResultDto(
    Guid userId,
    string email,
    DateTime expiresAt,
    int revokedSessions);

public sealed record UserDto(
    Guid Id,
    string Name,
    string Email,
    string[] Roles,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record UserAccessDto(
    UserDto user,
    IReadOnlyDictionary<string, string> capabilities);

public sealed record UserDeletionBlockerDto(string reference, int count);
