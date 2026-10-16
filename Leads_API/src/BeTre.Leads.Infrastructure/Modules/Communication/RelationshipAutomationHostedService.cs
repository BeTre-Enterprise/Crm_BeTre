using BeTre.Leads.Application.Modules.Communication.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BeTre.Leads.Infrastructure.Modules.Communication;

internal sealed class RelationshipAutomationHostedService : BackgroundService
{
    private static readonly TimeSpan DefaultPeriod = TimeSpan.FromHours(1);

    private const string DefaultTimeZone = "America/Sao_Paulo";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<RelationshipAutomationHostedService> _logger;

    public RelationshipAutomationHostedService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<RelationshipAutomationHostedService> logger)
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
            await Task.Delay(GetPeriod(), stoppingToken);
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        if (!string.Equals(
                _configuration["COMMUNICATION_AUTOMATION_ENABLED"],
                "true",
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            var local = LocalNow();

            using var scope = _scopeFactory.CreateScope();
            var automations = scope.ServiceProvider.GetRequiredService<IRelationshipAutomationService>();

            await automations.RunAsync(
                DateOnly.FromDateTime(local),
                TimeOnly.FromDateTime(local),
                ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Relationship automation job failed.");
        }
    }

    private DateTime LocalNow()
    {
        var id = _configuration["COMMUNICATION_AUTOMATION_TIMEZONE"];
        if (string.IsNullOrWhiteSpace(id)) id = DefaultTimeZone;

        try
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById(id);
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {

            _logger.LogError(
                "Fuso {TimeZone} desconhecido: a automação de relacionamento usará UTC.",
                id);

            return DateTime.UtcNow;
        }
    }

    private TimeSpan GetPeriod()
    {
        if (int.TryParse(_configuration["COMMUNICATION_AUTOMATION_INTERVAL_MINUTES"], out var minutes)
            && minutes > 0)
        {
            return TimeSpan.FromMinutes(minutes);
        }

        return DefaultPeriod;
    }
}
