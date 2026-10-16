using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Users.Dtos;

namespace BeTre.Leads.Application.Modules.Users.Interfaces;

public interface IUserManagementService
{
    Task<PagedResult<UserDto>> SearchAsync(UserListRequest request, CancellationToken ct);
    Task<UserDto?> GetByIdAsync(Guid id, CancellationToken ct);

    Task<UserAccessDto?> GetAccessAsync(Guid id, CancellationToken ct);

    Task<UserDto> CreateAsync(UserCreateRequest request, CancellationToken ct);
    Task<UserDto?> UpdateAsync(Guid id, UserUpdateRequest request, CancellationToken ct);
    Task<UserDto?> ActivateAsync(Guid id, CancellationToken ct);
    Task<UserDto?> DeactivateAsync(Guid id, CancellationToken ct);
    Task<bool> DeleteAsync(Guid id, Guid actorUserId, CancellationToken ct);

    Task<AccessInviteResultDto?> IssueAccessInviteAsync(Guid id, CancellationToken ct);
}
