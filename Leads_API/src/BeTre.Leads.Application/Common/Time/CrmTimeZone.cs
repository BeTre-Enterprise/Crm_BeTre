namespace BeTre.Leads.Application.Common.Time;

public static class CrmTimeZone
{

    public const string DefaultId = "America/Sao_Paulo";

    public static TimeZoneInfo Resolve(string? timeZoneId)
    {
        var requestedId = string.IsNullOrWhiteSpace(timeZoneId) ? DefaultId : timeZoneId.Trim();

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(requestedId);
        }
        catch (TimeZoneNotFoundException)
        {
            return Fallback();
        }
        catch (InvalidTimeZoneException)
        {
            return Fallback();
        }
    }

    private static TimeZoneInfo Fallback()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(DefaultId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
