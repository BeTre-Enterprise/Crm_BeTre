using BeTre.Leads.Application.Modules.PricingTemplates.Dtos;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class PricingTemplateUpsertRequestValidator : AbstractValidator<PricingTemplateUpsertRequest>
{
    public PricingTemplateUpsertRequestValidator()
    {
        RuleFor(x => x.name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.description).MaximumLength(1000);
        RuleFor(x => x.currency).Length(3).When(x => !string.IsNullOrWhiteSpace(x.currency));
        RuleFor(x => x.defaultMarkupPercent).InclusiveBetween(0m, 1000m).When(x => x.defaultMarkupPercent is not null);
        RuleFor(x => x.defaultDiscountAmount).GreaterThanOrEqualTo(0m).When(x => x.defaultDiscountAmount is not null);
    }
}
