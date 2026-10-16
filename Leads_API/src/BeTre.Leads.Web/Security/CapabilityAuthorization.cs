using System.Security.Claims;
using BeTre.Leads.Application.Auth;
using Microsoft.AspNetCore.Authorization;

namespace BeTre.Leads.Web.Security;

public sealed class CapabilityRequirement : IAuthorizationRequirement
{
    public CapabilityRequirement(string capability)
    {
        if (string.IsNullOrWhiteSpace(capability))
            throw new ArgumentException("Capability e obrigatoria.", nameof(capability));

        Capability = capability;
    }

    public string Capability { get; }
}

public sealed class CapabilityAuthorizationHandler : AuthorizationHandler<CapabilityRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CapabilityRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated == true
            && RoleCapabilityMatrix.Allows(context.User.RoleNames(), requirement.Capability))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public static class CapabilityClaimsPrincipalExtensions
{

    public static IReadOnlyList<string> RoleNames(this ClaimsPrincipal user) =>
        user.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToList();

    public static OwnershipScope ScopeFor(this ClaimsPrincipal user, string capability) =>
        RoleCapabilityMatrix.Resolve(user.RoleNames(), capability);

    public static Guid UserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;
}
