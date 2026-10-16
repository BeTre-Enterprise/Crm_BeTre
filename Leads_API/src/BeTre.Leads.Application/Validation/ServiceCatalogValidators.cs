using BeTre.Leads.Application.Modules.ServiceCatalog.Dtos;
using FluentValidation;

namespace BeTre.Leads.Application.Validation;

public sealed class ServiceCatalogUpsertRequestValidator : AbstractValidator<ServiceCatalogUpsertRequest>
{
    public ServiceCatalogUpsertRequestValidator()
    {
        RuleFor(x => x.code).NotEmpty().MaximumLength(40);
        RuleFor(x => x.name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.category).IsInEnum();
        RuleFor(x => x.description).MaximumLength(2000);
        RuleFor(x => x.defaultUnit).IsInEnum();
        RuleFor(x => x.tags).MaximumLength(500);
    }
}
