using System;

namespace Citrine.Shared.Utils;

public static class TimeHelper
{
    /// <summary>
    /// Gets the current time in Indian Standard Time (IST).
    /// </summary>
    public static DateTime GetIstTime()
    {
        // India is always UTC+5:30 (No Daylight Saving Time)
        // This is safer than relying on OS timezone databases which may be missing on some Linux/Docker images.
        return DateTime.UtcNow.AddHours(5).AddMinutes(30);
    }
}
