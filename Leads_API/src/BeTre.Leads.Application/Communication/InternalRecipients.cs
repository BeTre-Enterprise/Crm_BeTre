namespace BeTre.Leads.Application.Communication;

public sealed class InternalRecipients
{
    public InternalRecipients(
        IReadOnlyList<string> leadNotifications,
        IReadOnlyList<string> accessRequests)
    {
        LeadNotifications = leadNotifications;
        AccessRequests = accessRequests;
    }

    public IReadOnlyList<string> LeadNotifications { get; }

    public IReadOnlyList<string> AccessRequests { get; }
}
