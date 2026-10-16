using BeTre.Leads.Application.Common.Observability;
using BeTre.Leads.Web.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;

namespace BeTre.Leads.Tests.Observability;

public sealed class RequestMetricsTests
{
    private sealed record Recorded(string Name, IReadOnlyDictionary<string, string>? Tags);

    private sealed class RecordingMetrics : IApplicationMetrics
    {
        public List<Recorded> Counts { get; } = [];
        public List<Recorded> Durations { get; } = [];

        public void Count(string name, IReadOnlyDictionary<string, string>? tags = null) =>
            Counts.Add(new Recorded(name, tags));

        public void Duration(string name, TimeSpan elapsed, IReadOnlyDictionary<string, string>? tags = null) =>
            Durations.Add(new Recorded(name, tags));
    }

    private static HttpContext ContextFor(string method, string? routePattern, int statusCode)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Response.StatusCode = statusCode;

        if (routePattern is not null)
        {
            context.SetEndpoint(new RouteEndpoint(
                _ => Task.CompletedTask,
                RoutePatternFactory.Parse(routePattern),
                order: 0,
                new EndpointMetadataCollection(),
                displayName: routePattern));
        }

        return context;
    }

    [Fact]
    public async Task Uses_the_route_template_and_not_the_concrete_path()
    {

        var metrics = new RecordingMetrics();
        var middleware = new RequestMetricsMiddleware(_ => Task.CompletedTask, metrics);

        await middleware.InvokeAsync(ContextFor("GET", "api/v1/opportunities/{id:guid}", 200));

        var tags = Assert.Single(metrics.Counts).Tags!;
        Assert.Equal("/api/v1/opportunities/{id:guid}", tags["endpoint"]);
        Assert.Equal("GET", tags["method"]);
        Assert.Equal("200", tags["status"]);
    }

    [Fact]
    public async Task Groups_unmatched_requests_into_a_single_series()
    {

        var metrics = new RecordingMetrics();
        var middleware = new RequestMetricsMiddleware(_ => Task.CompletedTask, metrics);

        await middleware.InvokeAsync(ContextFor("GET", routePattern: null, 404));
        await middleware.InvokeAsync(ContextFor("GET", routePattern: null, 404));

        Assert.All(metrics.Counts, recorded => Assert.Equal("unmatched", recorded.Tags!["endpoint"]));
    }

    [Fact]
    public async Task Records_duration_alongside_the_count()
    {
        var metrics = new RecordingMetrics();
        var middleware = new RequestMetricsMiddleware(_ => Task.CompletedTask, metrics);

        await middleware.InvokeAsync(ContextFor("POST", "api/v1/companies", 201));

        Assert.Equal("http.server.requests", Assert.Single(metrics.Counts).Name);
        Assert.Equal("http.server.duration", Assert.Single(metrics.Durations).Name);
    }

    [Fact]
    public async Task Counts_the_request_that_failed()
    {

        var metrics = new RecordingMetrics();
        var middleware = new RequestMetricsMiddleware(
            _ => throw new InvalidOperationException("falha"),
            metrics);

        var context = ContextFor("GET", "api/v1/companies", 500);

        await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(context));

        Assert.Single(metrics.Counts);
        Assert.Equal("500", metrics.Counts[0].Tags!["status"]);
    }
}
