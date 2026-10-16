using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.ImportantDates.Dtos;
using BeTre.Leads.Application.Modules.ImportantDates.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
public sealed class ImportantDatesController : ControllerBase
{
    private readonly IImportantDateService _service;

    public ImportantDatesController(IImportantDateService service)
    {
        _service = service;
    }

    [Authorize(Policy = Capabilities.ContactsRead)]
    [HttpGet("api/v1/contacts/{contactId:guid}/important-dates")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ImportantDateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListForContact(Guid contactId, CancellationToken ct) =>
        Ok(await _service.ListForContactAsync(contactId, ct));

    [Authorize(Policy = Capabilities.ContactsWrite)]
    [HttpPost("api/v1/contacts/{contactId:guid}/important-dates")]
    [ProducesResponseType(typeof(ImportantDateDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddToContact(
        Guid contactId,
        [FromBody] ImportantDateUpsertRequest request,
        CancellationToken ct)
    {
        var created = await _service.AddToContactAsync(contactId, request, ct);
        return created is null
            ? NotFound()
            : CreatedAtAction(nameof(ListForContact), new { contactId }, created);
    }

    [Authorize(Policy = Capabilities.CompaniesRead)]
    [HttpGet("api/v1/companies/{companyId:guid}/important-dates")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ImportantDateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListForCompany(Guid companyId, CancellationToken ct) =>
        Ok(await _service.ListForCompanyAsync(companyId, ct));

    [Authorize(Policy = Capabilities.CompaniesWrite)]
    [HttpPost("api/v1/companies/{companyId:guid}/important-dates")]
    [ProducesResponseType(typeof(ImportantDateDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddToCompany(
        Guid companyId,
        [FromBody] ImportantDateUpsertRequest request,
        CancellationToken ct)
    {
        var created = await _service.AddToCompanyAsync(companyId, request, ct);
        return created is null
            ? NotFound()
            : CreatedAtAction(nameof(ListForCompany), new { companyId }, created);
    }

    [Authorize(Policy = Capabilities.ContactsWrite)]
    [HttpPut("api/v1/important-dates/{id:guid}")]
    [ProducesResponseType(typeof(ImportantDateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] ImportantDateUpsertRequest request,
        CancellationToken ct)
    {
        var updated = await _service.UpdateAsync(id, request, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [Authorize(Policy = Capabilities.ContactsWrite)]
    [HttpDelete("api/v1/important-dates/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) =>
        await _service.DeactivateAsync(id, ct) ? NoContent() : NotFound();

    [Authorize(Policy = Capabilities.ContactsWrite)]
    [HttpPost("api/v1/important-dates/{id:guid}/reactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct) =>
        await _service.ReactivateAsync(id, ct) ? NoContent() : NotFound();
}
