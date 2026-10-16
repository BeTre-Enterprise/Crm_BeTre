namespace BeTre.Leads.Domain.Auth;

public sealed class Role
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;

    public ICollection<UserRole> UserRoles { get; private set; } = new List<UserRole>();

    private Role() { }

    public Role(Guid id, string name)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Role id is required.", nameof(id));

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Role name is required.", nameof(name));

        Id = id;
        Name = name.Trim();
    }
}
