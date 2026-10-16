namespace BeTre.Leads.Domain.Activities;

public static class ActivityTypeRules
{

    public static bool RequiresContext(ActivityType type)
    {
        return type switch
        {
            ActivityType.Call => true,
            ActivityType.Email => true,
            ActivityType.Meeting => true,
            ActivityType.Message => true,
            ActivityType.WhatsApp => true,
            ActivityType.FollowUp => true,
            ActivityType.Note => true,
            _ => false
        };
    }
}
