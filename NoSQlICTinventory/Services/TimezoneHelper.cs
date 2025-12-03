using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NoSQlICTinventory.Services;

/// <summary>
/// Helper service for timezone conversions.
/// Ensures all timestamps are stored in UTC and converted to Asia/Manila for display.
/// </summary>
public static class TimezoneHelper
{
    private static readonly TimeZoneInfo PhilippinesTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Manila");

    /// <summary>
    /// Convert UTC DateTime to Philippines (Asia/Manila) timezone.
    /// </summary>
    public static DateTime ToPhilippinesTime(DateTime utcDateTime)
    {
        try
        {
            return TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, PhilippinesTimeZone);
        }
        catch
        {
            // Fallback to local time if timezone conversion fails
            return utcDateTime.ToLocalTime();
        }
    }

    /// <summary>
    /// Convert UTC DateTime to Philippines timezone, returning formatted string.
    /// </summary>
    public static string ToPhilippinesTimeString(DateTime utcDateTime, string format = "yyyy-MM-dd HH:mm:ss")
    {
        return ToPhilippinesTime(utcDateTime).ToString(format);
    }

    /// <summary>
    /// Get current UTC time (ensures all timestamps are stored in UTC).
    /// </summary>
    public static DateTime UtcNow => DateTime.UtcNow;
}




