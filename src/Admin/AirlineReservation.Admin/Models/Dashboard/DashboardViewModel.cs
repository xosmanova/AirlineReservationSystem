namespace AirlineReservation.Admin.Models.Dashboard;

public class DashboardViewModel
{
    public int TodayFlightsCount { get; set; }
    public int TotalSoldTickets { get; set; }
    public decimal TotalRevenue { get; set; }
    public double AverageOccupancyPercentage { get; set; }
    public double CancellationRatePercentage { get; set; }
    public decimal AverageTicketPrice { get; set; }

    public List<PopularRouteItemViewModel> TopPopularRoutes { get; set; } = new();
    public List<DailyRevenueItemViewModel> DailyRevenueTrend { get; set; } = new();
    public List<FlightOccupancyItemViewModel> FlightOccupancies { get; set; } = new();

    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class PopularRouteItemViewModel
{
    public string DepartureAirportIata { get; set; } = string.Empty;
    public string DepartureAirportCity { get; set; } = string.Empty;
    public string ArrivalAirportIata { get; set; } = string.Empty;
    public string ArrivalAirportCity { get; set; } = string.Empty;
    public int SoldTicketsCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public string RouteDisplay => $"{DepartureAirportIata} ({DepartureAirportCity}) → {ArrivalAirportIata} ({ArrivalAirportCity})";
}

public class DailyRevenueItemViewModel
{
    public DateTime Date { get; set; }
    public decimal Revenue { get; set; }
    public int TicketsCount { get; set; }
    public string FormattedDate => Date.ToString("dd.MM.yyyy");
}

public class FlightOccupancyItemViewModel
{
    public int FlightId { get; set; }
    public string FlightNumber { get; set; } = string.Empty;
    public string DepartureIata { get; set; } = string.Empty;
    public string ArrivalIata { get; set; } = string.Empty;
    public DateTime ScheduledDeparture { get; set; }
    public int TotalSeats { get; set; }
    public int BookedSeats { get; set; }
    public double OccupancyPercentage { get; set; }
    public string RouteDisplay => $"{DepartureIata} → {ArrivalIata}";
}
