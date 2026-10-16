using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BeTre.Leads.Infrastructure.Modules.Leads;

internal sealed class LeadSensitiveDataPurgeHostedService : BackgroundService
{
    private static readonly TimeSpan Period = TimeSpan.FromDays(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<LeadSensitiveDataPurgeHostedService> _logger;

    public LeadSensitiveDataPurgeHostedService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<LeadSensitiveDataPurgeHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await RunOnceAsync(stoppingToken);
            await Task.Delay(Period, stoppingToken);
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        if (string.Equals(_configuration["LEAD_SENSITIVE_PURGE_ENABLED"], "false", StringComparison.OrdinalIgnoreCase))
            return;

        var retentionValue = _configuration["LGPD_RETENTION_LEAD_CLIENT_METADATA_DAYS"]
            ?? _configuration["LEAD_SENSITIVE_RETENTION_DAYS"];

        if (!int.TryParse(retentionValue, out var retentionDays) || retentionDays <= 0)
            return;

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var purger = scope.ServiceProvider.GetRequiredService<LeadSensitiveDataPurger>();
            await purger.PurgeAsync(retentionDays, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lead sensitive data purge failed.");
        }
    }
}
