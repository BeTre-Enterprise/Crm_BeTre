using System.Security.Claims;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.CommercialRecords.Dtos;
using BeTre.Leads.Application.Modules.CommercialRecords.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/notes")]
public sealed class NotesController : ControllerBase
{
    private readonly ICommercialRecordService _service;

    public NotesController(ICommercialRecordService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = Capabilities.NotesRead)]
    [ProducesResponseType(typeof(PagedResult<NoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Search([FromQuery] NoteListRequest request, CancellationToken ct)
    {
        var result = await _service.SearchNotesAsync(request, ct);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = Capabilities.NotesWrite)]
    [ProducesResponseType(typeof(NoteDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(NoteCreateRequest request, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        var result = await _service.CreateNoteAsync(userId, request, ct);
        return Created($"/api/v1/notes?entityType={result.entityType}&entityId={result.entityId}", result);
    }
}
