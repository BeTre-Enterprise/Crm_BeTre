using BeTre.Leads.Application.Communication.Delivery;

namespace BeTre.Leads.Tests.Communication;

public sealed class RecordingEmailChannel : IEmailDeliveryChannel
{
    private readonly List<EmailMessage> _delivered = new();
    private readonly object _gate = new();

    public EmailDeliveryFailure? FailWith { get; set; }

    public IReadOnlyList<EmailMessage> Delivered
    {
        get { lock (_gate) return _delivered.ToArray(); }
    }

    public int Count
    {
        get { lock (_gate) return _delivered.Count; }
    }

    public Task DeliverAsync(EmailMessage message, CancellationToken ct)
    {
        if (FailWith is { } failure)
            throw new EmailDeliveryException(failure, "falha simulada");

        message.EnsureDeliverable();
        lock (_gate) _delivered.Add(message);
        return Task.CompletedTask;
    }
}
