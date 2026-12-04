namespace AirlineReservation.Application.DTOs.Dashboard;

public class PopularRouteStatDto
{
    public string DepartureAirportIata { get; set; } = string.Empty;
    public string ArrivalAirportIata { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public string RouteDescription { get; set; } = string.Empty;
    public int TicketsSold { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class DailyRevenueStatDto
{
    public string Date { get; set; } = string.Empty; // "yyyy-MM-dd"
    public decimal Revenue { get; set; }
    public int TicketCount { get; set; }
}

public class FlightOccupancyStatDto
{
    public int FlightId { get; set; }
    public string FlightNumber { get; set; } = string.Empty;
    public string Route { get; set; } = string.Empty;
    public DateTime DepartureTimeUtc { get; set; }
    public int TotalSeats { get; set; }
    public int BookedSeats { get; set; }
    public decimal OccupancyPercentage { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class DashboardStatsDto
{
    // KPI Cards
    public int TodayFlightsCount { get; set; }
    public int TotalTicketsSold { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal OccupancyPercentage { get; set; }
    public decimal CancellationRate { get; set; }
    public decimal AverageTicketPrice { get; set; }
    public int TotalBookingsCount { get; set; }
    public int CancelledBookingsCount { get; set; }

    // Chart.js Data Sets
    public IReadOnlyList<PopularRouteStatDto> TopRoutes { get; set; } = [];
    public IReadOnlyList<DailyRevenueStatDto> DailyRevenues { get; set; } = [];
    public IReadOnlyList<FlightOccupancyStatDto> FlightOccupancies { get; set; } = [];
}
