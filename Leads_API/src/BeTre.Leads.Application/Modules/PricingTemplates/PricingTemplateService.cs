using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.PricingTemplates.Dtos;
using BeTre.Leads.Application.Modules.PricingTemplates.Interfaces;
using BeTre.Leads.Domain.Pricing;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.PricingTemplates;

public sealed class PricingTemplateService : IPricingTemplateService
{
    private readonly IPricingTemplateRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly IValidator<PricingTemplateUpsertRequest> _validator;

    public PricingTemplateService(IPricingTemplateRepository repo, IUnitOfWork uow, IAuditWriter audit, IValidator<PricingTemplateUpsertRequest> validator)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _validator = validator;
    }

    public Task<PagedResult<PricingTemplateDto>> SearchAsync(PricingTemplateListRequest request, CancellationToken ct) => _repo.SearchAsync(request, ct);

    public Task<PricingTemplateDto?> GetByIdAsync(Guid id, CancellationToken ct) => _repo.GetDtoByIdAsync(id, ct);

    public async Task<PricingTemplateDto> CreateAsync(PricingTemplateUpsertRequest request, CancellationToken ct)
    {
        await _validator.ValidateAndThrowAsync(request, ct);
        var template = PricingTemplate.Create(request.name, request.description, request.currency, request.defaultMarkupPercent, request.defaultDiscountAmount, request.defaultAdjustmentAmount);
        await _repo.AddAsync(template, ct);
        await _uow.CommitAsync(ct);
        var dto = await _repo.GetDtoByIdAsync(template.Id, ct) ?? Map(template);
        await WriteAuditAsync(AuditActions.PricingTemplateCreate, template.Id, null, dto, ct);
        return dto;
    }

    public async Task<PricingTemplateDto?> UpdateAsync(Guid id, PricingTemplateUpsertRequest request, CancellationToken ct)
    {
        await _validator.ValidateAndThrowAsync(request, ct);
        var template = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (template is null)
            return null;

        var oldValues = JsonSerializer.Serialize(Map(template));
        template.Update(request.name, request.description, request.currency, request.defaultMarkupPercent, request.defaultDiscountAmount, request.defaultAdjustmentAmount);
        await _uow.CommitAsync(ct);
        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(template);
        await WriteAuditAsync(AuditActions.PricingTemplateUpdate, id, oldValues, dto, ct);
        return dto;
    }

    public async Task<PricingTemplateDto?> DeactivateAsync(Guid id, CancellationToken ct)
    {
        var template = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (template is null)
            return null;

        var oldValues = JsonSerializer.Serialize(Map(template));
        template.Deactivate();
        await _uow.CommitAsync(ct);
        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(template);
        await WriteAuditAsync(AuditActions.PricingTemplateDeactivate, id, oldValues, dto, ct);
        return dto;
    }

    public async Task<PricingTemplateDto?> ActivateAsync(Guid id, CancellationToken ct)
    {
        var template = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (template is null)
            return null;

        var oldValues = JsonSerializer.Serialize(Map(template));
        template.Activate();
        await _uow.CommitAsync(ct);
        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(template);
        await WriteAuditAsync(AuditActions.PricingTemplateActivate, id, oldValues, dto, ct);
        return dto;
    }

    private async Task WriteAuditAsync(string action, Guid id, object? oldValues, object newValues, CancellationToken ct)
    {
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: action,
            EntityType: "PricingTemplate",
            EntityId: id.ToString(),
            OldValuesJson: oldValues is null ? null : oldValues is string s ? s : JsonSerializer.Serialize(oldValues),
            NewValuesJson: JsonSerializer.Serialize(newValues)), ct);
    }

    private static PricingTemplateDto Map(PricingTemplate template) => new(
        template.Id,
        template.Name,
        template.Description,
        template.Currency,
        template.DefaultMarkupPercent,
        template.DefaultDiscountAmount,
        template.DefaultAdjustmentAmount,
        template.IsActive,
        template.CreatedAt,
        template.UpdatedAt);
}
