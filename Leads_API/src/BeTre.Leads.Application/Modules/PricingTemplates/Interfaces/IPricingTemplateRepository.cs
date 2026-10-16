using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.PricingTemplates.Dtos;
using BeTre.Leads.Domain.Pricing;

namespace BeTre.Leads.Application.Modules.PricingTemplates.Interfaces;

public interface IPricingTemplateRepository
{
    Task AddAsync(PricingTemplate template, CancellationToken ct);
    Task<PagedResult<PricingTemplateDto>> SearchAsync(PricingTemplateListRequest request, CancellationToken ct);
    Task<PricingTemplate?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<PricingTemplateDto?> GetDtoByIdAsync(Guid id, CancellationToken ct);
}
