using BeTre.Leads.Application.Modules.Deduplication.Dtos;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class MergeRequestValidator : AbstractValidator<MergeRequest>
{
    private static readonly string[] AllowedStrategies = ["winner", "loser", "preferNonEmpty"];

    public MergeRequestValidator()
    {
        RuleFor(x => x.loserId).NotEmpty();
        RuleFor(x => x.notes).MaximumLength(1000);
        RuleForEach(x => x.fieldStrategy)
            .Must(x => AllowedStrategies.Any(strategy => string.Equals(strategy, x.Value, StringComparison.OrdinalIgnoreCase)))
            .WithMessage("FieldStrategy aceita apenas winner, loser ou preferNonEmpty.");
    }
}
