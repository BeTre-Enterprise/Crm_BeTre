using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.PricingTemplates.Dtos;

namespace BeTre.Leads.Application.Modules.PricingTemplates.Interfaces;

public interface IPricingTemplateService
{
    Task<PagedResult<PricingTemplateDto>> SearchAsync(PricingTemplateListRequest request, CancellationToken ct);
    Task<PricingTemplateDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<PricingTemplateDto> CreateAsync(PricingTemplateUpsertRequest request, CancellationToken ct);
    Task<PricingTemplateDto?> UpdateAsync(Guid id, PricingTemplateUpsertRequest request, CancellationToken ct);
    Task<PricingTemplateDto?> DeactivateAsync(Guid id, CancellationToken ct);
    Task<PricingTemplateDto?> ActivateAsync(Guid id, CancellationToken ct);
}
