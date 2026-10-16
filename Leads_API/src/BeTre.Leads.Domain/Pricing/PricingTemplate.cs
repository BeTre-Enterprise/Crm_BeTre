using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Pricing;

public sealed class PricingTemplate
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public string Currency { get; private set; } = PricingCalculator.DefaultCurrency;
    public decimal DefaultMarkupPercent { get; private set; }
    public decimal DefaultDiscountAmount { get; private set; }
    public decimal DefaultAdjustmentAmount { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }

    private PricingTemplate() { }

    public static PricingTemplate Create(string name, string? description, string? currency, decimal? defaultMarkupPercent, decimal? defaultDiscountAmount, decimal? defaultAdjustmentAmount)
    {
        var template = new PricingTemplate { Id = Guid.NewGuid(), CreatedAt = DateTime.UtcNow, IsActive = true };
        template.Update(name, description, currency, defaultMarkupPercent, defaultDiscountAmount, defaultAdjustmentAmount);
        template.UpdatedAt = null;
        return template;
    }

    public void Update(string name, string? description, string? currency, decimal? defaultMarkupPercent, decimal? defaultDiscountAmount, decimal? defaultAdjustmentAmount)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name e obrigatorio.");

        var markup = defaultMarkupPercent ?? 0m;
        var discount = defaultDiscountAmount ?? 0m;
        var adjustment = defaultAdjustmentAmount ?? 0m;

        if (markup < 0 || markup > PricingCalculator.MaxMarkupPercent)
            throw new DomainException($"DefaultMarkupPercent deve estar entre 0 e {PricingCalculator.MaxMarkupPercent:0} (por cento).");

        if (discount < 0)
            throw new DomainException("DefaultDiscountAmount nao pode ser negativo.");

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Currency = PricingCalculator.NormalizeCurrency(currency);
        DefaultMarkupPercent = markup;
        DefaultDiscountAmount = discount;
        DefaultAdjustmentAmount = adjustment;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        if (!IsActive)
            return;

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
}
