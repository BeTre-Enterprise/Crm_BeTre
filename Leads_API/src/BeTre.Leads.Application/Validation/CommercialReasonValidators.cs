using BeTre.Leads.Application.Modules.CommercialReasons.Dtos;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class CommercialReasonCreateRequestValidator : AbstractValidator<CommercialReasonCreateRequest>
{
    public CommercialReasonCreateRequestValidator()
    {
        RuleFor(x => x.code).NotEmpty().MaximumLength(60);
        RuleFor(x => x.name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.description).MaximumLength(500);
        RuleFor(x => x.sortOrder).GreaterThanOrEqualTo(0);
    }
}

public sealed class CommercialReasonUpdateRequestValidator : AbstractValidator<CommercialReasonUpdateRequest>
{
    public CommercialReasonUpdateRequestValidator()
    {
        RuleFor(x => x.name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.description).MaximumLength(500);
        RuleFor(x => x.sortOrder).GreaterThanOrEqualTo(0);
    }
}
