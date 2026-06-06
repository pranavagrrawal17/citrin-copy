using System;

namespace Citrine.Domain.Utils;

public static class TimeHelper
{
    private static readonly TimeZoneInfo IndiaTimeZone;

    static TimeHelper()
    {
        try
        {
            IndiaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            try
            {
                IndiaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
            }
            catch (Exception ex)
            {
                // Fallback to UTC if IST timezone is somehow completely missing on the host
                System.Diagnostics.Debug.WriteLine($"Could not find IST TimeZone: {ex.Message}");
                IndiaTimeZone = TimeZoneInfo.Utc;
            }
        }
    }

    /// <summary>
    /// Gets the current time in Indian Standard Time (IST).
    /// </summary>
    public static DateTime GetIstTime()
    {
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, IndiaTimeZone);
    }
}
