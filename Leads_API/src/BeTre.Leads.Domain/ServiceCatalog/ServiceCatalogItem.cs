using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.ServiceCatalog;

public sealed class ServiceCatalogItem
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public ServiceCatalogCategory Category { get; private set; }
    public string? Description { get; private set; }
    public ServiceCatalogDefaultUnit DefaultUnit { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Tags { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }

    private ServiceCatalogItem() { }

    public static ServiceCatalogItem Create(
        string code,
        string name,
        ServiceCatalogCategory category,
        string? description,
        ServiceCatalogDefaultUnit defaultUnit,
        string? tags)
    {
        var item = new ServiceCatalogItem
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        item.ApplyData(code, name, category, description, defaultUnit, tags);
        return item;
    }

    public void Update(
        string code,
        string name,
        ServiceCatalogCategory category,
        string? description,
        ServiceCatalogDefaultUnit defaultUnit,
        string? tags)
    {
        ApplyData(code, name, category, description, defaultUnit, tags);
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

    private void ApplyData(
        string code,
        string name,
        ServiceCatalogCategory category,
        string? description,
        ServiceCatalogDefaultUnit defaultUnit,
        string? tags)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Code e obrigatorio.");

        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name e obrigatorio.");

        if (!Enum.IsDefined(category))
            throw new DomainException("Category invalida.");

        if (!Enum.IsDefined(defaultUnit))
            throw new DomainException("DefaultUnit invalida.");

        Code = NormalizeCode(code);
        Name = name.Trim();
        Category = category;
        Description = TrimToNull(description);
        DefaultUnit = defaultUnit;
        Tags = TrimToNull(tags);
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }

    public static string NormalizeCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Code e obrigatorio.");

        return code.Trim().ToUpperInvariant();
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
