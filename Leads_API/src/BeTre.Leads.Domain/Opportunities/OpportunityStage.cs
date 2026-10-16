using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Opportunities;

public sealed class OpportunityStage
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    public int? AttentionDays { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }

    private OpportunityStage() { }

    public static OpportunityStage Create(string name, int sortOrder) =>
        Create(name, description: null, sortOrder);

    public static OpportunityStage Create(string name, string? description, int sortOrder)
    {
        var stage = new OpportunityStage
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };

        stage.ApplyData(name, description, sortOrder);
        return stage;
    }

    public void Update(string name, string? description, int sortOrder, bool isActive) =>
        Update(name, description, sortOrder, isActive, AttentionDays);

    public void Update(string name, string? description, int sortOrder, bool isActive, int? attentionDays)
    {
        ApplyData(name, description, sortOrder);
        IsActive = isActive;
        SetAttentionDays(attentionDays);
        Touch();
    }

    public void SetAttentionDays(int? attentionDays)
    {
        if (attentionDays is <= 0)
            throw new DomainException("O prazo de atenção deve ser maior que zero.");

        AttentionDays = attentionDays;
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

    public void ChangeSortOrder(int sortOrder)
    {
        if (sortOrder <= 0)
            throw new DomainException("SortOrder deve ser maior que zero.");

        SortOrder = sortOrder;
        Touch();
    }

    public void SetTemporarySortOrder(int sortOrder)
    {
        if (sortOrder >= 0)
            throw new DomainException("A ordem temporária deve ser negativa.");

        SortOrder = sortOrder;
        Touch();
    }

    private void ApplyData(string name, string? description, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name é obrigatório.");
        if (sortOrder <= 0)
            throw new DomainException("SortOrder deve ser maior que zero.");

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        SortOrder = sortOrder;
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
