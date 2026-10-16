using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Users.Dtos;
using BeTre.Leads.Domain.Auth;

namespace BeTre.Leads.Application.Modules.Users.Interfaces;

public interface IUserManagementRepository
{
    Task<PagedResult<UserDto>> SearchAsync(UserListRequest request, CancellationToken ct);
    Task<User?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<UserDto?> GetDtoByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(User user, CancellationToken ct);
    void Remove(User user);
    Task<bool> EmailExistsAsync(string email, Guid? exceptId, CancellationToken ct);
    Task<IReadOnlyCollection<Role>> GetRolesByNamesAsync(IEnumerable<string> roleNames, CancellationToken ct);
    Task<int> CountActiveAdminsAsync(CancellationToken ct);

    Task<IReadOnlyList<UserDeletionBlockerDto>> GetDeletionBlockersAsync(Guid userId, CancellationToken ct);
}
