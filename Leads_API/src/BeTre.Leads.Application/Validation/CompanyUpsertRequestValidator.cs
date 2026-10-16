using BeTre.Leads.Application.Modules.Companies.Dtos;
using BeTre.Leads.Domain.Companies;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class CompanyUpsertRequestValidator : AbstractValidator<CompanyUpsertRequest>
{
    public CompanyUpsertRequestValidator()
    {
        RuleFor(x => x.name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.tradeName).MaximumLength(160);
        RuleFor(x => x.cnpj)
            .MaximumLength(18)
            .Must(Company.IsValidCnpj)
            .WithMessage("CNPJ inválido.");
        RuleFor(x => x.website).MaximumLength(300);
        RuleFor(x => x.industry).MaximumLength(120);
        RuleFor(x => x.sizeRange).MaximumLength(60);
        RuleFor(x => x.notes).MaximumLength(2000);
    }
}
