using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Users.Dtos;
using BeTre.Leads.Application.Modules.Users.Interfaces;
using BeTre.Leads.Domain.Auth;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Users.Repositories;

public sealed class UserManagementRepository : IUserManagementRepository
{
    private readonly LeadsDbContext _ctx;

    public UserManagementRepository(LeadsDbContext ctx)
    {
        _ctx = ctx;
    }

    public async Task<PagedResult<UserDto>> SearchAsync(UserListRequest request, CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);

        var query = _ctx.Users
            .AsNoTracking()
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.Role)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.query))
        {
            var term = request.query.Trim();
            query = query.Where(x => x.Name.Contains(term) || x.Email.Contains(term));
        }

        if (request.isActive is not null)
            query = query.Where(x => x.IsActive == request.isActive);

        if (!string.IsNullOrWhiteSpace(request.role))
        {
            var role = AuthRoles.All.FirstOrDefault(x => string.Equals(x, request.role.Trim(), StringComparison.OrdinalIgnoreCase));
            query = role is null
                ? query.Where(x => false)
                : query.Where(x => x.UserRoles.Any(ur => ur.Role.Name == role));
        }

        var total = await query.CountAsync(ct);
        var users = await ApplySort(query, request.sortBy, request.sortDir)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<UserDto>(users.Select(Map).ToArray(), total, page, pageSize);
    }

    public Task<User?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.Users.AsQueryable() : _ctx.Users.AsNoTracking();
        return query
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<UserDto?> GetDtoByIdAsync(Guid id, CancellationToken ct)
    {
        var user = await GetByIdAsync(id, tracking: false, ct);
        return user is null ? null : Map(user);
    }

    public Task AddAsync(User user, CancellationToken ct)
    {
        return _ctx.Users.AddAsync(user, ct).AsTask();
    }

    public void Remove(User user)
    {
        _ctx.UserRoles.RemoveRange(user.UserRoles);
        _ctx.Users.Remove(user);
    }

    public Task<bool> EmailExistsAsync(string email, Guid? exceptId, CancellationToken ct)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return _ctx.Users.AnyAsync(x => x.Email == normalized && (exceptId == null || x.Id != exceptId), ct);
    }

    public async Task<IReadOnlyCollection<Role>> GetRolesByNamesAsync(IEnumerable<string> roleNames, CancellationToken ct)
    {
        var names = roleNames.ToArray();
        return await _ctx.Roles
            .Where(x => names.Contains(x.Name))
            .ToArrayAsync(ct);
    }

    public Task<int> CountActiveAdminsAsync(CancellationToken ct)
    {
        return _ctx.Users.CountAsync(x => x.IsActive && x.UserRoles.Any(ur => ur.Role.Name == AuthRoles.Admin), ct);
    }

    public async Task<IReadOnlyList<UserDeletionBlockerDto>> GetDeletionBlockersAsync(Guid userId, CancellationToken ct)
    {

        var blockers = new List<UserDeletionBlockerDto>();

        async Task AddAsync(string reference, IQueryable<int> query)
        {
            var count = await query.CountAsync(ct);
            if (count > 0)
                blockers.Add(new UserDeletionBlockerDto(reference, count));
        }

        await AddAsync("leads", _ctx.Leads.Where(x => x.OwnerUserId == userId).Select(x => 1));
        await AddAsync("empresas", _ctx.Companies.Where(x => x.OwnerUserId == userId).Select(x => 1));
        await AddAsync("contatos", _ctx.Contacts.Where(x => x.OwnerUserId == userId).Select(x => 1));
        await AddAsync("oportunidades", _ctx.Opportunities.Where(x => x.OwnerUserId == userId).Select(x => 1));
        await AddAsync("atividades", _ctx.Activities.Where(x => x.OwnerUserId == userId).Select(x => 1));
        await AddAsync("notas", _ctx.Notes.Where(x => x.CreatedByUserId == userId).Select(x => 1));
        await AddAsync("anexos", _ctx.AttachmentMetadata.Where(x => x.UploadedByUserId == userId).Select(x => 1));
        await AddAsync("auditoria", _ctx.AuditLogs.Where(x => x.ActorUserId == userId).Select(x => 1));

        return blockers;
    }

    private static IQueryable<User> ApplySort(IQueryable<User> query, string? sortBy, string? sortDir)
    {
        var desc = !string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        return (sortBy ?? "createdAt").Trim().ToLowerInvariant() switch
        {
            "name" => desc ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name),
            "email" => desc ? query.OrderByDescending(x => x.Email) : query.OrderBy(x => x.Email),
            "isactive" => desc ? query.OrderByDescending(x => x.IsActive) : query.OrderBy(x => x.IsActive),
            "updatedat" => desc ? query.OrderByDescending(x => x.UpdatedAt) : query.OrderBy(x => x.UpdatedAt),
            _ => desc ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt)
        };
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
