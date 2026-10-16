namespace BeTre.Leads.Domain.Auth;

public sealed class UserRole
{
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }

    public User User { get; private set; } = default!;
    public Role Role { get; private set; } = default!;

    private UserRole() { }

    public UserRole(Guid userId, Guid roleId)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User id is required.", nameof(userId));

        if (roleId == Guid.Empty)
            throw new ArgumentException("Role id is required.", nameof(roleId));

        UserId = userId;
        RoleId = roleId;
    }
}
