using BeTre.Leads.Application.Modules.Lgpd.Dtos;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class LgpdAnonymizeRequestValidator : AbstractValidator<LgpdAnonymizeRequest>
{
    public LgpdAnonymizeRequestValidator()
    {
        RuleFor(x => x.email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.reason).NotEmpty().MinimumLength(5).MaximumLength(1000);
    }
}
