using BeTre.Leads.Application.Modules.Proposals.Dtos;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class ProposalUpsertRequestValidator : AbstractValidator<ProposalUpsertRequest>
{
    public ProposalUpsertRequestValidator()
    {
        RuleFor(x => x.notes).MaximumLength(4000);
        RuleFor(x => x.items).NotEmpty();
        RuleFor(x => x.currency).Length(3).When(x => !string.IsNullOrWhiteSpace(x.currency));
        RuleFor(x => x.markupPercent).InclusiveBetween(0m, 1000m).When(x => x.markupPercent is not null);
        RuleFor(x => x.discountAmount).GreaterThanOrEqualTo(0m).When(x => x.discountAmount is not null);

        RuleForEach(x => x.items).ChildRules(item =>
        {
            item.RuleFor(x => x.title).NotEmpty().MaximumLength(300);
            item.RuleFor(x => x.description).MaximumLength(2000);

            item.RuleFor(x => x.quantity)
                .GreaterThan(0)
                .When(x => !ProposalItemNatureReader.IsNonFinancial(x.nature));
            item.RuleFor(x => x.unitPrice)
                .GreaterThanOrEqualTo(0)
                .When(x => !ProposalItemNatureReader.IsNonFinancial(x.nature));

            item.RuleFor(x => x.recurrenceInterval)
                .GreaterThanOrEqualTo(1)
                .When(x => x.recurrenceInterval is not null);
            item.RuleFor(x => x.recurrenceCycleCount)
                .GreaterThanOrEqualTo(1)
                .When(x => x.recurrenceCycleCount is not null);
        });

        RuleForEach(x => x.sections).ChildRules(section =>
        {
            section.RuleFor(x => x.title).NotEmpty().MaximumLength(160);
            section.RuleFor(x => x.content).NotEmpty().MaximumLength(8000);
            section.RuleFor(x => x.sortOrder).GreaterThan(0);
        });

        RuleFor(x => x.sections)
            .Must(sections => sections is null || sections.Select(section => section.sortOrder).Distinct().Count() == sections.Count)
            .WithMessage("A ordem das seções adicionais não pode se repetir.");
    }
}

public sealed class ProposalRejectRequestValidator : AbstractValidator<ProposalRejectRequest>
{
    public ProposalRejectRequestValidator()
    {
        RuleFor(x => x.reason).NotEmpty().MaximumLength(1000);
    }
}

internal static class ProposalItemNatureReader
{
    public static bool IsNonFinancial(string? nature) =>
        string.Equals(nature?.Trim(), "NonFinancial", StringComparison.OrdinalIgnoreCase);
}
