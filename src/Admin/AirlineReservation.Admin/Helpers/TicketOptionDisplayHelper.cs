using System.Globalization;

namespace AirlineReservation.Admin.Helpers;

/// <summary>
/// Maps stored ticket meal and baggage codes to human-readable Azerbaijani display labels
/// across Booking Details and Flight Catering reports.
/// </summary>
public static class TicketOptionDisplayHelper
{
    private static readonly TimeZoneInfo BakuTimeZone = ResolveBakuTimeZone();

    public static string FormatBakuDateTime(DateTime utcDateTime)
    {
        var utc = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        var bakuLocal = TimeZoneInfo.ConvertTimeFromUtc(utc, BakuTimeZone);
        return $"{bakuLocal.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)} (Bakı vaxtı)";
    }

    private static TimeZoneInfo ResolveBakuTimeZone()
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById("Asia/Baku", out var iana))
        {
            return iana;
        }

        if (TimeZoneInfo.TryFindSystemTimeZoneById("Azerbaijan Standard Time", out var win))
        {
            return win;
        }

        return TimeZoneInfo.CreateCustomTimeZone("Asia/Baku", TimeSpan.FromHours(4), "Baku", "Baku");
    }
    public static string GetMealDisplayName(string? mealCode)
    {
        if (string.IsNullOrWhiteSpace(mealCode))
        {
            return "Standart qəlyanaltı";
        }

        return mealCode.Trim().ToUpperInvariant() switch
        {
            "STANDARD" => "Standart qəlyanaltı",
            "BREAKFAST" => "İsti səhər yeməyi",
            "VEGETARIAN" => "Vegetarian menyusu",
            "HALAL" => "Halal xüsusi menyu",
            _ => mealCode
        };
    }

    public static string GetBaggageDisplayName(string? baggageCode)
    {
        if (string.IsNullOrWhiteSpace(baggageCode))
        {
            return "Standart (20 kq)";
        }

        return baggageCode.Trim().ToUpperInvariant() switch
        {
            "STANDARD" => "Standart (20 kq)",
            "HEAVY20" => "Əlavə +20 kq",
            "HEAVY32" => "Əlavə +32 kq",
            _ => baggageCode
        };
    }
}
