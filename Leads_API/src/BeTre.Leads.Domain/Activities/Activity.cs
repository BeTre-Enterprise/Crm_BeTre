using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Activities;

public sealed class Activity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public ActivityType Type { get; private set; }

    public string? CustomLabel { get; private set; }

    public string Subject { get; private set; } = default!;
    public string? Body { get; private set; }
    public ActivityPriority Priority { get; private set; } = ActivityPriority.Normal;

    public DateTime? OccurredAt { get; private set; }

    public DateTime? StartAt { get; private set; }

    public DateTime? DueAt { get; private set; }

    public DateTime? EndAt { get; private set; }

    public bool IsAllDay { get; private set; }

    public string? TimeZoneId { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    public Guid? CompletedByUserId { get; private set; }

    public ActivityOutcome? Outcome { get; private set; }

    public string? OutcomeNotes { get; private set; }

    public DateTime? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }

    public ActivityStatus Status { get; private set; } = ActivityStatus.Open;

    public ActivityRecurrence Recurrence { get; private set; } = ActivityRecurrence.None;

    public int RecurrenceInterval { get; private set; } = 1;

    public DateTime? RecurrenceUntil { get; private set; }

    public Guid? SeriesId { get; private set; }

    public int SeriesSequence { get; private set; }

    public Guid? OwnerUserId { get; private set; }
    public Guid? CompanyId { get; private set; }
    public Guid? ContactId { get; private set; }
    public Guid? OpportunityId { get; private set; }
    public Guid? LeadId { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }

    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    private Activity() { }

    public bool IsOpen => Status is ActivityStatus.Open or ActivityStatus.InProgress;

    public static Activity Create(ActivityDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var activity = new Activity
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            Status = ActivityStatus.Open
        };

        activity.ApplyData(draft);

        if (activity.Recurrence != ActivityRecurrence.None)
        {
            activity.SeriesId = activity.Id;
            activity.SeriesSequence = 1;
        }

        return activity;
    }

    public void Update(ActivityDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        if (Status is ActivityStatus.Done or ActivityStatus.Cancelled)
            throw new DomainException("Atividade encerrada não pode ser editada.");

        ApplyData(draft);

        if (Recurrence != ActivityRecurrence.None && SeriesId is null)
        {
            SeriesId = Id;
            SeriesSequence = 1;
        }

        Touch();
    }

    public void Start()
    {
        if (Status != ActivityStatus.Open)
            throw new DomainException("Somente atividades abertas podem ser iniciadas.");

        Status = ActivityStatus.InProgress;
        Touch();
    }

    public void Complete(
        DateTime completedAtUtc,
        Guid? completedByUserId,
        ActivityOutcome outcome,
        string? outcomeNotes)
    {
        if (!IsOpen)
            throw new DomainException("Somente atividades abertas podem ser concluídas.");

        if (!Enum.IsDefined(outcome))
            throw new DomainException("Outcome inválido.");

        if (completedByUserId == Guid.Empty)
            throw new DomainException("CompletedByUserId inválido.");

        Status = ActivityStatus.Done;
        CompletedAt = NormalizeUtc(completedAtUtc)!.Value;
        CompletedByUserId = completedByUserId;
        Outcome = outcome;
        OutcomeNotes = TrimToNull(outcomeNotes);
        UpdatedAt = CompletedAt;
    }

    public void Cancel(DateTime cancelledAtUtc, string? reason)
    {
        if (!IsOpen)
            throw new DomainException("Somente atividades abertas podem ser canceladas.");

        Status = ActivityStatus.Cancelled;
        CancelledAt = NormalizeUtc(cancelledAtUtc)!.Value;
        CancellationReason = TrimToNull(reason);
        UpdatedAt = CancelledAt;
    }

    public DateTime? PeekNextOccurrenceAt()
    {
        return ActivityRecurrenceRules.NextOccurrence(
            Recurrence,
            RecurrenceInterval,
            RecurrenceUntil,
            DueAt ?? StartAt ?? OccurredAt,
            SeriesSequence);
    }

    public Activity? BuildNextOccurrence()
    {
        if (PeekNextOccurrenceAt() is not { } nextAnchor)
            return null;

        var anchor = DueAt ?? StartAt ?? OccurredAt;
        var shift = nextAnchor - anchor!.Value;

        var next = new Activity
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            Status = ActivityStatus.Open,
            Type = Type,
            CustomLabel = CustomLabel,
            Subject = Subject,
            Body = Body,
            Priority = Priority,
            StartAt = StartAt?.Add(shift),
            DueAt = DueAt?.Add(shift),
            EndAt = EndAt?.Add(shift),
            IsAllDay = IsAllDay,
            TimeZoneId = TimeZoneId,
            Recurrence = Recurrence,
            RecurrenceInterval = RecurrenceInterval,
            RecurrenceUntil = RecurrenceUntil,
            SeriesId = SeriesId ?? Id,
            SeriesSequence = SeriesSequence + 1,
            OwnerUserId = OwnerUserId,
            CompanyId = CompanyId,
            ContactId = ContactId,
            OpportunityId = OpportunityId,
            LeadId = LeadId
        };

        return next;
    }

    public void ReassignLinks(Guid? companyId, Guid? contactId, Guid? opportunityId, Guid? leadId)
    {
        if (companyId == Guid.Empty)
            throw new DomainException("CompanyId inválido.");

        if (contactId == Guid.Empty)
            throw new DomainException("ContactId inválido.");

        if (opportunityId == Guid.Empty)
            throw new DomainException("OpportunityId inválido.");

        if (leadId == Guid.Empty)
            throw new DomainException("LeadId inválido.");

        var hasContext = companyId is not null
            || contactId is not null
            || opportunityId is not null
            || leadId is not null;

        if (ActivityTypeRules.RequiresContext(Type) && !hasContext)
            throw new DomainException("Informe ao menos um vínculo (lead, empresa, contato ou oportunidade).");

        CompanyId = companyId;
        ContactId = contactId;
        OpportunityId = opportunityId;
        LeadId = leadId;
        Touch();
    }

    public void AnonymizeText()
    {
        Subject = "[anonimizado]";
        Body = null;
        OutcomeNotes = null;
        CancellationReason = null;
        CustomLabel = null;
        Touch();
    }

    public void SoftDelete()
    {
        if (IsDeleted)
            return;

        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        Touch();
    }

    private void ApplyData(ActivityDraft draft)
    {
        if (!Enum.IsDefined(draft.Type))
            throw new DomainException("Type inválido.");

        if (!Enum.IsDefined(draft.Priority))
            throw new DomainException("Priority inválida.");

        if (!Enum.IsDefined(draft.Recurrence))
            throw new DomainException("Recurrence inválida.");

        if (string.IsNullOrWhiteSpace(draft.Subject))
            throw new DomainException("Subject é obrigatório.");

        if (draft.OwnerUserId == Guid.Empty)
            throw new DomainException("OwnerUserId inválido.");

        if (draft.CompanyId == Guid.Empty)
            throw new DomainException("CompanyId inválido.");

        if (draft.ContactId == Guid.Empty)
            throw new DomainException("ContactId inválido.");

        if (draft.OpportunityId == Guid.Empty)
            throw new DomainException("OpportunityId inválido.");

        if (draft.LeadId == Guid.Empty)
            throw new DomainException("LeadId inválido.");

        var hasContext = draft.CompanyId is not null
            || draft.ContactId is not null
            || draft.OpportunityId is not null
            || draft.LeadId is not null;

        if (ActivityTypeRules.RequiresContext(draft.Type) && !hasContext)
            throw new DomainException("Informe ao menos um vínculo (lead, empresa, contato ou oportunidade).");

        var startAt = NormalizeUtc(draft.StartAt);
        var endAt = NormalizeUtc(draft.EndAt);

        if (startAt is not null && endAt is not null && endAt < startAt)
            throw new DomainException("EndAt não pode ser anterior a StartAt.");

        if (draft.Recurrence != ActivityRecurrence.None)
        {
            if (draft.RecurrenceInterval < 1)
                throw new DomainException("RecurrenceInterval deve ser maior que zero.");

            if (draft.DueAt is null && startAt is null)
                throw new DomainException("Atividade recorrente exige data agendada.");
        }

        Type = draft.Type;
        CustomLabel = TrimToNull(draft.CustomLabel);
        Subject = draft.Subject.Trim();
        Body = TrimToNull(draft.Body);
        Priority = draft.Priority;
        OccurredAt = NormalizeUtc(draft.OccurredAt);
        StartAt = startAt;
        DueAt = NormalizeUtc(draft.DueAt);
        EndAt = endAt;
        IsAllDay = draft.IsAllDay;
        TimeZoneId = TrimToNull(draft.TimeZoneId);
        Recurrence = draft.Recurrence;
        RecurrenceInterval = draft.Recurrence == ActivityRecurrence.None ? 1 : draft.RecurrenceInterval;
        RecurrenceUntil = NormalizeUtc(draft.RecurrenceUntil);
        OwnerUserId = draft.OwnerUserId;
        CompanyId = draft.CompanyId;
        ContactId = draft.ContactId;
        OpportunityId = draft.OpportunityId;
        LeadId = draft.LeadId;
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static DateTime? NormalizeUtc(DateTime? value)
    {
        if (value is null)
            return null;

        return value.Value.Kind switch
        {
            DateTimeKind.Utc => value.Value,
            DateTimeKind.Local => value.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
        };
    }
}
