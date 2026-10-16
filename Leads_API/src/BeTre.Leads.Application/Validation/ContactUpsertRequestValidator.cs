using BeTre.Leads.Application.Modules.Contacts.Dtos;
using BeTre.Leads.Domain.Contacts;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class ContactUpsertRequestValidator : AbstractValidator<ContactUpsertRequest>
{
    public ContactUpsertRequestValidator()
    {
        RuleFor(x => x.companyId).NotEmpty();
        RuleFor(x => x.name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.email)
            .MaximumLength(254)
            .Must(Contact.IsValidEmail)
            .WithMessage("Email inválido.");
        RuleForEach(x => x.additionalEmails)
            .MaximumLength(254)
            .Must(Contact.IsValidEmail)
            .WithMessage("E-mail secundário inválido.");
        RuleFor(x => x.phone).MaximumLength(40);
        RuleFor(x => x.whatsApp).MaximumLength(40);
        RuleFor(x => x.title).MaximumLength(120);
        RuleFor(x => x.notes).MaximumLength(2000);
    }
}
