using System.Globalization;

namespace ClinicSpace.Application.Common;

/// <summary>Formats UTC instants for UK readers (handles GMT/BST automatically).</summary>
public static class UkTime
{
    private static readonly TimeZoneInfo Zone = ResolveZone();
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");

    public static string Format(DateTime utc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);
        return local.ToString("ddd d MMM yyyy, HH:mm", Culture);
    }

    private static TimeZoneInfo ResolveZone()
    {
        try
        {
            // IANA id works on Linux/macOS and on Windows with ICU (.NET 6+).
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/London");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
