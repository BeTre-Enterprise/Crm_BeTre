using BeTre.Leads.Web.Middleware;

namespace BeTre.Leads.Web.Common;

public static class RequestContextExtensions
{
    public static string? GetRequestId(this HttpContext context)
    {
        if (context.Items.TryGetValue(RequestContextMiddleware.HttpContextItemKey, out var value) && value is string rid)
        {
            return rid;
        }

        if (context.Request.Headers.TryGetValue(RequestContextMiddleware.HeaderName, out var headerRid) &&
            !string.IsNullOrWhiteSpace(headerRid))
        {
            return headerRid.ToString();
        }

        return null;
    }
}
