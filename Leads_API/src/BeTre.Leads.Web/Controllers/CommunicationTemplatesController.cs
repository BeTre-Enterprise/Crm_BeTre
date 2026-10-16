using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Modules.Communication.Dtos;
using BeTre.Leads.Application.Modules.Communication.Interfaces;
using BeTre.Leads.Application.Common.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/communication-templates")]
[Produces("application/json")]
public sealed class CommunicationTemplatesController : ControllerBase
{
    private readonly ICommunicationTemplateService _service;

    public CommunicationTemplatesController(ICommunicationTemplateService service)
    {
        _service = service;
    }

    [Authorize(Policy = Capabilities.CommunicationTemplatesRead)]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<CommunicationTemplateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List([FromQuery] bool? onlyActive, CancellationToken ct) =>
        Ok(await _service.ListAsync(onlyActive, ct));

    [Authorize(Policy = Capabilities.CommunicationTemplatesRead)]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CommunicationTemplateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        await _service.GetAsync(id, ct) is { } template ? Ok(template) : NotFound();

    [Authorize(Policy = Capabilities.CommunicationTemplatesRead)]
    [HttpGet("{id:guid}/revisions")]
    [ProducesResponseType(typeof(IReadOnlyCollection<CommunicationTemplateRevisionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Revisions(Guid id, CancellationToken ct) =>
        Ok(await _service.RevisionsAsync(id, ct));

    [Authorize(Policy = Capabilities.CommunicationTemplatesWrite)]
    [HttpPost]
    [ProducesResponseType(typeof(CommunicationTemplateDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CommunicationTemplateCreateRequest request,
        CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [Authorize(Policy = Capabilities.CommunicationTemplatesWrite)]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CommunicationTemplateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] CommunicationTemplateUpdateRequest request,
        CancellationToken ct) =>
        await _service.UpdateAsync(id, request, ct) is { } updated ? Ok(updated) : NotFound();

    [Authorize(Policy = Capabilities.CommunicationTemplatesWrite)]
    [HttpPost("{id:guid}/revisions")]
    [ProducesResponseType(typeof(CommunicationTemplateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddRevision(
        Guid id,
        [FromBody] CommunicationTemplateRevisionRequest request,
        CancellationToken ct) =>
        await _service.AddRevisionAsync(id, request, ct) is { } updated ? Ok(updated) : NotFound();

    [Authorize(Policy = Capabilities.CommunicationTemplatesRead)]
    [HttpPost("{id:guid}/preview")]
    [ProducesResponseType(typeof(CommunicationTemplatePreviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Preview(
        Guid id,
        [FromBody] CommunicationTemplatePreviewRequest request,
        CancellationToken ct) =>
        await _service.PreviewAsync(id, request, ct) is { } preview ? Ok(preview) : NotFound();

    [Authorize(Policy = Capabilities.CommunicationTemplatesWrite)]
    [HttpPost("{id:guid}/activate")]
    [ProducesResponseType(typeof(CommunicationTemplateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct) =>
        await _service.ActivateAsync(id, ct) is { } updated ? Ok(updated) : NotFound();

    [Authorize(Policy = Capabilities.CommunicationTemplatesWrite)]
    [HttpPost("{id:guid}/deactivate")]
    [ProducesResponseType(typeof(CommunicationTemplateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) =>
        await _service.DeactivateAsync(id, ct) is { } updated ? Ok(updated) : NotFound();
}
