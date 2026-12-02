namespace AirlineReservation.Admin.Helpers;

/// <summary>
/// Maps stored ticket meal and baggage codes to human-readable Azerbaijani display labels
/// across Booking Details and Flight Catering reports.
/// </summary>
public static class TicketOptionDisplayHelper
{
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
            "HEAVY20" => "+20 kq",
            "HEAVY32" => "+32 kq",
            _ => baggageCode
        };
    }
}
