using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Pricing;

public static class PricingCalculator
{
    public const string DefaultCurrency = "BRL";

    public const decimal MaxMarkupPercent = 1000m;

    public const int MoneyScale = 2;

    public static PricingTotals Calculate(
        decimal baseCost,
        decimal? markupPercent,
        decimal? discountAmount,
        decimal? adjustmentAmount)
    {
        if (baseCost < 0)
            throw new DomainException("BaseCost nao pode ser negativo.");

        var cost = Money(baseCost);
        var markup = markupPercent ?? 0m;
        var discount = Money(discountAmount ?? 0m);
        var adjustment = Money(adjustmentAmount ?? 0m);

        if (markup < 0 || markup > MaxMarkupPercent)
            throw new DomainException($"MarkupPercent deve estar entre 0 e {MaxMarkupPercent:0} (por cento).");

        if (discount < 0)
            throw new DomainException("DiscountAmount nao pode ser negativo.");

        var gross = Money(cost * (1 + markup / 100m));

        if (discount > gross)
        {
            throw new DomainException(
                "DiscountAmount nao pode ser maior que o preco bruto. Revise o desconto ou o markup.");
        }

        var final = Money(gross - discount + adjustment);

        if (final < 0)
            throw new DomainException("FinalPrice nao pode ser negativo.");

        return new PricingTotals(cost, markup, gross, discount, adjustment, final);
    }

    public static decimal Money(decimal value) =>
        decimal.Round(value, MoneyScale, MidpointRounding.AwayFromZero);

    public static string NormalizeCurrency(string? currency)
    {
        var value = string.IsNullOrWhiteSpace(currency) ? DefaultCurrency : currency.Trim().ToUpperInvariant();
        if (value.Length != 3)
            throw new DomainException("Currency deve usar codigo ISO de 3 caracteres.");

        return value;
    }
}

public sealed record PricingTotals(
    decimal BaseCost,
    decimal MarkupPercent,
    decimal GrossPrice,
    decimal DiscountAmount,
    decimal AdjustmentAmount,
    decimal FinalPrice);
