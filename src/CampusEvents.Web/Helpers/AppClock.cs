namespace CampusEvents.Web.Helpers;

/// <summary>
/// Provides the current local time in Egypt (Africa/Cairo / Egypt Standard Time)
/// to avoid host-server timezone mismatches in production.
/// </summary>
public static class AppClock
{
    private static readonly TimeZoneInfo? EgyptTimeZone = ResolveEgyptTimeZone();

    /// <summary>
    /// Gets the current date and time in Egypt local time.
    /// </summary>
    public static DateTime Now =>
        EgyptTimeZone is not null
            ? TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, EgyptTimeZone)
            : DateTime.UtcNow.AddHours(2);

    private static TimeZoneInfo? ResolveEgyptTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
            }
            catch (TimeZoneNotFoundException)
            {
                return null;
            }
        }
        catch (InvalidTimeZoneException)
        {
            return null;
        }
    }
}
