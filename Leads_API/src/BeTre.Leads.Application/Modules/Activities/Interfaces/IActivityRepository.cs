using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Activities.Dtos;
using BeTre.Leads.Domain.Activities;

namespace BeTre.Leads.Application.Modules.Activities.Interfaces;

public sealed record ActivityDayWindow(
    DateTime NowUtc,
    DateTime TodayStartUtc,
    DateTime TomorrowStartUtc);

public interface IActivityRepository
{
    Task AddAsync(Activity activity, CancellationToken ct);
    Task<PagedResult<ActivityDto>> SearchAsync(
        ActivityListRequest request,
        ActivityDayWindow window,
        CancellationToken ct);
    Task<MyAgendaResponse> SearchMyAgendaAsync(
        Guid? ownerUserId,
        MyAgendaRequest request,
        DateTime nowUtc,
        DateTime todayStartUtc,
        DateTime tomorrowStartUtc,
        CancellationToken ct);
    Task<IReadOnlyList<Activity>> GetOpenOverdueForReminderAsync(DateTime nowUtc, int limit, CancellationToken ct);

    Task<IReadOnlyList<Activity>> GetOpenDueInWindowForReminderAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int limit,
        CancellationToken ct);
    Task<Activity?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<ActivityDto?> GetDtoByIdAsync(Guid id, CancellationToken ct);

    Task<bool> SeriesOccurrenceExistsAsync(Guid seriesId, int sequence, CancellationToken ct);

    Task<bool> UserExistsAsync(Guid userId, CancellationToken ct);
    Task<bool> CompanyExistsAsync(Guid companyId, CancellationToken ct);
    Task<bool> ContactExistsAsync(Guid contactId, CancellationToken ct);
    Task<bool> OpportunityExistsAsync(Guid opportunityId, CancellationToken ct);
    Task<bool> LeadExistsAsync(Guid leadId, CancellationToken ct);
}
