using BeTre.Leads.Application.Modules.Leads.Dtos;
using BeTre.Leads.Domain.Contacts;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class LeadAdminUpsertRequestValidator : AbstractValidator<LeadAdminUpsertRequest>
{
    public LeadAdminUpsertRequestValidator()
    {
        RuleFor(x => x.name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.email).NotEmpty().MaximumLength(254).EmailAddress();
        RuleFor(x => x.message).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.consentAccepted).Equal(true);

        RuleFor(x => x.consentVersion).MaximumLength(20);
        RuleFor(x => x.phone).MaximumLength(40);
        RuleFor(x => x.company).MaximumLength(120);
        RuleFor(x => x.subject).MaximumLength(120);
        RuleFor(x => x.service).MaximumLength(120);
        RuleFor(x => x.source).MaximumLength(60);
        RuleFor(x => x.lang).MaximumLength(10);
        RuleFor(x => x.utmSource).MaximumLength(120);
        RuleFor(x => x.utmMedium).MaximumLength(120);
        RuleFor(x => x.utmCampaign).MaximumLength(120);
        RuleFor(x => x.utmTerm).MaximumLength(120);
        RuleFor(x => x.utmContent).MaximumLength(120);
        RuleFor(x => x.pagePath).MaximumLength(300);
        RuleFor(x => x.pageReferrer).MaximumLength(500);
    }
}

public sealed class LeadAssignOwnerRequestValidator : AbstractValidator<LeadAssignOwnerRequest>
{
    public LeadAssignOwnerRequestValidator()
    {
        RuleFor(x => x.ownerUserId).NotEmpty();
    }
}

public sealed class LeadDiscardRequestValidator : AbstractValidator<LeadDiscardRequest>
{
    public LeadDiscardRequestValidator()
    {
        RuleFor(x => x.reason).MaximumLength(500);
    }
}

public sealed class LeadQualifyRequestValidator : AbstractValidator<LeadQualifyRequest>
{
    public LeadQualifyRequestValidator()
    {
        RuleFor(x => x.company).NotNull();
        RuleFor(x => x.contact).NotNull();
        RuleFor(x => x.opportunity).NotNull();

        RuleFor(x => x.ownerUserId).NotEmpty().When(x => x.ownerUserId is not null);

        When(x => x.company is not null, () =>
        {
            RuleFor(x => x.company.companyId).NotEmpty().When(x => x.company.companyId is not null);
            RuleFor(x => x.company.name).MaximumLength(120);
        });

        When(x => x.contact is not null, () =>
        {
            RuleFor(x => x.contact.contactId).NotEmpty().When(x => x.contact.contactId is not null);
            RuleFor(x => x.contact.name).MaximumLength(120);
            RuleFor(x => x.contact.email)
                .MaximumLength(254)
                .Must(Contact.IsValidEmail)
                .WithMessage("Email inválido.")
                .When(x => !string.IsNullOrWhiteSpace(x.contact.email));
        });

        When(x => x.opportunity is not null, () =>
        {
            RuleFor(x => x.opportunity.title).NotEmpty().MaximumLength(180);
            RuleFor(x => x.opportunity.stageId).NotEmpty().When(x => x.opportunity.stageId is not null);
            RuleFor(x => x.opportunity.expectedValue).GreaterThanOrEqualTo(0).When(x => x.opportunity.expectedValue is not null);
            RuleFor(x => x.opportunity.probability).InclusiveBetween(0, 1).When(x => x.opportunity.probability is not null);
        });
    }
}

public sealed class LeadConvertRequestValidator : AbstractValidator<LeadConvertRequest>
{
    public LeadConvertRequestValidator()
    {
        RuleFor(x => x.company).NotNull();
        RuleFor(x => x.contact).NotNull();
        RuleFor(x => x.ownerUserId).NotEmpty().When(x => x.ownerUserId is not null);

        When(x => x.company is not null, () =>
        {
            RuleFor(x => x.company.companyId).NotEmpty().When(x => x.company.companyId is not null);
            RuleFor(x => x.company.name).MaximumLength(120);
        });

        When(x => x.contact is not null, () =>
        {
            RuleFor(x => x.contact.contactId).NotEmpty().When(x => x.contact.contactId is not null);
            RuleFor(x => x.contact.name).MaximumLength(120);
            RuleFor(x => x.contact.email)
                .MaximumLength(254)
                .Must(Contact.IsValidEmail)
                .WithMessage("Email inválido.")
                .When(x => !string.IsNullOrWhiteSpace(x.contact.email));
        });

        When(x => x.createOpportunity, () =>
        {
            RuleFor(x => x.opportunity)
                .NotNull()
                .WithMessage("Informe os dados da oportunidade ou envie createOpportunity=false.");

            When(x => x.opportunity is not null, () =>
            {
                RuleFor(x => x.opportunity!.title).NotEmpty().MaximumLength(180);
                RuleFor(x => x.opportunity!.stageId).NotEmpty().When(x => x.opportunity!.stageId is not null);
                RuleFor(x => x.opportunity!.categoryId).NotEmpty().When(x => x.opportunity!.categoryId is not null);
                RuleFor(x => x.opportunity!.expectedValue)
                    .GreaterThanOrEqualTo(0)
                    .When(x => x.opportunity!.expectedValue is not null);
                RuleFor(x => x.opportunity!.probability)
                    .InclusiveBetween(0, 1)
                    .When(x => x.opportunity!.probability is not null);
                RuleFor(x => x.opportunity!.revenueRecurrence).IsInEnum();
            });
        });

        RuleFor(x => x.opportunity)
            .Null()
            .WithMessage("Nao envie dados de oportunidade com createOpportunity=false.")
            .When(x => !x.createOpportunity);
    }
}
