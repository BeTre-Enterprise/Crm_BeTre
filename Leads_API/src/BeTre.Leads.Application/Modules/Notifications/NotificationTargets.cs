namespace BeTre.Leads.Application.Modules.Notifications;

public static class NotificationTargets
{
    public static string? Build(string relatedEntityType, Guid relatedEntityId)
    {
        if (relatedEntityId == Guid.Empty)
            return null;

        return relatedEntityType switch
        {
            "Activity" => $"/app/activities/{relatedEntityId}",
            "Lead" => $"/app/leads/{relatedEntityId}",
            "Opportunity" => $"/app/opportunities/{relatedEntityId}",
            "Proposal" => $"/app/proposals/{relatedEntityId}",

            "Auth" => "/app/profile",
            _ => null
        };
    }
}
