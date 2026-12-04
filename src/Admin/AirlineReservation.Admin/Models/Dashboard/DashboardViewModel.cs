using System.Globalization;
using System.Text.Json.Serialization;
using AirlineReservation.Admin.Helpers;

namespace AirlineReservation.Admin.Models.Dashboard;

/// <summary>
/// GET /api/v1/dashboard/stats cavabı (API: DashboardStatsDto). Sahə adları API ilə eyni olmalıdır —
/// Admin.Tests/Contracts testləri bunu yoxlayır.
/// </summary>
public class DashboardViewModel
{
    public int TodayFlightsCount { get; set; }
    public int TotalTicketsSold { get; set; }
    public decimal TotalRevenue { get; set; }

    /// <summary>Faiz, 0–100.</summary>
    public decimal OccupancyPercentage { get; set; }

    /// <summary>Faiz, 0–100.</summary>
    public decimal CancellationRate { get; set; }

    public decimal AverageTicketPrice { get; set; }

    public List<PopularRouteItemViewModel> TopRoutes { get; set; } = [];
    public List<DailyRevenueItemViewModel> DailyRevenues { get; set; } = [];
    public List<FlightOccupancyItemViewModel> FlightOccupancies { get; set; } = [];

    // API-dən gəlmir: filtr formasının dəyərləri, controller doldurur.
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class PopularRouteItemViewModel
{
    /// <summary>"GYD ➔ IST"</summary>
    public string RouteName { get; set; } = string.Empty;

    /// <summary>"Bakı ➔ İstanbul"</summary>
    public string RouteDescription { get; set; } = string.Empty;

    public int TicketsSold { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class DailyRevenueItemViewModel
{
    /// <summary>API "yyyy-MM-dd" formatında göndərir.</summary>
    public string Date { get; set; } = string.Empty;

    public decimal Revenue { get; set; }
    public int TicketCount { get; set; }

    /// <summary>Qrafik etiketi: "15.03". Tarix parse olunmasa, xam dəyər göstərilir.</summary>
    public string Label => DateOnly.TryParseExact(Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
        ? d.ToString("dd.MM", CultureInfo.InvariantCulture)
        : Date;
}

public class FlightOccupancyItemViewModel
{
    public int FlightId { get; set; }
    public string FlightNumber { get; set; } = string.Empty;

    /// <summary>"GYD ➔ IST"</summary>
    public string Route { get; set; } = string.Empty;

    public DateTime DepartureTimeUtc { get; set; }
    public int TotalSeats { get; set; }
    public int BookedSeats { get; set; }

    /// <summary>Faiz, 0–100.</summary>
    public decimal OccupancyPercentage { get; set; }

    [JsonIgnore]
    public DateTime DepartureTimeBaku => BakuTime.FromUtc(DepartureTimeUtc);
}
