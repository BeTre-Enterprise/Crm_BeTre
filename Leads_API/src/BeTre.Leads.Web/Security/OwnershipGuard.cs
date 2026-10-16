using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Web.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BeTre.Leads.Web.Security;

public static class OwnershipGuard
{

    public static IActionResult? Check(
        ControllerBase controller,
        string capability,
        ResourceOwnership? ownership,
        string resourceLabel)
    {
        if (ownership is null)
            return controller.NotFound();

        var scope = controller.User.ScopeFor(capability);

        if (ResourceAccess.Allows(scope, ownership.Value, controller.User.UserId()))
            return null;

        return controller.StatusCode(
            StatusCodes.Status403Forbidden,
            new ApiError(
                status: StatusCodes.Status403Forbidden,
                message: $"Sua permissao alcanca apenas {resourceLabel} sob sua responsabilidade.",
                code: "forbidden_outside_ownership",
                requestId: controller.HttpContext.GetRequestId(),
                traceId: controller.HttpContext.TraceIdentifier));
    }
}
