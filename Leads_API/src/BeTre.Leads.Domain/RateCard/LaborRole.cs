using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.RateCard;

public sealed class LaborRole
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = default!;
    public string? Level { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }

    private LaborRole() { }

    public static LaborRole Create(string name, string? level, string? description)
    {
        var role = new LaborRole
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        role.ApplyData(name, level, description);
        return role;
    }

    public void Update(string name, string? level, string? description)
    {
        ApplyData(name, level, description);
        Touch();
    }

    public void Deactivate()
    {
        if (!IsActive)
            return;

        IsActive = false;
        Touch();
    }

    public void Activate()
    {
        if (IsActive)
            return;

        IsActive = true;
        Touch();
    }

    private void ApplyData(string name, string? level, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name e obrigatorio.");

        Name = name.Trim();
        Level = TrimToNull(level);
        Description = TrimToNull(description);
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
