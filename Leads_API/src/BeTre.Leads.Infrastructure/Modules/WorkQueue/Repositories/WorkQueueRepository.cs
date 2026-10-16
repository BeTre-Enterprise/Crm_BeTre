using BeTre.Leads.Application.Modules.WorkQueue;
using BeTre.Leads.Application.Modules.WorkQueue.Dtos;
using BeTre.Leads.Application.Modules.WorkQueue.Interfaces;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.WorkQueue.Repositories;

public sealed class WorkQueueRepository : IWorkQueueRepository
{
    private readonly LeadsDbContext _ctx;

    public WorkQueueRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public async Task<IReadOnlyList<WorkQueueItemDto>> CollectAsync(
        Guid ownerId,
        WorkQueueSources sources,
        WorkQueueWindow window,
        CancellationToken ct)
    {
        var items = new List<WorkQueueItemDto>();

        if (sources.Activities)
            items.AddRange(await CollectActivitiesAsync(ownerId, window, ct));

        if (sources.Leads)
            items.AddRange(await CollectLeadsAsync(ownerId, window, ct));

        if (sources.Opportunities)
            items.AddRange(await CollectOpportunitiesAsync(ownerId, window, ct));

        if (sources.Proposals)
            items.AddRange(await CollectProposalsAsync(ownerId, window, ct));

        return items;
    }

    private sealed record ActivityRow(
        Guid Id,
        string Subject,
        ActivityPriority Priority,
        DateTime? DueAt,
        Guid? CompanyId,
        string? CompanyName,
        Guid? ContactId,
        string? ContactName,
        Guid? OpportunityId,
        string? OpportunityTitle,
        Guid? LeadId,
        string? LeadName);

    private async Task<IEnumerable<WorkQueueItemDto>> CollectActivitiesAsync(
        Guid ownerId,
        WorkQueueWindow window,
        CancellationToken ct)
    {

        var query =
            from activity in _ctx.Activities.AsNoTracking()
            where activity.OwnerUserId == ownerId
                && (activity.Status == ActivityStatus.Open || activity.Status == ActivityStatus.InProgress)
                && activity.DueAt != null
                && activity.DueAt < window.TomorrowStartUtc
            join company in _ctx.Companies.AsNoTracking() on activity.CompanyId equals company.Id into companies
            from company in companies.DefaultIfEmpty()
            join contact in _ctx.Contacts.AsNoTracking() on activity.ContactId equals contact.Id into contacts
            from contact in contacts.DefaultIfEmpty()
            join opportunity in _ctx.Opportunities.AsNoTracking() on activity.OpportunityId equals opportunity.Id into opportunities
            from opportunity in opportunities.DefaultIfEmpty()
            join lead in _ctx.Leads.AsNoTracking() on activity.LeadId equals lead.Id into leads
            from lead in leads.DefaultIfEmpty()
            orderby activity.DueAt
            select new ActivityRow(
                activity.Id,
                activity.Subject,
                activity.Priority,
                activity.DueAt,
                activity.CompanyId,
                company == null ? null : company.Name,
                activity.ContactId,
                contact == null ? null : contact.Name,
                activity.OpportunityId,
                opportunity == null ? null : opportunity.Title,
                activity.LeadId,
                lead == null ? null : lead.Name);

        var rows = await query.Take(WorkQueueRanking.MaxItemsPerSource).ToListAsync(ct);

        return rows.Select(row => MapActivity(row, window));
    }

    private static WorkQueueItemDto MapActivity(ActivityRow row, WorkQueueWindow window)
    {
        var dueAt = row.DueAt!.Value;
        var isOverdue = dueAt < window.TodayStartUtc;

        if (isOverdue)
        {
            var overdueDays = OpportunityAging.DaysBetween(dueAt, window.NowUtc);
            var isUrgent = row.Priority == ActivityPriority.Urgent;
            var severity = WorkQueueRanking.OverdueActivitySeverity(overdueDays, isUrgent);

            return Build(
                WorkQueueItemType.OverdueActivity,
                severity,
                WorkQueueRanking.Score(severity, overdueDays),
                overdueDays == 0
                    ? "Prazo venceu e a atividade continua aberta."
                    : $"Atrasada há {overdueDays} {DayWord(overdueDays)}.",
                overdueDays: overdueDays,
                ageDays: overdueDays,
                row,
                dueAt);
        }

        var isHighPriority = row.Priority is ActivityPriority.High or ActivityPriority.Urgent;
        var todaySeverity = WorkQueueRanking.ActivityDueTodaySeverity(isHighPriority);

        return Build(
            WorkQueueItemType.ActivityDueToday,
            todaySeverity,

            WorkQueueRanking.Score(todaySeverity, 0),
            isHighPriority ? "Vence hoje e está marcada como prioritária." : "Vence hoje.",
            overdueDays: null,
            ageDays: 0,
            row,
            dueAt);

        static WorkQueueItemDto Build(
            WorkQueueItemType type,
            WorkQueueSeverity severity,
            int rank,
            string reason,
            int? overdueDays,
            int? ageDays,
            ActivityRow row,
            DateTime dueAt)
        {
            return new WorkQueueItemDto(
                $"activity:{row.Id}",
                type,
                severity,
                rank,
                reason,
                row.Subject,
                WorkQueueEntityKind.Activity,
                row.Id,
                $"/app/activities/{row.Id}",
                row.CompanyId,
                row.CompanyName,
                row.ContactId,
                row.ContactName,
                row.OpportunityId,
                row.OpportunityTitle,
                row.LeadId,
                row.LeadName,
                dueAt,
                overdueDays,
                ageDays);
        }
    }

    private sealed record LeadRow(Guid Id, string Name, string? Company, DateTime CreatedAt);

    private async Task<IEnumerable<WorkQueueItemDto>> CollectLeadsAsync(
        Guid ownerId,
        WorkQueueWindow window,
        CancellationToken ct)
    {

        var rows = await _ctx.Leads.AsNoTracking()
            .Where(x => x.OwnerUserId == ownerId
                && (x.Status == LeadStatus.Created || x.Status == LeadStatus.Emailed))
            .OrderBy(x => x.CreatedAt)
            .Take(WorkQueueRanking.MaxItemsPerSource)
            .Select(x => new LeadRow(x.Id, x.Name, x.Company, x.CreatedAt))
            .ToListAsync(ct);

        return rows.Select(row =>
        {
            var ageDays = OpportunityAging.DaysBetween(row.CreatedAt, window.NowUtc);
            var severity = WorkQueueRanking.UntriagedLeadSeverity(ageDays);

            return new WorkQueueItemDto(
                $"lead:{row.Id}",
                WorkQueueItemType.UntriagedLead,
                severity,
                WorkQueueRanking.Score(severity, ageDays),
                ageDays == 0
                    ? "Atribuído a você hoje e ainda sem triagem."
                    : $"Atribuído a você há {ageDays} {DayWord(ageDays)} e ainda sem triagem.",
                string.IsNullOrWhiteSpace(row.Company) ? row.Name : $"{row.Name} — {row.Company}",
                WorkQueueEntityKind.Lead,
                row.Id,
                $"/app/leads/{row.Id}",
                LeadId: row.Id,
                LeadName: row.Name,
                AgeDays: ageDays);
        });
    }

    private sealed record OpportunityRow(
        Guid Id,
        string Title,
        DateTime CreatedAt,
        DateTime? EnteredCurrentStageAt,
        DateTime? ExpectedCloseDate,
        string StageName,
        int? StageAttentionDays,
        Guid CompanyId,
        string? CompanyName,
        Guid? ContactId,
        string? ContactName,
        DateTime? NextActivityAt);

    private async Task<IEnumerable<WorkQueueItemDto>> CollectOpportunitiesAsync(
        Guid ownerId,
        WorkQueueWindow window,
        CancellationToken ct)
    {

        var query =
            from opportunity in _ctx.Opportunities.AsNoTracking()
            where opportunity.OwnerUserId == ownerId && opportunity.Status == OpportunityStatus.Open
            join stage in _ctx.OpportunityStages.AsNoTracking() on opportunity.StageId equals stage.Id
            join company in _ctx.Companies.AsNoTracking() on opportunity.CompanyId equals company.Id into companies
            from company in companies.DefaultIfEmpty()
            join contact in _ctx.Contacts.AsNoTracking() on opportunity.PrimaryContactId equals contact.Id into contacts
            from contact in contacts.DefaultIfEmpty()
            orderby opportunity.EnteredCurrentStageAt ?? opportunity.CreatedAt
            select new OpportunityRow(
                opportunity.Id,
                opportunity.Title,
                opportunity.CreatedAt,
                opportunity.EnteredCurrentStageAt,
                opportunity.ExpectedCloseDate,
                stage.Name,
                stage.AttentionDays,
                opportunity.CompanyId,
                company == null ? null : company.Name,
                opportunity.PrimaryContactId,
                contact == null ? null : contact.Name,
                _ctx.Activities
                    .Where(a => a.OpportunityId == opportunity.Id
                        && (a.Status == ActivityStatus.Open || a.Status == ActivityStatus.InProgress)
                        && a.DueAt != null)
                    .Min(a => a.DueAt));

        var rows = await query.Take(WorkQueueRanking.MaxItemsPerSource).ToListAsync(ct);

        return rows.Select(row => MapOpportunity(row, window)).Where(x => x is not null)!;
    }

    private static WorkQueueItemDto? MapOpportunity(OpportunityRow row, WorkQueueWindow window)
    {
        var daysInStage = OpportunityAging.DaysInStage(row.EnteredCurrentStageAt, row.CreatedAt, window.NowUtc);
        var isStalled = OpportunityAging.IsStalled(OpportunityStatus.Open, daysInStage, row.StageAttentionDays);
        var hasNoNextStep = OpportunityAging.HasNoNextStep(OpportunityStatus.Open, row.NextActivityAt);
        var isCloseDateOverdue = OpportunityAging.IsCloseDateOverdue(
            OpportunityStatus.Open, row.ExpectedCloseDate, window.NowUtc);

        if (!isStalled && !hasNoNextStep && !isCloseDateOverdue)
            return null;

        var reasons = new List<string>();
        WorkQueueItemType type;
        WorkQueueSeverity severity;
        int urgencyDays;

        if (isStalled)
        {
            type = WorkQueueItemType.StalledOpportunity;
            severity = WorkQueueRanking.StalledOpportunitySeverity(daysInStage, row.StageAttentionDays ?? 0);
            urgencyDays = daysInStage - (row.StageAttentionDays ?? 0);
            reasons.Add($"Parado em \"{row.StageName}\" há {daysInStage} {DayWord(daysInStage)} — a etapa admite {row.StageAttentionDays}.");
        }
        else if (isCloseDateOverdue)
        {
            type = WorkQueueItemType.OpportunityCloseDateOverdue;
            severity = WorkQueueRanking.CloseDateOverdueSeverity;
            urgencyDays = OpportunityAging.DaysBetween(row.ExpectedCloseDate!.Value, window.NowUtc);
            reasons.Add($"Fechamento previsto venceu há {urgencyDays} {DayWord(urgencyDays)} e o negócio continua aberto.");
        }
        else
        {
            type = WorkQueueItemType.OpportunityWithoutNextStep;
            severity = WorkQueueRanking.NoNextStepSeverity;
            urgencyDays = daysInStage;
            reasons.Add("Aberto sem próxima conversa agendada.");
        }

        if (type != WorkQueueItemType.OpportunityCloseDateOverdue && isCloseDateOverdue)
        {
            var overdueBy = OpportunityAging.DaysBetween(row.ExpectedCloseDate!.Value, window.NowUtc);
            reasons.Add($"Fechamento previsto venceu há {overdueBy} {DayWord(overdueBy)}.");
        }

        if (type != WorkQueueItemType.OpportunityWithoutNextStep && hasNoNextStep)
            reasons.Add("Sem próxima conversa agendada.");

        return new WorkQueueItemDto(
            $"opportunity:{row.Id}",
            type,
            severity,
            WorkQueueRanking.Score(severity, urgencyDays),
            string.Join(" ", reasons),
            row.Title,
            WorkQueueEntityKind.Opportunity,
            row.Id,
            $"/app/opportunities/{row.Id}",
            row.CompanyId,
            row.CompanyName,
            row.ContactId,
            row.ContactName,
            row.Id,
            row.Title,
            DueAt: row.ExpectedCloseDate,
            OverdueDays: isCloseDateOverdue
                ? OpportunityAging.DaysBetween(row.ExpectedCloseDate!.Value, window.NowUtc)
                : null,
            AgeDays: daysInStage);
    }

    private sealed record ProposalRow(
        Guid Id,
        int Version,
        DateTime? ValidUntil,
        Guid OpportunityId,
        string OpportunityTitle,
        Guid CompanyId,
        string? CompanyName);

    private async Task<IEnumerable<WorkQueueItemDto>> CollectProposalsAsync(
        Guid ownerId,
        WorkQueueWindow window,
        CancellationToken ct)
    {

        var horizon = window.TomorrowStartUtc.AddDays(WorkQueueRanking.ExpiringProposalWindowDays);

        var query =
            from proposal in _ctx.Proposals.AsNoTracking()
            where proposal.Status == ProposalStatus.Sent
                && proposal.ValidUntil != null
                && proposal.ValidUntil < horizon
            join opportunity in _ctx.Opportunities.AsNoTracking() on proposal.OpportunityId equals opportunity.Id
            where opportunity.OwnerUserId == ownerId
            join company in _ctx.Companies.AsNoTracking() on opportunity.CompanyId equals company.Id into companies
            from company in companies.DefaultIfEmpty()
            orderby proposal.ValidUntil
            select new ProposalRow(
                proposal.Id,
                proposal.Version,
                proposal.ValidUntil,
                opportunity.Id,
                opportunity.Title,
                opportunity.CompanyId,
                company == null ? null : company.Name);

        var rows = await query.Take(WorkQueueRanking.MaxItemsPerSource).ToListAsync(ct);

        return rows.Select(row =>
        {
            var validUntil = row.ValidUntil!.Value;
            var isExpired = validUntil < window.TodayStartUtc;

            var type = isExpired ? WorkQueueItemType.ExpiredProposal : WorkQueueItemType.ExpiringProposal;
            var severity = isExpired
                ? WorkQueueRanking.ExpiredProposalSeverity
                : WorkQueueRanking.ExpiringProposalSeverity;

            var overdueDays = isExpired ? OpportunityAging.DaysBetween(validUntil, window.NowUtc) : (int?)null;
            var daysLeft = isExpired ? 0 : OpportunityAging.DaysBetween(window.NowUtc, validUntil);

            var urgencyDays = isExpired
                ? overdueDays!.Value
                : WorkQueueRanking.ExpiringProposalWindowDays - daysLeft;

            var reason = isExpired
                ? overdueDays == 0
                    ? "Enviada e a validade venceu hoje, sem resposta."
                    : $"Enviada e a validade venceu há {overdueDays} {DayWord(overdueDays!.Value)}, sem resposta."
                : daysLeft == 0
                    ? "Enviada e a validade vence hoje."
                    : $"Enviada e a validade vence em {daysLeft} {DayWord(daysLeft)}.";

            return new WorkQueueItemDto(
                $"proposal:{row.Id}",
                type,
                severity,
                WorkQueueRanking.Score(severity, urgencyDays),
                reason,

                $"Proposta v{row.Version} — {row.OpportunityTitle}",
                WorkQueueEntityKind.Proposal,
                row.Id,
                $"/app/proposals/{row.Id}",
                row.CompanyId,
                row.CompanyName,
                OpportunityId: row.OpportunityId,
                OpportunityTitle: row.OpportunityTitle,
                DueAt: validUntil,
                OverdueDays: overdueDays,
                AgeDays: overdueDays);
        });
    }

    private static string DayWord(int days) => days == 1 ? "dia" : "dias";
}
