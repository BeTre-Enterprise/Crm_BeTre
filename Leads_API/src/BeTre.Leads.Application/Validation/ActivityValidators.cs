using BeTre.Leads.Application.Modules.Activities.Dtos;
using BeTre.Leads.Domain.Activities;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class ActivityUpsertRequestValidator : AbstractValidator<ActivityUpsertRequest>
{
    public ActivityUpsertRequestValidator()
    {
        RuleFor(x => x.type).IsInEnum();
        RuleFor(x => x.priority).IsInEnum();
        RuleFor(x => x.recurrence).IsInEnum();
        RuleFor(x => x.subject).NotEmpty().MaximumLength(180);
        RuleFor(x => x.body).MaximumLength(4000);
        RuleFor(x => x.customLabel).MaximumLength(60);
        RuleFor(x => x.timeZoneId).MaximumLength(60);
        RuleFor(x => x.dueAt)
            .NotNull()
            .WithMessage("Informe a data agendada do follow-up.");
        RuleFor(x => x.endAt)
            .GreaterThanOrEqualTo(x => x.startAt!.Value)
            .When(x => x.startAt is not null && x.endAt is not null)
            .WithMessage("EndAt não pode ser anterior a StartAt.");
        RuleFor(x => x.recurrenceInterval)
            .GreaterThan(0)
            .When(x => x.recurrence != ActivityRecurrence.None)
            .WithMessage("RecurrenceInterval deve ser maior que zero.");
        RuleFor(x => x.recurrenceUntil)
            .GreaterThan(x => x.dueAt!.Value)
            .When(x => x.recurrence != ActivityRecurrence.None && x.recurrenceUntil is not null && x.dueAt is not null)
            .WithMessage("RecurrenceUntil deve ser posterior à data agendada.");

        RuleFor(x => x.type)
            .Must((request, _) =>
                request.companyId is not null
                || request.contactId is not null
                || request.opportunityId is not null
                || request.leadId is not null)
            .When(x => ActivityTypeRules.RequiresContext(x.type))
            .WithMessage("Informe ao menos um vínculo (lead, empresa, contato ou oportunidade).");

        RuleFor(x => x.ownerUserId).NotEmpty().When(x => x.ownerUserId is not null);
        RuleFor(x => x.companyId).NotEmpty().When(x => x.companyId is not null);
        RuleFor(x => x.contactId).NotEmpty().When(x => x.contactId is not null);
        RuleFor(x => x.opportunityId).NotEmpty().When(x => x.opportunityId is not null);
        RuleFor(x => x.leadId).NotEmpty().When(x => x.leadId is not null);
    }
}
