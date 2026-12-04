namespace AirlineReservation.Admin.Helpers;

/// <summary>
/// API UTC vaxt göndərir; admin paneldə tarixlər Bakı vaxtı ilə göstərilir.
/// </summary>
public static class BakuTime
{
    private static readonly TimeZoneInfo Zone = Resolve();

    public static DateTime FromUtc(DateTime utcDateTime)
    {
        var utc = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, Zone);
    }

    public static DateTime Now => FromUtc(DateTime.UtcNow);

    private static TimeZoneInfo Resolve()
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
}
