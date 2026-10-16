using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Communication.Dtos;
using BeTre.Leads.Application.Modules.Communication.Interfaces;
using BeTre.Leads.Domain.Communication.Automation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Produces("application/json")]
public sealed class CommunicationAutomationsController : ControllerBase
{
    private readonly IRelationshipAutomationService _service;

    public CommunicationAutomationsController(IRelationshipAutomationService service)
    {
        _service = service;
    }

    [Authorize(Policy = Capabilities.CommunicationAutomationsRead)]
    [HttpGet("api/v1/communication-automations")]
    [ProducesResponseType(typeof(IReadOnlyCollection<AutomationRuleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List([FromQuery] bool? onlyActive, CancellationToken ct) =>
        Ok(await _service.ListRulesAsync(onlyActive, ct));

    [Authorize(Policy = Capabilities.CommunicationAutomationsRead)]
    [HttpGet("api/v1/communication-automations/{id:guid}")]
    [ProducesResponseType(typeof(AutomationRuleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        await _service.GetRuleAsync(id, ct) is { } rule ? Ok(rule) : NotFound();

    [Authorize(Policy = Capabilities.CommunicationAutomationsWrite)]
    [HttpPost("api/v1/communication-automations")]
    [ProducesResponseType(typeof(AutomationRuleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] AutomationRuleUpsertRequest request,
        CancellationToken ct)
    {
        var created = await _service.CreateRuleAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [Authorize(Policy = Capabilities.CommunicationAutomationsWrite)]
    [HttpPut("api/v1/communication-automations/{id:guid}")]
    [ProducesResponseType(typeof(AutomationRuleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] AutomationRuleUpsertRequest request,
        CancellationToken ct) =>
        await _service.UpdateRuleAsync(id, request, ct) is { } updated ? Ok(updated) : NotFound();

    [Authorize(Policy = Capabilities.CommunicationAutomationsWrite)]
    [HttpPost("api/v1/communication-automations/{id:guid}/activate")]
    [ProducesResponseType(typeof(AutomationRuleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct) =>
        await _service.ActivateRuleAsync(id, ct) is { } rule ? Ok(rule) : NotFound();

    [Authorize(Policy = Capabilities.CommunicationAutomationsWrite)]
    [HttpPost("api/v1/communication-automations/{id:guid}/deactivate")]
    [ProducesResponseType(typeof(AutomationRuleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) =>
        await _service.DeactivateRuleAsync(id, ct) is { } rule ? Ok(rule) : NotFound();

    [Authorize(Policy = Capabilities.CommunicationAutomationsRead)]
    [HttpGet("api/v1/communication-deliveries")]
    [ProducesResponseType(typeof(IReadOnlyCollection<CommunicationDeliveryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Deliveries(
        [FromQuery] Guid? ruleId,
        [FromQuery] DeliveryStatus? status,
        [FromQuery] int take,
        CancellationToken ct) =>
        Ok(await _service.ListDeliveriesAsync(ruleId, status, take <= 0 ? 50 : take, ct));

    [Authorize(Policy = Capabilities.CommunicationAutomationsWrite)]
    [HttpPost("api/v1/communication-deliveries/{id:guid}/retry")]
    [ProducesResponseType(typeof(CommunicationDeliveryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Retry(Guid id, CancellationToken ct) =>
        await _service.RetryAsync(id, ct) is { } delivery ? Ok(delivery) : NotFound();
}
