using System.Net.Mime;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.DTOs;
using BeTre.Leads.Application.UseCases.CreateLead;
using BeTre.Leads.Web.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class LeadsController : ControllerBase
{
    private readonly ICreateLeadHandler _handler;

    public LeadsController(ICreateLeadHandler handler)
    {
        _handler = handler;
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("leads-post")]
    [ProducesResponseType(typeof(LeadCreateResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        if (!Request.HasJsonContentType())
        {
            return StatusCode(StatusCodes.Status415UnsupportedMediaType,
                new ApiError(
                    status: 415,
                    message: "Unsupported media type. Only application/json is accepted.",
                    code: "unsupported_media_type",
                    requestId: HttpContext.GetRequestId(),
                    traceId: HttpContext.TraceIdentifier));
        }

        var body = await Request.ReadFromJsonAsync<LeadCreateRequest>(cancellationToken: ct);
        if (body is null)
        {
            return BadRequest(new ApiError(
                status: StatusCodes.Status400BadRequest,
                message: "Bad request",
                code: "bad_request",
                requestId: HttpContext.GetRequestId(),
                traceId: HttpContext.TraceIdentifier));
        }

        var serverIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();

        body = body with
        {
            client = new ClientDto(serverIp, userAgent)
        };

        var response = await _handler.Handle(body, ct);
        return Created($"/api/v1/leads/{response.Id}", response);
    }
}
