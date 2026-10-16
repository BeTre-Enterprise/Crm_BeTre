using System.Diagnostics;
using BeTre.Leads.Application.Common.Observability;

namespace BeTre.Leads.Web.Middleware;

public sealed class RequestMetricsMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IApplicationMetrics _metrics;

    public RequestMetricsMiddleware(RequestDelegate next, IApplicationMetrics metrics)
    {
        _next = next;
        _metrics = metrics;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();

            var tags = new Dictionary<string, string>(3, StringComparer.Ordinal)
            {
                ["method"] = context.Request.Method,
                ["endpoint"] = RouteName(context),
                ["status"] = context.Response.StatusCode.ToString(),
            };

            _metrics.Count("http.server.requests", tags);
            _metrics.Duration("http.server.duration", stopwatch.Elapsed, tags);
        }
    }

    private static string RouteName(HttpContext context)
    {
        var pattern = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;

        return string.IsNullOrWhiteSpace(pattern) ? "unmatched" : $"/{pattern.TrimStart('/')}";
    }
}
