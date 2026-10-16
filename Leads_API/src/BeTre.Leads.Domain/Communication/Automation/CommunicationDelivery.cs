using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Communication.Automation;

public sealed class CommunicationDelivery
{
    public const int MaxIdempotencyKeyLength = 200;
    public const int MaxAttempts = 3;

    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid RuleId { get; private set; }
    public Guid TemplateId { get; private set; }

    public int TemplateRevisionNumber { get; private set; }

    public Guid ContactId { get; private set; }
    public Guid? CompanyId { get; private set; }

    public CommunicationChannel Channel { get; private set; }
    public CommunicationPurpose Purpose { get; private set; }

    public string IdempotencyKey { get; private set; } = default!;

    public int OccurrenceYear { get; private set; }

    public DeliveryStatus Status { get; private set; } = DeliveryStatus.Pending;
    public DeliverySkipReason SkipReason { get; private set; } = DeliverySkipReason.None;
    public DeliveryFailureKind FailureKind { get; private set; } = DeliveryFailureKind.None;

    public int Attempts { get; private set; }

    public DateOnly ScheduledFor { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? SentAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private CommunicationDelivery() { }

    public static CommunicationDelivery Schedule(
        Guid ruleId,
        Guid templateId,
        int templateRevisionNumber,
        Guid contactId,
        Guid? companyId,
        CommunicationChannel channel,
        CommunicationPurpose purpose,
        string idempotencyKey,
        DateOnly scheduledFor)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new DomainException("O envio precisa de uma chave de idempotencia.");

        if (idempotencyKey.Length > MaxIdempotencyKeyLength)
            throw new DomainException("A chave de idempotencia e longa demais.");

        return new CommunicationDelivery
        {
            Id = Guid.NewGuid(),
            RuleId = ruleId,
            TemplateId = templateId,
            TemplateRevisionNumber = templateRevisionNumber,
            ContactId = contactId,
            CompanyId = companyId,
            Channel = channel,
            Purpose = purpose,
            IdempotencyKey = idempotencyKey,
            OccurrenceYear = scheduledFor.Year,
            ScheduledFor = scheduledFor,
            Status = DeliveryStatus.Pending,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public void MarkSent()
    {
        if (Status == DeliveryStatus.Sent) return;

        EnsureOpen();
        Status = DeliveryStatus.Sent;
        SentAt = DateTime.UtcNow;
        Attempts++;
        FailureKind = DeliveryFailureKind.None;
        Touch();
    }

    public void MarkFailed(DeliveryFailureKind kind)
    {
        EnsureOpen();
        Status = DeliveryStatus.Failed;
        FailureKind = kind;
        Attempts++;
        Touch();
    }

    public void MarkSkipped(DeliverySkipReason reason)
    {
        if (reason == DeliverySkipReason.None)
            throw new DomainException("Um envio pulado precisa de motivo.");

        if (Status == DeliveryStatus.Sent)
            throw new DomainException("Envio ja entregue nao vira pulado.");

        Status = DeliveryStatus.Skipped;
        SkipReason = reason;
        Touch();
    }

    public void Cancel(DeliverySkipReason reason)
    {
        if (Status != DeliveryStatus.Pending)
            throw new DomainException("So um envio pendente pode ser cancelado.");

        Status = DeliveryStatus.Cancelled;
        SkipReason = reason;
        Touch();
    }

    public bool CanRetry =>
        Status == DeliveryStatus.Failed
        && FailureKind == DeliveryFailureKind.Transient
        && Attempts < MaxAttempts;

    private void EnsureOpen()
    {
        if (Status is DeliveryStatus.Skipped or DeliveryStatus.Cancelled)
            throw new DomainException("Envio pulado ou cancelado nao volta a ser tentado.");
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}

public static class DeliveryIdempotency
{
    public static string KeyFor(
        Guid ruleId,
        Guid contactId,
        int occurrenceYear,
        CommunicationChannel channel) =>
        $"{ruleId:N}:{contactId:N}:{occurrenceYear}:{channel}";
}
