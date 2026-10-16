namespace BeTre.Leads.Application.Modules.Notifications.Interfaces;

public interface IActivityReminderService
{
    Task<int> GenerateOverdueActivityRemindersAsync(DateTime nowUtc, CancellationToken ct);
}
