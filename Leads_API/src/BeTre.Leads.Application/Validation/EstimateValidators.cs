using BeTre.Leads.Application.Modules.Estimates.Dtos;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class EstimateUpsertRequestValidator : AbstractValidator<EstimateUpsertRequest>
{
    public EstimateUpsertRequestValidator()
    {
        RuleFor(x => x.notes).MaximumLength(4000);
        RuleFor(x => x.currency).Length(3).When(x => !string.IsNullOrWhiteSpace(x.currency));
        RuleFor(x => x.markupPercent).InclusiveBetween(0m, 1000m).When(x => x.markupPercent is not null);
        RuleFor(x => x.discountAmount).GreaterThanOrEqualTo(0m).When(x => x.discountAmount is not null);

        RuleForEach(x => x.lines).ChildRules(line =>
        {
            line.RuleFor(x => x.laborRoleId).NotEmpty();
            line.RuleFor(x => x.description).MaximumLength(1000);
            line.RuleFor(x => x.hours).GreaterThan(0);
        });

        RuleForEach(x => x.assumptions)
            .NotEmpty()
            .MaximumLength(1000);

        RuleForEach(x => x.outOfScope)
            .NotEmpty()
            .MaximumLength(1000);
    }
}
