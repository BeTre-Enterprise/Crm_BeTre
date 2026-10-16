using BeTre.Leads.Application.Common.Contracts;

namespace BeTre.Leads.Application.Modules.PricingTemplates.Dtos;

public sealed record PricingTemplateListRequest(int page = 1, int pageSize = 20, bool? isActive = null, string? query = null);

public sealed record PricingTemplateUpsertRequest(
    string name,
    string? description,
    string? currency = null,
    decimal? defaultMarkupPercent = null,
    decimal? defaultDiscountAmount = null,
    decimal? defaultAdjustmentAmount = null);

public sealed record PricingTemplateDto(
    Guid Id,
    string Name,
    string? Description,
    string Currency,
    decimal DefaultMarkupPercent,
    decimal DefaultDiscountAmount,
    decimal DefaultAdjustmentAmount,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
