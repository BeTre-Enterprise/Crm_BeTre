using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.PricingTemplates.Dtos;
using BeTre.Leads.Application.Modules.PricingTemplates.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/pricing-templates")]
public sealed class PricingTemplatesController : ControllerBase
{
    private readonly IPricingTemplateService _service;

    public PricingTemplatesController(IPricingTemplateService service) => _service = service;

    [Authorize(Policy = Capabilities.CatalogRead)]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<PricingTemplateDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PricingTemplateListRequest request, CancellationToken ct) => Ok(await _service.SearchAsync(request, ct));

    [Authorize(Policy = Capabilities.CatalogRead)]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PricingTemplateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CatalogWrite)]
    [HttpPost]
    [ProducesResponseType(typeof(PricingTemplateDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] PricingTemplateUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);
        return Created($"/api/v1/pricing-templates/{result.Id}", result);
    }

    [Authorize(Policy = Capabilities.CatalogWrite)]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(PricingTemplateDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, [FromBody] PricingTemplateUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CatalogWrite)]
    [HttpPost("{id:guid}/deactivate")]
    [ProducesResponseType(typeof(PricingTemplateDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        var result = await _service.DeactivateAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CatalogWrite)]
    [HttpPost("{id:guid}/activate")]
    [ProducesResponseType(typeof(PricingTemplateDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        var result = await _service.ActivateAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }
}
