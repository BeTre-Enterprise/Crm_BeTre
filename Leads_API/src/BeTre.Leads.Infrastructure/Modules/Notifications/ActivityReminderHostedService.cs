using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BeTre.Leads.Infrastructure.Modules.Notifications;

internal sealed class ActivityReminderHostedService : BackgroundService
{
    private static readonly TimeSpan DefaultPeriod = TimeSpan.FromMinutes(15);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ActivityReminderHostedService> _logger;

    public ActivityReminderHostedService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<ActivityReminderHostedService> logger)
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
        if (string.Equals(_configuration["ACTIVITY_REMINDERS_ENABLED"], "false", StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var reminders = scope.ServiceProvider.GetRequiredService<IActivityReminderService>();
            await reminders.GenerateOverdueActivityRemindersAsync(DateTime.UtcNow, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Activity reminder job failed.");
        }
    }

    private TimeSpan GetPeriod()
    {
        if (int.TryParse(_configuration["ACTIVITY_REMINDERS_INTERVAL_MINUTES"], out var minutes) && minutes > 0)
            return TimeSpan.FromMinutes(minutes);

        return DefaultPeriod;
    }
}
