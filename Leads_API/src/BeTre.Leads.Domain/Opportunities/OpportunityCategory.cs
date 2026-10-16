using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Opportunities;

public sealed class OpportunityCategory
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }

    private OpportunityCategory() { }

    public static OpportunityCategory Create(string name, string? description)
    {
        var category = new OpportunityCategory();
        category.ApplyData(name, description);
        return category;
    }

    public void Update(string name, string? description, bool isActive)
    {
        ApplyData(name, description);
        IsActive = isActive;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        if (!IsActive) return;
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        if (IsActive)
            return;

        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    private void ApplyData(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Nome da categoria é obrigatório.");

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
