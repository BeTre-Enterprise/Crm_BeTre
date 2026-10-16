using BeTre.Leads.Application.Modules.CommercialSources.Dtos;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class CommercialSourceCreateRequestValidator : AbstractValidator<CommercialSourceCreateRequest>
{
    public CommercialSourceCreateRequestValidator()
    {
        RuleFor(x => x.code).NotEmpty().MaximumLength(60);
        RuleFor(x => x.name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.description).MaximumLength(500);
        RuleFor(x => x.sortOrder).GreaterThanOrEqualTo(0);
    }
}

public sealed class CommercialSourceUpdateRequestValidator : AbstractValidator<CommercialSourceUpdateRequest>
{
    public CommercialSourceUpdateRequestValidator()
    {
        RuleFor(x => x.name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.description).MaximumLength(500);
        RuleFor(x => x.sortOrder).GreaterThanOrEqualTo(0);
    }
}
