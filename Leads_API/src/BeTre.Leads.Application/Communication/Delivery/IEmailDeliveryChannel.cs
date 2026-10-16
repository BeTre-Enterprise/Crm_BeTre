namespace BeTre.Leads.Application.Communication.Delivery;

public interface IEmailDeliveryChannel
{

    Task DeliverAsync(EmailMessage message, CancellationToken ct);
}
