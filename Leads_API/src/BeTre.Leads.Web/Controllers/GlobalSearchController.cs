using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Modules.GlobalSearch.Dtos;
using BeTre.Leads.Application.Modules.GlobalSearch.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using BeTre.Leads.Web.Security;

namespace BeTre.Leads.Web.Controllers;

[ApiController]
[Route("api/v1/search")]
public sealed class GlobalSearchController : ControllerBase
{
    private readonly IGlobalSearchService _service;

    public GlobalSearchController(IGlobalSearchService service)
    {
        _service = service;
    }

    [Authorize(Policy = Capabilities.SearchRead)]
    [HttpGet]
    [ProducesResponseType(typeof(GlobalSearchResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Search(
        [FromQuery] string query,
        [FromQuery] int limit = 15,
        CancellationToken ct = default)
    {
        return Ok(await _service.SearchAsync(
            new GlobalSearchRequest(query ?? string.Empty, limit, ScopeOf(User)), ct));
    }

    private static GlobalSearchScope ScopeOf(ClaimsPrincipal user)
    {
        var roles = user.RoleNames();
        var granted = Capabilities.All
            .Where(capability => RoleCapabilityMatrix.Allows(roles, capability))
            .ToHashSet(StringComparer.Ordinal);

        return new GlobalSearchScope(granted);
    }
}
