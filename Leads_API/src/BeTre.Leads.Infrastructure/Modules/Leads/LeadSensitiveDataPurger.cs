using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BeTre.Leads.Infrastructure.Modules.Leads;

public sealed class LeadSensitiveDataPurger
{
    private readonly LeadsDbContext _db;
    private readonly IAuditWriter _audit;
    private readonly ILogger<LeadSensitiveDataPurger> _logger;

    public LeadSensitiveDataPurger(
        LeadsDbContext db,
        IAuditWriter audit,
        ILogger<LeadSensitiveDataPurger> logger)
    {
        _db = db;
        _audit = audit;
        _logger = logger;
    }

    public async Task<int> PurgeAsync(int retentionDays, CancellationToken ct)
    {
        if (retentionDays <= 0)
        {
            _logger.LogWarning("Lead sensitive data purge skipped because retentionDays is invalid: {RetentionDays}", retentionDays);
            return 0;
        }

        var cutoffUtc = DateTime.UtcNow.AddDays(-retentionDays);
        var leads = await _db.Leads
            .IgnoreQueryFilters()
            .Where(x =>
                x.CreatedAt < cutoffUtc &&
                (x.ClientIp != null || x.ClientUserAgent != null))
            .ToListAsync(ct);

        foreach (var lead in leads)
            lead.ClearSensitiveClientData();

        if (leads.Count == 0)
            return 0;

        await _db.SaveChangesAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.SensitiveDataPurged,
            EntityType: "Lead",
            MetadataJson: JsonSerializer.Serialize(new
            {
                retentionDays,
                cutoffUtc,
                affectedCount = leads.Count,
                leadIds = leads.Select(x => x.Id).ToArray()
            })), ct);

        return leads.Count;
    }
}
