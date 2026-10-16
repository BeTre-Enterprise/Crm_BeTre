using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Deduplication.Dtos;
using BeTre.Leads.Application.Modules.Deduplication.Interfaces;
using BeTre.Leads.Application.Modules.Companies.Dtos;
using BeTre.Leads.Application.Modules.Companies.Interfaces;
using BeTre.Leads.Application.Modules.Overview.Dtos;
using BeTre.Leads.Application.Modules.Overview.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/companies")]
public sealed class CompaniesController : ControllerBase
{
    private readonly ICompanyService _service;
    private readonly IDeduplicationService _deduplication;
    private readonly ICompanyOverviewService _overview;

    public CompaniesController(
        ICompanyService service,
        IDeduplicationService deduplication,
        ICompanyOverviewService overview)
    {
        _service = service;
        _deduplication = deduplication;
        _overview = overview;
    }

    [Authorize(Policy = Capabilities.CompaniesRead)]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<CompanyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Search([FromQuery] CompanyListRequest request, CancellationToken ct)
    {
        var result = await _service.SearchAsync(request, ct);
        return Ok(result);
    }

    [Authorize(Policy = Capabilities.CompaniesRead)]
    [HttpPost("duplicates/preflight")]
    [ProducesResponseType(typeof(DuplicateCandidatesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> PreflightDuplicates(
        [FromBody] CompanyPreflightRequest request,
        CancellationToken ct) =>
        Ok(await _deduplication.PreflightCompanyAsync(request, ct));

    [Authorize(Policy = Capabilities.CompaniesRead)]
    [HttpGet("duplicates")]
    [ProducesResponseType(typeof(DuplicateCandidatesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDuplicates([FromQuery] Guid companyId, CancellationToken ct)
    {
        var result = await _deduplication.GetCompanyDuplicatesAsync(companyId, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CompaniesRead)]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CompanyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CompaniesRead)]
    [HttpGet("{id:guid}/overview")]
    [ProducesResponseType(typeof(CompanyOverviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOverview(Guid id, CancellationToken ct)
    {
        var result = await _overview.GetAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CompaniesWrite)]
    [HttpPost]
    [ProducesResponseType(typeof(CompanyDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] CompanyUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);
        return Created($"/api/v1/companies/{result.Id}", result);
    }

    [Authorize(Policy = Capabilities.CompaniesWrite)]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CompanyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] CompanyUpsertRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CompaniesMerge)]
    [HttpPost("{winnerId:guid}/merge/preview")]
    [ProducesResponseType(typeof(MergePreviewResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PreviewMerge(
        Guid winnerId,
        [FromBody] MergeRequest request,
        CancellationToken ct)
    {
        var result = await _deduplication.PreviewCompanyMergeAsync(winnerId, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CompaniesMerge)]
    [HttpPost("{winnerId:guid}/merge")]
    [ProducesResponseType(typeof(MergeResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Merge(Guid winnerId, [FromBody] MergeRequest request, CancellationToken ct)
    {
        var result = await _deduplication.MergeCompanyAsync(winnerId, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CompaniesArchive)]
    [HttpPost("{id:guid}/archive")]
    [ProducesResponseType(typeof(CompanyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        var result = await _service.ArchiveAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize(Policy = Capabilities.CompaniesArchive)]
    [HttpPost("{id:guid}/unarchive")]
    [ProducesResponseType(typeof(CompanyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unarchive(Guid id, CancellationToken ct)
    {
        var result = await _service.UnarchiveAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }
}
