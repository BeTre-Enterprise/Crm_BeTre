using BeTre.Leads.Application.Modules.Opportunities.Dtos;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class OpportunityStageRequestValidator : AbstractValidator<OpportunityStageRequest>
{
    public OpportunityStageRequestValidator()
    {
        RuleFor(x => x.name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.description).MaximumLength(500);
        RuleFor(x => x.sortOrder).GreaterThanOrEqualTo(0);
    }
}

public sealed class OpportunityCategoryRequestValidator : AbstractValidator<OpportunityCategoryRequest>
{
    public OpportunityCategoryRequestValidator()
    {
        RuleFor(x => x.name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.description).MaximumLength(500);
    }
}

public sealed class OpportunityUpsertRequestValidator : AbstractValidator<OpportunityUpsertRequest>
{
    public OpportunityUpsertRequestValidator()
    {
        RuleFor(x => x.title).NotEmpty().MaximumLength(180);
        RuleFor(x => x.companyId).NotEmpty();
        RuleFor(x => x.stageId).NotEmpty();
        RuleFor(x => x.expectedValue).GreaterThanOrEqualTo(0).When(x => x.expectedValue is not null);
        RuleFor(x => x.probability).InclusiveBetween(0, 1).When(x => x.probability is not null);
    }
}

public sealed class MoveOpportunityStageRequestValidator : AbstractValidator<MoveOpportunityStageRequest>
{
    public MoveOpportunityStageRequestValidator()
    {
        RuleFor(x => x.stageId).NotEmpty();
        RuleFor(x => x.reason).MaximumLength(500).When(x => x.reason is not null);
    }
}

public sealed class MarkOpportunityWonRequestValidator : AbstractValidator<MarkOpportunityWonRequest>
{
    public MarkOpportunityWonRequestValidator()
    {
        RuleFor(x => x.wonValue).GreaterThanOrEqualTo(0).When(x => x.wonValue is not null);
    }
}

public sealed class MarkOpportunityLostRequestValidator : AbstractValidator<MarkOpportunityLostRequest>
{
    public MarkOpportunityLostRequestValidator()
    {
        RuleFor(x => x.reason).NotEmpty().MaximumLength(500);
    }
}
