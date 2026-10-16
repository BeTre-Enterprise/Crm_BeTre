using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Activities.Dtos;
using BeTre.Leads.Application.Modules.Activities.Interfaces;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Activities.Repositories;

public sealed class ActivityRepository : IActivityRepository
{
    private readonly LeadsDbContext _ctx;

    public ActivityRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task AddAsync(Activity activity, CancellationToken ct)
    {
        if (activity is null) throw new ArgumentNullException(nameof(activity));
        return _ctx.Activities.AddAsync(activity, ct).AsTask();
    }

    public async Task<PagedResult<ActivityDto>> SearchAsync(
        ActivityListRequest request,
        ActivityDayWindow window,
        CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);

        var activities = _ctx.Activities.AsNoTracking().AsQueryable();

        if (request.type is not null)
            activities = activities.Where(x => x.Type == request.type);

        if (request.status is not null)
            activities = activities.Where(x => x.Status == request.status);

        if (request.priority is not null)
            activities = activities.Where(x => x.Priority == request.priority);

        if (request.outcome is not null)
            activities = activities.Where(x => x.Outcome == request.outcome);

        if (request.ownerId is not null)
            activities = activities.Where(x => x.OwnerUserId == request.ownerId);

        if (request.companyId is not null)
            activities = activities.Where(x => x.CompanyId == request.companyId);

        if (request.contactId is not null)
            activities = activities.Where(x => x.ContactId == request.contactId);

        if (request.opportunityId is not null)
            activities = activities.Where(x => x.OpportunityId == request.opportunityId);

        if (request.leadId is not null)
            activities = activities.Where(x => x.LeadId == request.leadId);

        if (request.from is not null)
            activities = activities.Where(x => (x.DueAt ?? x.OccurredAt ?? x.CreatedAt) >= request.from);

        if (request.to is not null)
            activities = activities.Where(x => (x.DueAt ?? x.OccurredAt ?? x.CreatedAt) <= request.to);

        var scope = request.scope != ActivityDateScope.Any ? request.scope
            : request.overdue ? ActivityDateScope.Overdue
            : ActivityDateScope.Any;

        activities = scope switch
        {
            ActivityDateScope.Overdue => activities.Where(x =>
                (x.Status == ActivityStatus.Open || x.Status == ActivityStatus.InProgress) &&
                x.DueAt != null &&
                x.DueAt < window.NowUtc),

            ActivityDateScope.Today => activities.Where(x =>
                (x.DueAt != null && x.DueAt >= window.TodayStartUtc && x.DueAt < window.TomorrowStartUtc) ||
                (x.StartAt != null && x.StartAt >= window.TodayStartUtc && x.StartAt < window.TomorrowStartUtc)),

            ActivityDateScope.Upcoming => activities.Where(x =>
                (x.Status == ActivityStatus.Open || x.Status == ActivityStatus.InProgress) &&
                ((x.DueAt != null && x.DueAt >= window.TomorrowStartUtc) ||
                 (x.StartAt != null && x.StartAt >= window.TomorrowStartUtc))),

            _ => activities
        };

        var query = QueryDtos(activities, request.sortBy, request.sortDir);

        var total = await activities.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<ActivityDto>(
            items.Select(WithNextOccurrence).ToList(),
            total,
            page,
            pageSize);
    }

    public async Task<MyAgendaResponse> SearchMyAgendaAsync(
        Guid? ownerUserId,
        MyAgendaRequest request,
        DateTime nowUtc,
        DateTime todayStartUtc,
        DateTime tomorrowStartUtc,
        CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);

        var activities = _ctx.Activities.AsNoTracking().AsQueryable();

        if (ownerUserId is not null)
            activities = activities.Where(x => x.OwnerUserId == ownerUserId);

        activities = request.filter switch
        {
            MyAgendaFilter.Overdue => activities.Where(x => (x.Status == ActivityStatus.Open || x.Status == ActivityStatus.InProgress) && x.DueAt != null && x.DueAt < nowUtc),
            MyAgendaFilter.Today => activities.Where(x => x.DueAt != null && x.DueAt >= todayStartUtc && x.DueAt < tomorrowStartUtc),
            MyAgendaFilter.Upcoming => activities.Where(x => (x.Status == ActivityStatus.Open || x.Status == ActivityStatus.InProgress) && x.DueAt != null && x.DueAt > nowUtc),
            MyAgendaFilter.Done => activities.Where(x => x.Status == ActivityStatus.Done),
            _ => activities
        };

        if (request.from is not null)
            activities = activities.Where(x => (x.DueAt ?? x.OccurredAt ?? x.CreatedAt) >= request.from);

        if (request.to is not null)
            activities = activities.Where(x => (x.DueAt ?? x.OccurredAt ?? x.CreatedAt) <= request.to);

        var total = await activities.CountAsync(ct);
        var items = await QueryAgendaDtos(
                activities,
                nowUtc,
                todayStartUtc,
                tomorrowStartUtc,
                request.filter)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new MyAgendaResponse(items, total, page, pageSize, request.filter, nowUtc);
    }

    public async Task<IReadOnlyList<Activity>> GetOpenOverdueForReminderAsync(DateTime nowUtc, int limit, CancellationToken ct)
    {
        var take = limit <= 0 ? 100 : limit;
        return await _ctx.Activities
            .Where(x =>
                (x.Status == ActivityStatus.Open || x.Status == ActivityStatus.InProgress) &&
                x.OwnerUserId != null &&
                x.DueAt != null &&
                x.DueAt < nowUtc)
            .OrderBy(x => x.DueAt)
            .Take(take)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Activity>> GetOpenDueInWindowForReminderAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int limit,
        CancellationToken ct)
    {
        var take = limit <= 0 ? 100 : limit;
        return await _ctx.Activities
            .Where(x =>
                (x.Status == ActivityStatus.Open || x.Status == ActivityStatus.InProgress) &&
                x.OwnerUserId != null &&
                x.DueAt != null &&
                x.DueAt >= fromUtc &&
                x.DueAt < toUtc)
            .OrderBy(x => x.DueAt)
            .Take(take)
            .ToListAsync(ct);
    }

    public Task<Activity?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.Activities.AsQueryable() : _ctx.Activities.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<ActivityDto?> GetDtoByIdAsync(Guid id, CancellationToken ct)
    {
        var dto = await QueryDtos(_ctx.Activities.AsNoTracking().Where(x => x.Id == id))
            .SingleOrDefaultAsync(ct);

        return dto is null ? null : WithNextOccurrence(dto);
    }

    public Task<bool> SeriesOccurrenceExistsAsync(Guid seriesId, int sequence, CancellationToken ct)
    {

        return _ctx.Activities
            .IgnoreQueryFilters()
            .AnyAsync(x => x.SeriesId == seriesId && x.SeriesSequence == sequence, ct);
    }

    public Task<bool> UserExistsAsync(Guid userId, CancellationToken ct)
    {
        return _ctx.Users.AnyAsync(x => x.Id == userId && x.IsActive, ct);
    }

    public Task<bool> CompanyExistsAsync(Guid companyId, CancellationToken ct)
    {
        return _ctx.Companies.AnyAsync(x => x.Id == companyId, ct);
    }

    public Task<bool> ContactExistsAsync(Guid contactId, CancellationToken ct)
    {
        return _ctx.Contacts.AnyAsync(x => x.Id == contactId, ct);
    }

    public Task<bool> OpportunityExistsAsync(Guid opportunityId, CancellationToken ct)
    {
        return _ctx.Opportunities.AnyAsync(x => x.Id == opportunityId, ct);
    }

    public Task<bool> LeadExistsAsync(Guid leadId, CancellationToken ct)
    {
        return _ctx.Leads.AnyAsync(x => x.Id == leadId, ct);
    }

    private IQueryable<ActivityDto> QueryDtos(
        IQueryable<Activity> activities,
        string? sortBy = null,
        string? sortDir = null)
    {
        var query =
            from activity in activities
            join company in _ctx.Companies.AsNoTracking() on activity.CompanyId equals company.Id into companies
            from company in companies.DefaultIfEmpty()
            join contact in _ctx.Contacts.AsNoTracking() on activity.ContactId equals contact.Id into contacts
            from contact in contacts.DefaultIfEmpty()
            join opportunity in _ctx.Opportunities.AsNoTracking() on activity.OpportunityId equals opportunity.Id into opportunities
            from opportunity in opportunities.DefaultIfEmpty()
            join lead in _ctx.Leads.AsNoTracking() on activity.LeadId equals lead.Id into leads
            from lead in leads.DefaultIfEmpty()
            join owner in _ctx.Users.AsNoTracking() on activity.OwnerUserId equals owner.Id into owners
            from owner in owners.DefaultIfEmpty()
            join closer in _ctx.Users.AsNoTracking() on activity.CompletedByUserId equals closer.Id into closers
            from closer in closers.DefaultIfEmpty()
            select new
            {
                Activity = activity,
                OwnerName = owner == null ? null : owner.Name,
                CompletedByName = closer == null ? null : closer.Name,
                CompanyName = company == null ? null : company.Name,
                ContactName = contact == null ? null : contact.Name,
                OpportunityTitle = opportunity == null ? null : opportunity.Title,
                LeadName = lead == null ? null : lead.Name
            };

        var desc = !string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        query = (sortBy ?? "createdAt").Trim().ToLowerInvariant() switch
        {
            "type" => desc ? query.OrderByDescending(x => x.Activity.Type) : query.OrderBy(x => x.Activity.Type),
            "subject" => desc ? query.OrderByDescending(x => x.Activity.Subject) : query.OrderBy(x => x.Activity.Subject),
            "status" => desc ? query.OrderByDescending(x => x.Activity.Status) : query.OrderBy(x => x.Activity.Status),
            "occurredat" => desc ? query.OrderByDescending(x => x.Activity.OccurredAt) : query.OrderBy(x => x.Activity.OccurredAt),
            "dueat" => desc ? query.OrderByDescending(x => x.Activity.DueAt) : query.OrderBy(x => x.Activity.DueAt),
            "startat" => desc ? query.OrderByDescending(x => x.Activity.StartAt) : query.OrderBy(x => x.Activity.StartAt),

            "priority" => desc
                ? query.OrderByDescending(x => x.Activity.Priority == ActivityPriority.Urgent ? 3
                    : x.Activity.Priority == ActivityPriority.High ? 2
                    : x.Activity.Priority == ActivityPriority.Normal ? 1 : 0)
                : query.OrderBy(x => x.Activity.Priority == ActivityPriority.Urgent ? 3
                    : x.Activity.Priority == ActivityPriority.High ? 2
                    : x.Activity.Priority == ActivityPriority.Normal ? 1 : 0),
            "completedat" => desc ? query.OrderByDescending(x => x.Activity.CompletedAt) : query.OrderBy(x => x.Activity.CompletedAt),
            "updatedat" => desc ? query.OrderByDescending(x => x.Activity.UpdatedAt) : query.OrderBy(x => x.Activity.UpdatedAt),
            _ => desc ? query.OrderByDescending(x => x.Activity.CreatedAt) : query.OrderBy(x => x.Activity.CreatedAt)
        };

        return query.Select(x => new ActivityDto(
            x.Activity.Id,
            x.Activity.Type,
            x.Activity.Subject,
            x.Activity.Body,
            x.Activity.OccurredAt,
            x.Activity.DueAt,
            x.Activity.CompletedAt,
            x.Activity.Status,
            x.Activity.OwnerUserId,
            x.OwnerName,
            x.Activity.CompanyId,
            x.CompanyName,
            x.Activity.ContactId,
            x.ContactName,
            x.Activity.OpportunityId,
            x.OpportunityTitle,
            x.Activity.LeadId,
            x.LeadName,
            x.Activity.CreatedAt,
            x.Activity.UpdatedAt,
            x.Activity.RowVersion,
            x.Activity.CustomLabel,
            x.Activity.Priority,
            x.Activity.StartAt,
            x.Activity.EndAt,
            x.Activity.IsAllDay,
            x.Activity.TimeZoneId,
            x.Activity.Outcome,
            x.Activity.OutcomeNotes,
            x.Activity.CompletedByUserId,
            x.CompletedByName,
            x.Activity.CancelledAt,
            x.Activity.CancellationReason,
            x.Activity.Recurrence,
            x.Activity.RecurrenceInterval,
            x.Activity.RecurrenceUntil,
            x.Activity.SeriesId,
            x.Activity.SeriesSequence,

            null));
    }

    private static ActivityDto WithNextOccurrence(ActivityDto dto)
    {
        return dto with
        {
            NextOccurrenceAt = ActivityRecurrenceRules.NextOccurrence(
                dto.Recurrence,
                dto.RecurrenceInterval,
                dto.RecurrenceUntil,
                dto.DueAt ?? dto.StartAt ?? dto.OccurredAt,
                dto.SeriesSequence)
        };
    }

    private IQueryable<MyAgendaItemDto> QueryAgendaDtos(
        IQueryable<Activity> activities,
        DateTime nowUtc,
        DateTime todayStartUtc,
        DateTime tomorrowStartUtc,
        MyAgendaFilter filter)
    {
        var query =
            from activity in activities
            join company in _ctx.Companies.AsNoTracking() on activity.CompanyId equals company.Id into companies
            from company in companies.DefaultIfEmpty()
            join contact in _ctx.Contacts.AsNoTracking() on activity.ContactId equals contact.Id into contacts
            from contact in contacts.DefaultIfEmpty()
            join opportunity in _ctx.Opportunities.AsNoTracking() on activity.OpportunityId equals opportunity.Id into opportunities
            from opportunity in opportunities.DefaultIfEmpty()
            join lead in _ctx.Leads.AsNoTracking() on activity.LeadId equals lead.Id into leads
            from lead in leads.DefaultIfEmpty()
            join owner in _ctx.Users.AsNoTracking() on activity.OwnerUserId equals owner.Id into owners
            from owner in owners.DefaultIfEmpty()
            select new
            {
                Activity = activity,
                OwnerName = owner == null ? null : owner.Name,
                CompanyName = company == null ? null : company.Name,
                ContactName = contact == null ? null : contact.Name,
                OpportunityTitle = opportunity == null ? null : opportunity.Title,
                LeadName = lead == null ? null : lead.Name
            };

        query = filter switch
        {
            MyAgendaFilter.Done => query
                .OrderByDescending(x => x.Activity.CompletedAt)
                .ThenByDescending(x => x.Activity.UpdatedAt ?? x.Activity.CreatedAt),
            MyAgendaFilter.Upcoming or MyAgendaFilter.Today => query
                .OrderBy(x => x.Activity.DueAt)
                .ThenByDescending(x => x.Activity.CreatedAt),
            _ => query
                .OrderBy(x => (x.Activity.Status == ActivityStatus.Open || x.Activity.Status == ActivityStatus.InProgress) && x.Activity.DueAt != null && x.Activity.DueAt < nowUtc ? 0 : 1)
                .ThenBy(x => x.Activity.DueAt ?? DateTime.MaxValue)
                .ThenByDescending(x => x.Activity.CreatedAt)
        };

        return query.Select(x => new MyAgendaItemDto(
            x.Activity.Id,
            x.Activity.Type,
            x.Activity.Subject,
            x.Activity.Body,
            x.Activity.OccurredAt,
            x.Activity.DueAt,
            x.Activity.CompletedAt,
            x.Activity.Status,
            x.Activity.OwnerUserId,
            x.OwnerName,
            x.Activity.CompanyId,
            x.CompanyName,
            x.Activity.ContactId,
            x.ContactName,
            x.Activity.OpportunityId,
            x.OpportunityTitle,
            x.Activity.LeadId,
            x.LeadName,
            (x.Activity.Status == ActivityStatus.Open || x.Activity.Status == ActivityStatus.InProgress) && x.Activity.DueAt != null && x.Activity.DueAt < nowUtc,
            x.Activity.DueAt != null && x.Activity.DueAt >= todayStartUtc && x.Activity.DueAt < tomorrowStartUtc,
            x.Activity.CreatedAt,
            x.Activity.UpdatedAt,
            x.Activity.CustomLabel,
            x.Activity.Priority,
            x.Activity.StartAt,
            x.Activity.EndAt,
            x.Activity.IsAllDay,
            x.Activity.TimeZoneId,
            x.Activity.Outcome));
    }
}
