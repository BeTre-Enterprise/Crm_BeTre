using BeTre.Leads.Domain.Shared.Exceptions;
using BeTre.Leads.Domain.Shared.References;

namespace BeTre.Leads.Domain.CommercialSources;

public sealed class CommercialSource
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Code { get; private set; } = default!;

    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }

    public int SortOrder { get; private set; }

    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }

    private CommercialSource() { }

    public static CommercialSource Create(string code, string name, string? description, int sortOrder)
    {
        var source = new CommercialSource
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };

        source.ApplyCode(code);
        source.ApplyData(name, description, sortOrder);
        return source;
    }

    public void Update(string name, string? description, int sortOrder)
    {
        ApplyData(name, description, sortOrder);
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

    private void ApplyCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Code e obrigatorio.");

        var normalized = Normalize(code);

        if (normalized.Length == 0)
            throw new DomainException("Code precisa ter ao menos um caractere alfanumerico.");

        if (normalized.Length > 60)
            throw new DomainException("Code deve ter no maximo 60 caracteres.");

        Code = normalized;
    }

    private void ApplyData(string name, string? description, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name e obrigatorio.");

        if (name.Trim().Length > 120)
            throw new DomainException("Name deve ter no maximo 120 caracteres.");

        if (sortOrder < 0)
            throw new DomainException("SortOrder nao pode ser negativo.");

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        SortOrder = sortOrder;
    }

    public static string Normalize(string value) => ReferenceCode.Normalize(value);

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
