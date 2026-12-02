using System.Globalization;
using System.Text.RegularExpressions;

namespace AirlineReservation.Application.Common.Helpers;

public static partial class TimeZoneHelper
{
    [GeneratedRegex(@"^(?:UTC|GMT)?\s*([+-])\s*(\d{1,2})(?::?(\d{2}))?$", RegexOptions.IgnoreCase)]
    private static partial Regex UtcOffsetRegex();

    /// <summary>
    /// Resolves an IANA or Windows time zone ID safely across operating systems.
    /// E.g. "Asia/Baku" is resolved directly on Linux/macOS or mapped to "Azerbaijan Standard Time" on Windows.
    /// THROWS InvalidOperationException when the zone cannot be resolved (no silent UTC fallback).
    /// </summary>
    public static TimeZoneInfo GetRequiredTimeZone(string timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            throw new InvalidOperationException("Business time zone configuration cannot be null or empty.");
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            if (TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZoneId, out var windowsId))
            {
                return TimeZoneInfo.FindSystemTimeZoneById(windowsId);
            }

            throw new InvalidOperationException(
                $"Business time zone '{timeZoneId}' could not be resolved on this operating system. Please check configuration.");
        }
    }

    /// <summary>
    /// Converts a UTC DateTime to the airport's configured local time (supports both "UTC+4"/"UTC-5" offsets and IANA/Windows IDs).
    /// Falls back safely to UTC when no valid airport timezone is configured.
    /// </summary>
    public static (DateTime LocalTime, string DisplayLabel) ConvertUtcToAirportLocal(DateTime utcDateTime, string? airportTimeZone)
    {
        var utc = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        var trimmed = airportTimeZone?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return (utc, "UTC");
        }

        if (string.Equals(trimmed, "UTC", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(trimmed, "GMT", StringComparison.OrdinalIgnoreCase))
        {
            return (utc, "UTC+0 yerli vaxt");
        }

        var match = UtcOffsetRegex().Match(trimmed);
        if (match.Success && int.TryParse(match.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var hours))
        {
            var minutes = match.Groups[3].Success && int.TryParse(match.Groups[3].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedMin)
                ? parsedMin
                : 0;
            if (hours <= 14 && minutes < 60)
            {
                var sign = match.Groups[1].Value == "-" ? -1 : 1;
                var offset = TimeSpan.FromMinutes(sign * (hours * 60 + minutes));
                var shifted = DateTime.SpecifyKind(utc.Add(offset), DateTimeKind.Unspecified);
                var normalizedLabel = minutes == 0
                    ? $"UTC{(sign < 0 ? "-" : "+")}{hours}"
                    : $"UTC{(sign < 0 ? "-" : "+")}{hours}:{minutes:D2}";
                return (shifted, $"{normalizedLabel} yerli vaxt");
            }
        }

        try
        {
            var tz = GetRequiredTimeZone(trimmed);
            return (TimeZoneInfo.ConvertTimeFromUtc(utc, tz), $"{trimmed} yerli vaxt");
        }
        catch (InvalidOperationException)
        {
            return (utc, "UTC");
        }
    }

    /// <summary>
    /// Backwards-compatible alias for GetRequiredTimeZone.
    /// </summary>
    public static TimeZoneInfo ResolveTimeZone(string timeZoneId) => GetRequiredTimeZone(timeZoneId);

    /// <summary>
    /// Computes today's date in the specified time zone using TimeProvider.
    /// </summary>
    public static DateTime GetTodayInTimeZone(TimeProvider timeProvider, TimeZoneInfo timeZone)
    {
        var localDateTime = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), timeZone);
        return localDateTime.Date;
    }
}
