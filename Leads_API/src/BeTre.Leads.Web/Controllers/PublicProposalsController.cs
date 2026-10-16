using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.Proposals.Sharing;
using BeTre.Leads.Domain.Proposals.Sharing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/public/proposals")]
[EnableRateLimiting("public-proposal")]
public sealed class PublicProposalsController : ControllerBase
{
    private readonly IProposalShareService _service;

    public PublicProposalsController(IProposalShareService service)
    {
        _service = service;
    }

    [HttpGet("{token}")]
    [ProducesResponseType(typeof(PublicProposalDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> View(string token, CancellationToken ct)
    {
        var result = await _service.ViewAsync(token, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("{token}/document.html")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK, "text/html")]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Document(string token, CancellationToken ct)
    {
        var html = await _service.ViewHtmlAsync(token, ct);
        return html is null ? NotFound() : Content(html, "text/html; charset=utf-8");
    }

    [HttpPost("{token}/accept")]
    [ProducesResponseType(typeof(PublicProposalDecisionResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Accept(
        string token,
        [FromBody] PublicProposalDecisionRequest request,
        CancellationToken ct)
    {
        var result = await _service.DecideAsync(token, ProposalShareDecision.Accepted, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("{token}/reject")]
    [ProducesResponseType(typeof(PublicProposalDecisionResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Reject(
        string token,
        [FromBody] PublicProposalDecisionRequest request,
        CancellationToken ct)
    {
        var result = await _service.DecideAsync(token, ProposalShareDecision.Rejected, request, ct);
        return result is null ? NotFound() : Ok(result);
    }
}
