using BeTre.Leads.Application.Modules.RateCard.Dtos;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class LaborRoleUpsertRequestValidator : AbstractValidator<LaborRoleUpsertRequest>
{
    public LaborRoleUpsertRequestValidator()
    {
        RuleFor(x => x.name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.level).MaximumLength(80);
        RuleFor(x => x.description).MaximumLength(2000);
    }
}

public sealed class RateCardUpsertRequestValidator : AbstractValidator<RateCardUpsertRequest>
{
    public RateCardUpsertRequestValidator()
    {
        RuleFor(x => x.laborRoleId).NotEmpty();
        RuleFor(x => x.hourlyRate).GreaterThan(0);
        RuleFor(x => x.currency).MaximumLength(3);
        RuleFor(x => x.validFrom).NotEmpty();
        RuleFor(x => x.validTo)
            .GreaterThanOrEqualTo(x => x.validFrom)
            .When(x => x.validTo is not null);
        RuleFor(x => x.notes).MaximumLength(2000);
    }
}
