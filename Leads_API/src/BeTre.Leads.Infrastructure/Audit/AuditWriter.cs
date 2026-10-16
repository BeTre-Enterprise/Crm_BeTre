using System.Diagnostics;
using System.Security.Claims;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Domain.Audit;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;

namespace BeTre.Leads.Infrastructure.Audit;

internal sealed class AuditWriter : IAuditWriter
{
    private const string RequestIdItemKey = "X-Request-Id";
    private const string RequestIdHeaderName = "X-Request-Id";

    private readonly LeadsDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditWriter(LeadsDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task WriteAsync(AuditWriteRequest request, CancellationToken ct)
    {
        var http = _httpContextAccessor.HttpContext;

        var actorUserId = request.ActorUserId ?? TryGetUserId(http?.User);
        var actorEmail = request.ActorEmail ?? http?.User.FindFirstValue(ClaimTypes.Email);
        var requestId = GetRequestId(http);

        var traceId = http?.TraceIdentifier ?? Activity.Current?.Id ?? Guid.NewGuid().ToString();

        var (oldValues, newValues) = AuditPayload.Diff(request.OldValuesJson, request.NewValuesJson);

        var recordsOrigin = AuditActionPolicy.RecordsRequestOrigin(request.Action);
        var ip = recordsOrigin ? http?.Connection.RemoteIpAddress?.ToString() : null;
        var userAgent = recordsOrigin ? http?.Request.Headers.UserAgent.ToString() : null;

        var log = AuditLog.Create(
            action: request.Action,
            entityType: request.EntityType,
            requestId: requestId,
            traceId: traceId,
            actorUserId: actorUserId,
            actorEmail: actorEmail,
            entityId: request.EntityId,
            ip: ip,
            userAgent: userAgent,
            oldValuesJson: oldValues,
            newValuesJson: newValues,
            metadataJson: AuditPayload.Serialize(request.MetadataJson));

        _db.AuditLogs.Add(log);
        await _db.SaveChangesAsync(ct);
    }

    private static Guid? TryGetUserId(ClaimsPrincipal? user)
    {
        var value = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) ? id : null;
    }

    private static string GetRequestId(HttpContext? http)
    {
        if (http?.Items.TryGetValue(RequestIdItemKey, out var value) == true &&
            value is string itemValue &&
            !string.IsNullOrWhiteSpace(itemValue))
        {
            return itemValue;
        }

        if (http?.Request.Headers.TryGetValue(RequestIdHeaderName, out var headerValue) == true &&
            !string.IsNullOrWhiteSpace(headerValue))
        {
            return headerValue.ToString();
        }

        return Guid.NewGuid().ToString();
    }
}
